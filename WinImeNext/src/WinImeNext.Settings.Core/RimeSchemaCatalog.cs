using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace WinImeNext.Settings.Core
{
    public sealed class RimeSchemaDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string SourcePath { get; set; } = string.Empty;
        public string Group { get; set; } = string.Empty;
        public bool IsBuiltIn { get; set; }
    }

    public static class RimeSchemaCatalog
    {
        public static IReadOnlyList<RimeSchemaDefinition> Discover(
            string userDirectory,
            IEnumerable<string>? sharedDirectories = null)
        {
            var schemas = new Dictionary<string, RimeSchemaDefinition>(
                StringComparer.OrdinalIgnoreCase);
            var shared = sharedDirectories ?? DefaultSharedDirectories();
            foreach (var directory in shared.Reverse().Concat(new[] { userDirectory }))
            {
                if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
                    continue;
                IEnumerable<string> files;
                try
                {
                    files = Directory.EnumerateFiles(directory, "*.schema.yaml")
                        .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    continue;
                }
                foreach (var file in files)
                {
                    var schema = Parse(file);
                    if (schema == null)
                        continue;
                    schema.IsBuiltIn = !string.Equals(
                        Path.GetFullPath(directory),
                        Path.GetFullPath(userDirectory),
                        StringComparison.OrdinalIgnoreCase);
                    schema.Group = Classify(schema);
                    schemas[schema.Id] = schema;
                }
            }
            return schemas.Values
                .OrderBy(schema => GroupOrder(schema.Group))
                .ThenBy(schema => schema.Name, StringComparer.CurrentCulture)
                .ThenBy(schema => schema.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static RimeSchemaDefinition? Parse(string path)
        {
            if (!File.Exists(path))
                return null;
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
            var inSchema = false;
            string? id = null;
            string? name = null;
            var description = new StringBuilder();
            var readingDescription = false;
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd('\r');
                if (!inSchema)
                {
                    if (string.Equals(line.Trim(), "schema:", StringComparison.Ordinal))
                        inSchema = true;
                    continue;
                }
                if (line.Length > 0 && line[0] != ' ' && line[0] != '\t')
                    break;
                if (line.TrimStart().StartsWith('#'))
                    continue;
                var trimmed = line.Trim();
                var indent = line.Length - line.TrimStart().Length;
                if (indent <= 2)
                {
                    readingDescription = false;
                    if (trimmed.StartsWith("schema_id:", StringComparison.Ordinal))
                        id = Scalar(trimmed.Substring("schema_id:".Length));
                    else if (trimmed.StartsWith("name:", StringComparison.Ordinal))
                        name = Scalar(trimmed.Substring("name:".Length));
                    else if (trimmed.StartsWith("description:", StringComparison.Ordinal))
                    {
                        var value = Scalar(trimmed.Substring("description:".Length));
                        if (value.Length > 0 && value != "|" && value != ">")
                            description.Append(value);
                        readingDescription = value == "|" || value == ">";
                    }
                }
                else if (readingDescription && description.Length < 180)
                {
                    if (description.Length > 0)
                        description.Append(' ');
                    description.Append(trimmed);
                }
            }
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
                return null;
            return new RimeSchemaDefinition
            {
                Id = id!.Trim(),
                Name = name!.Trim(),
                Description = description.ToString().Trim(),
                SourcePath = path
            };
        }

        private static string Scalar(string value)
        {
            var text = value.Trim();
            var comment = text.IndexOf(" #", StringComparison.Ordinal);
            if (comment >= 0)
                text = text.Substring(0, comment).Trim();
            if (text.Length >= 2 &&
                ((text[0] == '"' && text[text.Length - 1] == '"') ||
                 (text[0] == '\'' && text[text.Length - 1] == '\'')))
                text = text.Substring(1, text.Length - 2);
            return text;
        }

        private static string Classify(RimeSchemaDefinition schema)
        {
            var text = schema.Id + " " + schema.Name;
            if (text.Contains("wubi", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("五笔") || text.Contains("五筆"))
                return "五笔";
            if (text.Contains("double_pinyin", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("双拼") || text.Contains("雙拼"))
                return "双拼";
            if (text.Contains("t9", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("九宫"))
                return "九宫格";
            if (schema.IsBuiltIn)
                return "小狼毫内置";
            return "拼音";
        }

        private static int GroupOrder(string group)
        {
            switch (group)
            {
                case "拼音": return 0;
                case "双拼": return 1;
                case "五笔": return 2;
                case "九宫格": return 3;
                default: return 4;
            }
        }

        private static IEnumerable<string> DefaultSharedDirectories()
        {
            var installRoot = WeaselLocator.FindLatestInstallRoot();
            if (!string.IsNullOrWhiteSpace(installRoot))
                yield return Path.Combine(installRoot!, "data");
        }
    }
}
