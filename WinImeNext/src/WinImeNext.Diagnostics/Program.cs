using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
using WinImeNext.Core;
using WinImeNext.TsfInterop;

namespace WinImeNext.Diagnostics;

internal static class Program
{
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "verify-stage1" && File.Exists(args[1]))
        {
            var evidence = Stage1Evidence.Evaluate(File.ReadAllText(args[1]));
            Console.WriteLine(JsonSerializer.Serialize(evidence, JsonOptions));
            return evidence.Passed ? 0 : 1;
        }
        if (args.Length != 1 || args[0] != "inspect")
        {
            Console.Error.WriteLine("Usage: WinImeNext.Diagnostics inspect | verify-stage1 <tsf-log.jsonl>");
            return 2;
        }

        var report = Inspection.Collect();
        Console.WriteLine(JsonSerializer.Serialize(report, JsonOptions));
        return 0;
    }

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };
}

internal sealed record RegistrationView(string View, string Scope, string ComPath, string ProfilePath, string[] Warnings);
internal sealed record LastLog(string Path, string? Timestamp, string? Event, string? Result, string? Hresult);
internal sealed record InspectionReport(
    string Inspection, string OperatingSystem, string Runtime, string Architecture,
    string ProductDisplayName, string TextServiceClsid, string ProfileGuid, string LanguageId,
    RegistrationView[] Registration, LastLog[] RecentLogs, string ActivationStatus);

internal static class Inspection
{
    private const string ClsidBase = @"SOFTWARE\Classes\CLSID";
    private const string TipBase = @"SOFTWARE\Microsoft\CTF\TIP";

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static InspectionReport Collect()
    {
        var clsid = "{" + ProductIdentity.TextServiceClsid.ToString("D") + "}";
        var profile = "{" + ProductIdentity.ProfileGuid.ToString("D") + "}";
        var views = new[]
        {
            ReadView(RegistryView.Registry64, "64-bit", RegistryHive.LocalMachine, clsid, profile),
            ReadView(RegistryView.Registry32, "32-bit/emulated", RegistryHive.LocalMachine, clsid, profile),
            ReadView(RegistryView.Registry64, "64-bit", RegistryHive.CurrentUser, clsid, profile),
            ReadView(RegistryView.Registry32, "32-bit/emulated", RegistryHive.CurrentUser, clsid, profile)
        };
        var logs = ReadRecentLogs();
        var activation = logs.Any(x => x.Event == "Activate")
            ? "See the newest TSF log; inspect does not reinterpret it as host activation."
            : "No structured Activate event found in the current user's log directory.";
        return new InspectionReport(
            "Read-only registration snapshot; this is not proof of installation, activation or text input.",
            RuntimeInformation.OSDescription,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            ProductIdentity.DisplayName,
            ProductIdentity.TextServiceClsid.ToString("D"),
            ProductIdentity.ProfileGuid.ToString("D"),
            "0x" + ProductIdentity.LanguageId.ToString("X4", CultureInfo.InvariantCulture),
            views, logs, activation);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static RegistrationView ReadView(RegistryView view, string viewName,
        RegistryHive hive, string clsid, string profile)
    {
        var warnings = new List<string>();
        var scope = hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
        using var root = RegistryKey.OpenBaseKey(hive, view);
        var comPath = string.Empty;
        using var com = root.OpenSubKey(ClsidBase + "\\" + clsid + "\\InprocServer32");
        if (com == null) warnings.Add("CLSID InprocServer32 absent");
        else
        {
            comPath = Convert.ToString(com.GetValue(null), CultureInfo.InvariantCulture) ?? string.Empty;
            var threadingModel = com.GetValue("ThreadingModel") as string;
            if (!string.Equals(threadingModel, "Apartment", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(threadingModel, "Both", StringComparison.OrdinalIgnoreCase))
                warnings.Add("ThreadingModel is not explicitly Apartment or Both");
            if (!string.IsNullOrWhiteSpace(comPath) && !File.Exists(comPath))
                warnings.Add("InprocServer32 path does not exist in this inspection process's filesystem view");
        }

        var tipRoot = TipBase + "\\" + clsid + "\\LanguageProfile\\";
        var languagePath = tipRoot + "0x00000804\\" + profile;
        var legacyPath = tipRoot + "0x00000000\\" + profile;
        var profilePath = languagePath;
        var language = root.OpenSubKey(profilePath);
        if (language == null)
        {
            profilePath = legacyPath;
            language = root.OpenSubKey(profilePath);
            if (language != null) warnings.Add("Profile is under legacy 0x00000000 language key, not zh-CN");
        }
        using (language)
        {
            if (language == null) warnings.Add("TIP LanguageProfile for zh-CN absent in this registry view/hive");
            else if (Convert.ToInt32(language.GetValue("Enable", 0), CultureInfo.InvariantCulture) != 1)
                warnings.Add("LanguageProfile Enable value is not 1");
        }

        return new RegistrationView(viewName, scope, comPath, language == null ? string.Empty : profilePath,
            warnings.ToArray());
    }

    private static LastLog[] ReadRecentLogs()
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WinImeNext", "Logs");
        if (!Directory.Exists(directory)) return Array.Empty<LastLog>();
        var result = new List<LastLog>();
        foreach (var file in Directory.EnumerateFiles(directory, "tsf-*.jsonl").OrderByDescending(File.GetLastWriteTimeUtc).Take(3))
        {
            try
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                JsonDocument? last = null;
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    try { last?.Dispose(); last = JsonDocument.Parse(line); }
                    catch (JsonException) { /* A concurrent partial final line is not an activation result. */ }
                }
                if (last == null) continue;
                using (last)
                {
                    var root = last.RootElement;
                    result.Add(new LastLog(file, Text(root, "timestamp"), Text(root, "event"), Text(root, "result"), Text(root, "hresult")));
                }
            }
            catch (IOException) { }
        }
        return result.ToArray();
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
