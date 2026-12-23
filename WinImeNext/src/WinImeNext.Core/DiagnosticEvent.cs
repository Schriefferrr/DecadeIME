using System;
using System.Collections.Generic;
using System.Globalization;

namespace WinImeNext.Core;

/// <summary>
/// One structural log record. Details must not contain raw user input.
/// </summary>
public sealed class DiagnosticEvent
{
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("O");
    public int ProcessId { get; set; }
    public int ThreadId { get; set; }
    public string ServiceInstanceId { get; set; } = string.Empty;
    public string? DocumentId { get; set; }
    public long ContextGeneration { get; set; }
    public string ProfileGuid { get; set; } = string.Empty;
    public string Event { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public string Hresult { get; set; } = "0x00000000";
    public IDictionary<string, object?>? Details { get; set; }

    public static string FormatHresult(int hr)
    {
        return "0x" + unchecked((uint)hr).ToString("X8", CultureInfo.InvariantCulture);
    }
}
