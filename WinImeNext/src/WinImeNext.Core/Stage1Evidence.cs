using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace WinImeNext.Core;

/// <summary>
/// Evaluates one process-local TSF log without treating registration, module
/// loading or a successful Activate call as sufficient evidence by itself.
/// </summary>
public static class Stage1Evidence
{
    public sealed class Report
    {
        public bool Passed { get; set; }
        public string? ServiceInstanceId { get; set; }
        public string[] Missing { get; set; } = Array.Empty<string>();
    }

    public static Report Evaluate(string jsonl)
    {
        if (jsonl == null) throw new ArgumentNullException(nameof(jsonl));

        var records = new List<Record>();
        using var reader = new StringReader(jsonl);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var record = Record.Parse(line);
            if (record != null) records.Add(record);
        }

        var groups = records
            .Where(x => !string.IsNullOrEmpty(x.ServiceInstanceId))
            .GroupBy(x => x.ProcessId.ToString(CultureInfo.InvariantCulture) + "|" + x.ServiceInstanceId)
            .Select(x => x.ToList())
            .ToList();
        foreach (var group in groups)
        {
            var report = EvaluateInstance(group[0].ServiceInstanceId, group);
            if (report.Passed) return report;
        }

        return groups
            .Select(x => EvaluateInstance(x[0].ServiceInstanceId, x))
            .OrderBy(x => x.Missing.Length)
            .FirstOrDefault() ?? new Report { Missing = new[] { "TSF service instance" } };
    }

    private static Report EvaluateInstance(string instanceId, List<Record> records)
    {
        var missing = new List<string>();
        var successful = records.Where(x => x.Result == "success").ToList();
        var activation = successful.FirstOrDefault(x =>
            x.Event == "Activate" && x.Details.ContainsKey("clientId"));
        if (activation == null) missing.Add("Activate success with clientId");
        if (!successful.Any(x => x.Event == "AdviseKeyEventSink")) missing.Add("AdviseKeyEventSink success");
        if (!successful.Any(x => x.Event == "AdviseThreadMgrEventSink")) missing.Add("AdviseThreadMgrEventSink success");

        var focusIndex = records.FindIndex(x =>
            x.Event == "OnSetFocus" && Boolean(x.Details, "focus") ||
            x.Event == "OnSetFocus.ThreadMgr" && Boolean(x.Details, "hasNew"));
        if (focusIndex < 0) missing.Add("focus-in callback");
        else if (activation == null || records.IndexOf(activation) > focusIndex)
            missing.Add("focus-in after Activate");

        var keyIndex = records.FindIndex(x =>
            x.Result == "success" &&
            (x.Event == "OnKeyDown" || x.Event == "OnTestKeyDown") &&
            Boolean(x.Details, "active") && !Boolean(x.Details, "eaten"));
        if (keyIndex < 0) missing.Add("unhandled active key callback");
        else if (focusIndex < 0 || keyIndex < focusIndex) missing.Add("key callback after focus-in");

        var focusOutIndex = records.FindIndex(x =>
            x.Event == "OnSetFocus" && !Boolean(x.Details, "focus") ||
            x.Event == "OnSetFocus.ThreadMgr" && Boolean(x.Details, "hasOld") && !Boolean(x.Details, "hasNew"));
        if (focusOutIndex < 0) missing.Add("focus-out callback");
        else if (keyIndex < 0 || focusOutIndex < keyIndex) missing.Add("focus-out after key callback");

        var threadUnadviseIndex = successful.FindIndex(x => x.Event == "UnadviseThreadMgrEventSink");
        var keyUnadviseIndex = successful.FindIndex(x => x.Event == "UnadviseKeyEventSink");
        if (threadUnadviseIndex < 0) missing.Add("UnadviseThreadMgrEventSink success");
        if (keyUnadviseIndex < 0) missing.Add("UnadviseKeyEventSink success");
        var deactivateIndex = successful.FindIndex(x => x.Event == "Deactivate");
        if (deactivateIndex < 0) missing.Add("Deactivate success");
        if (deactivateIndex >= 0 && (threadUnadviseIndex < 0 || keyUnadviseIndex < 0 ||
                                     threadUnadviseIndex > deactivateIndex || keyUnadviseIndex > deactivateIndex))
            missing.Add("both Unadvise calls before Deactivate");

        return new Report
        {
            Passed = missing.Count == 0,
            ServiceInstanceId = instanceId,
            Missing = missing.ToArray()
        };
    }

    private static bool Boolean(Dictionary<string, string> details, string name) =>
        details.TryGetValue(name, out var value) &&
        string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private sealed class Record
    {
        public long ProcessId { get; private set; }
        public string ServiceInstanceId { get; private set; } = string.Empty;
        public string Event { get; private set; } = string.Empty;
        public string Result { get; private set; } = string.Empty;
        public Dictionary<string, string> Details { get; } = new Dictionary<string, string>();

        public static Record? Parse(string line)
        {
            var result = new Record();
            var match = Regex.Match(line, "\"processId\"\\s*:\\s*(\\d+)");
            if (!match.Success || !long.TryParse(match.Groups[1].Value, NumberStyles.None,
                    CultureInfo.InvariantCulture, out var pid)) return null;
            result.ProcessId = pid;
            result.ServiceInstanceId = Value(line, "serviceInstanceId");
            result.Event = Value(line, "event");
            result.Result = Value(line, "result");
            var details = Regex.Match(line, "\"details\"\\s*:\\s*\\{(?<body>[^{}]*)\\}");
            if (details.Success)
            {
                foreach (Match item in Regex.Matches(details.Groups["body"].Value,
                             "\"(?<key>[^\"\\\\]+)\"\\s*:\\s*(?<value>true|false|null|-?\\d+)?"))
                {
                    var key = item.Groups["key"].Value;
                    if (item.Groups["value"].Success) result.Details[key] = item.Groups["value"].Value;
                }
            }
            return string.IsNullOrEmpty(result.ServiceInstanceId) ? null : result;
        }

        private static string Value(string line, string name)
        {
            var match = Regex.Match(line, "\"" + Regex.Escape(name) + "\"\\s*:\\s*\"(?<value>[^\"\\\\]*)\"");
            return match.Success ? match.Groups["value"].Value : string.Empty;
        }
    }
}
