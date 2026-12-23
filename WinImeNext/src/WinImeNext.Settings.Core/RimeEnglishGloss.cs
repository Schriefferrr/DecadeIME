using System;
using System.IO;
using System.Text;

namespace WinImeNext.Settings.Core
{
    /// <summary>Installs the offline English-gloss filter and its compact dictionary.</summary>
    public static class RimeEnglishGloss
    {
        public const string ScriptFileName = "decade_en_gloss.lua";
        public const string DataScriptFileName = "decade_en_gloss_data.lua";
        public const string CommitScriptFileName = "decade_en_commit.lua";
        public const string PhraseScriptFileName = "decade_en_phrases.lua";
        public const string PhraseDictionaryFileName = "decade_en_phrases.tsv";
        public const string DictionaryFileName = "decade_en_gloss.tsv";

        public static string Install(string rimeDirectory)
        {
            if (string.IsNullOrWhiteSpace(rimeDirectory))
                throw new ArgumentException("Rime directory is required.", nameof(rimeDirectory));
            var luaDirectory = Path.Combine(rimeDirectory, "lua");
            Directory.CreateDirectory(luaDirectory);
            var target = Path.Combine(luaDirectory, ScriptFileName);
            WriteEmbeddedText(luaDirectory, RimeModeBridge.ScriptFileName,
                "WinImeNext.Settings.Core.Assets." + RimeModeBridge.ScriptFileName);
            WriteEmbeddedText(luaDirectory, ScriptFileName,
                "WinImeNext.Settings.Core.Assets." + ScriptFileName);
            WriteEmbeddedText(luaDirectory, DataScriptFileName,
                "WinImeNext.Settings.Core.Assets." + DataScriptFileName);
            WriteEmbeddedText(luaDirectory, CommitScriptFileName,
                "WinImeNext.Settings.Core.Assets." + CommitScriptFileName);
            WriteEmbeddedText(luaDirectory, PhraseScriptFileName,
                "WinImeNext.Settings.Core.Assets." + PhraseScriptFileName);
            WriteEmbeddedText(luaDirectory, PhraseDictionaryFileName,
                "WinImeNext.Settings.Core.Assets." + PhraseDictionaryFileName);
            var dictionaryTarget = Path.Combine(luaDirectory, DictionaryFileName);
            using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(
                "WinImeNext.Settings.Core.Assets.decade_en_gloss.tsv");
            if (stream == null)
                throw new InvalidOperationException("Embedded English-gloss dictionary is missing.");
            using var output = File.Create(dictionaryTarget);
            stream.CopyTo(output);
            return target;
        }

        private static void WriteEmbeddedText(
            string directory,
            string fileName,
            string resourceName)
        {
            using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
                throw new InvalidOperationException("Embedded Rime asset is missing: " + resourceName);
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            File.WriteAllText(
                Path.Combine(directory, fileName),
                reader.ReadToEnd(),
                new UTF8Encoding(false));
        }

        public static string Script
        {
            get
            {
                using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(
                    "WinImeNext.Settings.Core.Assets.decade_en_gloss.lua");
                if (stream == null)
                    throw new InvalidOperationException("Embedded English-gloss Lua script is missing.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                return reader.ReadToEnd();
            }
        }

        public static string DataScript
        {
            get
            {
                using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(
                    "WinImeNext.Settings.Core.Assets." + DataScriptFileName);
                if (stream == null)
                    throw new InvalidOperationException("Embedded English-gloss shared cache is missing.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                return reader.ReadToEnd();
            }
        }

        public static string CommitScript
        {
            get
            {
                using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(
                    "WinImeNext.Settings.Core.Assets." + CommitScriptFileName);
                if (stream == null)
                    throw new InvalidOperationException("Embedded English-commit processor is missing.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                return reader.ReadToEnd();
            }
        }

        public static string PhraseScript
        {
            get
            {
                using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(
                    "WinImeNext.Settings.Core.Assets." + PhraseScriptFileName);
                if (stream == null)
                    throw new InvalidOperationException("Embedded phrase translator is missing.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                return reader.ReadToEnd();
            }
        }

        public static string PhraseDictionary
        {
            get
            {
                using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(
                    "WinImeNext.Settings.Core.Assets." + PhraseDictionaryFileName);
                if (stream == null)
                    throw new InvalidOperationException("Embedded phrase dictionary is missing.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                return reader.ReadToEnd();
            }
        }

        public static string Dictionary
        {
            get
            {
                using var stream = typeof(RimeEnglishGloss).Assembly.GetManifestResourceStream(
                    "WinImeNext.Settings.Core.Assets." + DictionaryFileName);
                if (stream == null)
                    throw new InvalidOperationException("Embedded English-gloss dictionary is missing.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                return reader.ReadToEnd();
            }
        }
    }
}
