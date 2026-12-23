using System;
using System.IO;
using System.Text;

namespace WinImeNext.Settings.Core
{
    public static class RimeModeBridge
    {
        public const string ScriptFileName = "decade_mode_bridge.lua";

        public static string Script
        {
            get
            {
                using var stream = typeof(RimeModeBridge).Assembly.GetManifestResourceStream(
                    "WinImeNext.Settings.Core.Assets." + ScriptFileName);
                if (stream == null)
                    throw new InvalidOperationException("Embedded mode-bridge Lua script is missing.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                return reader.ReadToEnd();
            }
        }

        public static string Upsert(string? existing)
        {
            var normalized = (existing ?? string.Empty)
                .Replace("\r\n", "\n").Replace('\r', '\n');
            if (string.Equals(normalized.TrimEnd('\n'), Script.TrimEnd('\n'), StringComparison.Ordinal))
                return Script;
            return Script;
        }
    }
}
