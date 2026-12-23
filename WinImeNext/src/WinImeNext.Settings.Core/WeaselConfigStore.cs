using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace WinImeNext.Settings.Core
{
    public sealed class WeaselConfigStore
    {
        public WeaselConfigStore(string? rimeDirectory = null)
        {
            RimeDirectory = rimeDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Rime");
        }

        public string RimeDirectory { get; }
        public string CustomPath => Path.Combine(RimeDirectory, "weasel.custom.yaml");
        public string BackupPath => CustomPath + ".bak";
        public string SchemaCustomPath => Path.Combine(RimeDirectory, "rime_ice.custom.yaml");
        public string SchemaBackupPath => SchemaCustomPath + ".bak";

        public IReadOnlyList<string> GetEnabledSchemaIds()
        {
            var defaultCustom = RimeSchemaPreferences.DefaultCustomPath(RimeDirectory);
            var ids = File.Exists(defaultCustom)
                ? RimeSchemaPreferences.ReadEnabled(File.ReadAllText(defaultCustom, Encoding.UTF8))
                : Array.Empty<string>();
            return ids.Count > 0
                ? ids
                : File.Exists(SchemaCustomPath)
                    ? new[] { "rime_ice" }
                    : Array.Empty<string>();
        }

        private List<string> GetExistingSchemaCustomizations()
        {
            var customFiles = Directory.EnumerateFiles(
                    RimeDirectory, "*.custom.yaml", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => name != null && name.EndsWith(".custom", StringComparison.Ordinal))
                .Select(name => name!.Substring(0, name.Length - ".custom".Length))
                .Where(id => id != "weasel")
                .Where(id => File.Exists(Path.Combine(RimeDirectory, id + ".schema.yaml")))
                .ToList();
            return customFiles;
        }

        private IReadOnlyList<string> SchemaIdsToUpdate()
        {
            var ids = GetEnabledSchemaIds();
            if (ids.Count > 0)
                return ids;
            var existing = GetExistingSchemaCustomizations();
            if (existing.Count > 0)
                return existing;
            return File.Exists(SchemaCustomPath) ? new[] { "rime_ice" } : Array.Empty<string>();
        }

        public string Save(CandidateStyle style)
        {
            Directory.CreateDirectory(RimeDirectory);
            if (File.Exists(CustomPath))
                File.Copy(CustomPath, BackupPath, true);
            var yaml = WeaselConfigWriter.BuildCustomYaml(style);
            File.WriteAllText(CustomPath, yaml, new UTF8Encoding(false));
            foreach (var id in SchemaIdsToUpdate())
            {
                if (File.Exists(RimeSchemaPreferences.DefaultCustomPath(RimeDirectory)) &&
                    !File.Exists(Path.Combine(RimeDirectory, id + ".schema.yaml")))
                    continue;
                var customPath = Path.Combine(RimeDirectory, id + ".custom.yaml");
                var backupPath = customPath + ".bak";
                var schemaYaml = File.Exists(customPath)
                    ? File.ReadAllText(customPath, Encoding.UTF8)
                    : null;
                var updatedSchema = RimePreferences.Upsert(schemaYaml, style);
                if (File.Exists(customPath) && updatedSchema != schemaYaml)
                    File.Copy(customPath, backupPath, true);
                File.WriteAllText(customPath, updatedSchema, new UTF8Encoding(false));
            }
            return CustomPath;
        }

        public string InstallModeBridge()
        {
            var luaDirectory = Path.Combine(RimeDirectory, "lua");
            Directory.CreateDirectory(luaDirectory);
            var path = Path.Combine(luaDirectory, RimeModeBridge.ScriptFileName);
            File.WriteAllText(path, RimeModeBridge.Script, new UTF8Encoding(false));
            return path;
        }

        public string? ReadExisting() =>
            File.Exists(CustomPath) ? File.ReadAllText(CustomPath, Encoding.UTF8) : null;

        public CandidateStyle? Load()
        {
            if (ReadExisting() is not string yaml ||
                WeaselConfigReader.ParseGeneratedYaml(yaml) is not CandidateStyle style)
                return null;
            foreach (var id in GetEnabledSchemaIds())
            {
                var customPath = Path.Combine(RimeDirectory, id + ".custom.yaml");
                if (File.Exists(customPath))
                {
                    RimePreferences.ApplyTo(File.ReadAllText(customPath, Encoding.UTF8), style);
                    break;
                }
            }
            if (style.CandidateCount == new CandidateStyle().CandidateCount)
            {
                foreach (var id in GetExistingSchemaCustomizations())
                {
                    var customPath = Path.Combine(RimeDirectory, id + ".custom.yaml");
                    if (!File.Exists(customPath))
                        continue;
                    RimePreferences.ApplyTo(File.ReadAllText(customPath, Encoding.UTF8), style);
                    if (style.CandidateCount != new CandidateStyle().CandidateCount)
                        break;
                }
            }
            return style;
        }

        public bool RestoreBackup()
        {
            if (!File.Exists(BackupPath))
                return false;
            File.Copy(BackupPath, CustomPath, true);
            return true;
        }
    }
}
