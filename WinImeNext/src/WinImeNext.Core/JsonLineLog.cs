using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace WinImeNext.Core;

/// <summary>
/// Process-local synchronous log with bounded rotation. One instance is used
/// from the TSF apartment thread; no background work can outlive the service.
/// </summary>
public sealed class JsonLineLog : IDisposable
{
    private static readonly object LockRegistry = new object();
    private static readonly Dictionary<string, object> FileLocks =
        new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

    private readonly object _sync;
    private readonly string _directory;
    private readonly string _prefix;
    private readonly long _maxFileBytes;
    private readonly int _maxFiles;
    private bool _disposed;

    public JsonLineLog(string? directory = null, string? prefix = null,
        long maxFileBytes = 1024 * 1024, int maxFiles = 4)
    {
        if (maxFileBytes < 1024)
            throw new ArgumentOutOfRangeException(nameof(maxFileBytes));
        if (maxFiles < 1 || maxFiles > 16)
            throw new ArgumentOutOfRangeException(nameof(maxFiles));

        var pid = System.Diagnostics.Process.GetCurrentProcess().Id;
        _directory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinImeNext", "Logs");
        var effectivePrefix = string.IsNullOrWhiteSpace(prefix) ? "tsf-" + pid : prefix;
        _prefix = effectivePrefix!;
        _maxFileBytes = maxFileBytes;
        _maxFiles = maxFiles;
        _sync = GetFileLock(_directory, _prefix);
    }

    public string CurrentPath
    {
        get { lock (_sync) return GetPath(0); }
    }

    public void Write(DiagnosticEvent entry)
    {
        if (entry == null) throw new ArgumentNullException(nameof(entry));
        lock (_sync)
        {
            if (_disposed) throw new ObjectDisposedException(GetType().Name);
            try
            {
                Directory.CreateDirectory(_directory);
                var line = Serialize(entry) + Environment.NewLine;
                var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(line);
                var file = new FileInfo(GetPath(0));
                if (file.Exists && file.Length > 0 && file.Length + bytes.Length > _maxFileBytes)
                {
                    Rotate();
                }
                using (var stream = new FileStream(GetPath(0), FileMode.Append, FileAccess.Write,
                    FileShare.ReadWrite | FileShare.Delete))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush();
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private void Rotate()
    {
        File.Delete(GetPath(_maxFiles - 1));
        for (var i = _maxFiles - 2; i >= 0; i--)
        {
            var source = GetPath(i);
            if (File.Exists(source)) File.Move(source, GetPath(i + 1));
        }
    }

    private string GetPath(int index)
    {
        return Path.Combine(_directory, index == 0 ? _prefix + ".jsonl" : _prefix + "." + index + ".jsonl");
    }

    private static string Serialize(DiagnosticEvent entry)
    {
        var json = new StringBuilder(256);
        json.Append('{');
        Property(json, "timestamp", entry.Timestamp, first: true);
        Number(json, "processId", entry.ProcessId);
        Number(json, "threadId", entry.ThreadId);
        Property(json, "serviceInstanceId", entry.ServiceInstanceId);
        Property(json, "documentId", entry.DocumentId);
        Number(json, "contextGeneration", entry.ContextGeneration);
        Property(json, "profileGuid", entry.ProfileGuid);
        Property(json, "event", entry.Event);
        Property(json, "result", entry.Result);
        Property(json, "hresult", entry.Hresult);
        if (entry.Details != null)
        {
            json.Append(",\"details\":");
            WriteValue(json, entry.Details);
        }
        json.Append('}');
        return json.ToString();
    }

    private static void WriteValue(StringBuilder json, object? value)
    {
        if (value == null) { json.Append("null"); return; }
        if (value is string text) { WriteString(json, text); return; }
        if (value is bool boolean) { json.Append(boolean ? "true" : "false"); return; }
        if (value is IDictionary dictionary)
        {
            json.Append('{');
            var first = true;
            foreach (DictionaryEntry pair in dictionary)
            {
                if (!first) json.Append(',');
                first = false;
                WriteString(json, Convert.ToString(pair.Key, CultureInfo.InvariantCulture) ?? string.Empty);
                json.Append(':');
                WriteValue(json, pair.Value);
            }
            json.Append('}');
            return;
        }
        if (value is IEnumerable sequence)
        {
            json.Append('[');
            var first = true;
            foreach (var item in sequence)
            {
                if (!first) json.Append(',');
                first = false;
                WriteValue(json, item);
            }
            json.Append(']');
            return;
        }
        if (value is IFormattable formattable && !(value is Enum))
        {
            json.Append(formattable.ToString(null, CultureInfo.InvariantCulture));
            return;
        }
        WriteString(json, value.ToString() ?? string.Empty);
    }

    private static void Property(StringBuilder json, string name, string? value, bool first = false)
    {
        if (!first) json.Append(',');
        WriteString(json, name);
        json.Append(':');
        if (value == null) json.Append("null"); else WriteString(json, value);
    }

    private static void Number(StringBuilder json, string name, long value)
    {
        json.Append(',').Append('"').Append(name).Append("\":").Append(value.ToString(CultureInfo.InvariantCulture));
    }

    private static void WriteString(StringBuilder json, string value)
    {
        json.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': json.Append("\\\""); break;
                case '\\': json.Append("\\\\"); break;
                case '\b': json.Append("\\b"); break;
                case '\f': json.Append("\\f"); break;
                case '\n': json.Append("\\n"); break;
                case '\r': json.Append("\\r"); break;
                case '\t': json.Append("\\t"); break;
                default:
                    if (c < ' ') json.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else json.Append(c);
                    break;
            }
        }
        json.Append('"');
    }

    private static object GetFileLock(string directory, string prefix)
    {
        var key = Path.GetFullPath(Path.Combine(directory, prefix));
        lock (LockRegistry)
        {
            if (!FileLocks.TryGetValue(key, out var sync))
            {
                sync = new object();
                FileLocks.Add(key, sync);
            }
            return sync;
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
        }
    }
}
