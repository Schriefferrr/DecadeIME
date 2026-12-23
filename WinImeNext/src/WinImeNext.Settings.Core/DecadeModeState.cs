using System;
using System.IO;
using System.Text;

namespace WinImeNext.Settings.Core
{
    public enum InputMode
    {
        Chinese,
        English
    }

    public readonly struct ModeState
    {
        public ModeState(InputMode mode, long timestamp)
        {
            Mode = mode;
            Timestamp = timestamp;
        }

        public InputMode Mode { get; }
        public long Timestamp { get; }
    }

    public static class DecadeModeState
    {
        public const string FileName = "decade-ime-mode-state.txt";

        public static string StatePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Rime",
            FileName);

        public static ModeState? Read(string? path = null, long? previousTimestamp = null)
        {
            try
            {
                var target = path ?? StatePath;
                if (!File.Exists(target))
                    return null;
                var lines = File.ReadAllLines(target, Encoding.UTF8);
                if (lines.Length < 3 || !long.TryParse(lines[1], out var timestamp) ||
                    string.IsNullOrWhiteSpace(lines[2]))
                    return null;
                if (previousTimestamp.HasValue && timestamp == previousTimestamp.Value)
                    return null;
                if (string.Equals(lines[0], "english", StringComparison.OrdinalIgnoreCase))
                    return new ModeState(InputMode.English, timestamp);
                if (string.Equals(lines[0], "chinese", StringComparison.OrdinalIgnoreCase))
                    return new ModeState(InputMode.Chinese, timestamp);
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException ||
                ex is System.Security.SecurityException)
            {
            }
            return null;
        }

        public static string DisplayText(InputMode mode) =>
            mode == InputMode.English ? "英文" : "中文";
    }
}
