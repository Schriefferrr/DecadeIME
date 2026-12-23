using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WinImeNext.Settings.Core
{
    public static class RimeSchemaPreferences
    {
        private const string SelectionFileName = "decade-ime-schema.txt";
        private const string GeneratedHeader =
            "# 十年输入法：由设置中心维护方案顺序，其他自定义内容保持不变。";
        private static readonly string[] DefaultSchemaOrder =
        {
            "rime_ice", "wubi86", "wubi_pinyin", "wubi_trad",
            "double_pinyin", "double_pinyin_flypy", "double_pinyin_jiajia",
            "double_pinyin_sogou", "double_pinyin_mspy",
            "double_pinyin_abc", "double_pinyin_ziguang", "t9"
        };

        public static IReadOnlyList<string> PreferredOrder(
            IEnumerable<string> availableSchemaIds)
        {
            var available = availableSchemaIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var lookup = available.ToDictionary(
                id => id, id => id, StringComparer.OrdinalIgnoreCase);
            var result = new List<string>();
            foreach (var id in DefaultSchemaOrder)
            {
                if (lookup.TryGetValue(id, out var actual))
                    result.Add(actual);
            }
            foreach (var id in available)
            {
                if (!result.Contains(id, StringComparer.OrdinalIgnoreCase))
                    result.Add(id);
            }
            return result;
        }

        public static IReadOnlyList<RimeSchemaDefinition> OrderForDisplay(
            IEnumerable<RimeSchemaDefinition> schemas,
            IEnumerable<string>? deployedSchemaIds)
        {
            var all = schemas
                .Where(schema => !string.IsNullOrWhiteSpace(schema.Id))
                .GroupBy(schema => schema.Id, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();
            var lookup = all.ToDictionary(
                schema => schema.Id, schema => schema, StringComparer.OrdinalIgnoreCase);
            var result = new List<RimeSchemaDefinition>();
            foreach (var id in deployedSchemaIds ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(id) &&
                    lookup.TryGetValue(id.Trim(), out var schema) &&
                    !result.Contains(schema))
                    result.Add(schema);
            }
            foreach (var schema in all)
            {
                if (!result.Contains(schema))
                    result.Add(schema);
            }
            return result;
        }

        public static string DefaultCustomPath(string rimeDirectory) =>
            Path.Combine(rimeDirectory, "default.custom.yaml");

        public static IReadOnlyList<string> ReadEnabled(string yaml)
        {
            var result = new List<string>();
            var lines = yaml.Replace("\r\n", "\n").Split('\n');
            var inList = false;
            var listIndent = -1;
            foreach (var raw in lines)
            {
                var trimmed = raw.Trim();
                var indent = raw.Length - raw.TrimStart().Length;
                if (trimmed.StartsWith("schema_list:", StringComparison.Ordinal))
                {
                    inList = true;
                    listIndent = indent;
                    continue;
                }
                if (!inList)
                    continue;
                if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                    continue;
                if (indent <= listIndent)
                {
                    inList = false;
                    continue;
                }
                var match = Regex.Match(trimmed, @"^(?:-\s*)?schema\s*:\s*['""]?([^'""\s#]+)");
                if (match.Success)
                    result.Add(match.Groups[1].Value);
            }
            return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// Builds the list installed by the product: the user's current
        /// selection first, followed by every discovered Wubi and Shuangpin
        /// schema, then the bundled defaults. Existing unrelated choices are
        /// preserved so upgrading never removes a user's own scheme.
        /// </summary>
        public static IReadOnlyList<string> BuildInstallList(
            string? selectedSchema,
            IEnumerable<string>? previouslyEnabled,
            IEnumerable<string> availableSchemaIds,
            IEnumerable<string> preferredSchemaIds)
        {
            var available = availableSchemaIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var lookup = available.ToDictionary(
                id => id, id => id, StringComparer.OrdinalIgnoreCase);
            var result = new List<string>();

            void Add(string? id)
            {
                if (string.IsNullOrWhiteSpace(id) || !lookup.TryGetValue(id.Trim(), out var actual))
                    return;
                if (!result.Contains(actual, StringComparer.OrdinalIgnoreCase))
                    result.Add(actual);
            }

            // The selected scheme is the one Rime activates. The product
            // default puts rime_ice first, Wubi86 second, then the remaining
            // Wubi and Shuangpin schemes, regardless of the old saved order.
            var defaults = PreferredOrder(available)
                .Where(id => lookup.ContainsKey(id))
                .ToList();
            var effectiveSelected = string.IsNullOrWhiteSpace(selectedSchema)
                ? defaults.FirstOrDefault()
                : selectedSchema.Trim();
            if (!string.IsNullOrWhiteSpace(effectiveSelected) &&
                lookup.ContainsKey(effectiveSelected))
                Add(effectiveSelected);
            if (defaults.Contains("rime_ice", StringComparer.OrdinalIgnoreCase))
                Add("rime_ice");
            if (defaults.Contains("wubi86", StringComparer.OrdinalIgnoreCase))
                Add("wubi86");
            foreach (var id in defaults)
                Add(id);
            foreach (var id in previouslyEnabled ?? Array.Empty<string>())
                Add(id);
            foreach (var id in preferredSchemaIds)
                Add(id);
            return result;
        }

        public static IReadOnlyList<string> FindAdditionalSchemas(
            IEnumerable<RimeSchemaDefinition> schemas)
        {
            return schemas
                .Where(schema =>
                    string.Equals(schema.Group, "五笔", StringComparison.Ordinal) ||
                    string.Equals(schema.Group, "双拼", StringComparison.Ordinal))
                .Select(schema => schema.Id)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static IReadOnlyList<string> SaveInstallList(
            string rimeDirectory,
            string selectedSchema,
            IEnumerable<string> enabledSchemaIds)
        {
            var enabled = enabledSchemaIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var available = enabled
                .Where(id => File.Exists(Path.Combine(rimeDirectory, id + ".schema.yaml")))
                .ToList();
            if (!available.Contains(selectedSchema, StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("所选方案文件不存在：" + selectedSchema);
            var path = DefaultCustomPath(rimeDirectory);
            Directory.CreateDirectory(rimeDirectory);
            var existing = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
            var ordered = new List<string> { selectedSchema };
            ordered.AddRange(PreferredOrder(available));
            var updated = BuildCustomYaml(existing, selectedSchema, ordered);
            if (File.Exists(path) && updated != existing &&
                !File.Exists(path + ".before-decade-ime.bak"))
                File.Copy(path, path + ".before-decade-ime.bak");
            File.WriteAllText(path, updated, new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(rimeDirectory, SelectionFileName),
                selectedSchema,
                new UTF8Encoding(false));
            return ReadEnabled(updated);
        }

        public static string BuildCustomYaml(
            string? existing,
            string selectedSchema,
            IEnumerable<string>? previouslyEnabled = null)
        {
            if (string.IsNullOrWhiteSpace(selectedSchema))
                throw new ArgumentException("请选择一个输入方案。", nameof(selectedSchema));
            var selected = selectedSchema.Trim();
            var enabled = new List<string> { selected };
            if (previouslyEnabled != null)
            {
                foreach (var id in previouslyEnabled)
                {
                    if (!string.IsNullOrWhiteSpace(id) &&
                        !enabled.Contains(id, StringComparer.OrdinalIgnoreCase))
                        enabled.Add(id.Trim());
                }
            }
            // Keep the selected scheme first, then apply the product's stable
            // default order (rime_ice, wubi86, other Wubi, Shuangpin, t9).
            var ordered = new List<string> { selected };
            foreach (var id in PreferredOrder(enabled))
            {
                if (!ordered.Contains(id, StringComparer.OrdinalIgnoreCase))
                    ordered.Add(id);
            }
            enabled = ordered;

            var newline = existing != null && existing.Contains("\r\n") ? "\r\n" : "\n";
            var lines = (existing ?? string.Empty).Replace("\r\n", "\n").Split('\n').ToList();
            if (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
                lines.RemoveAt(lines.Count - 1);
            RemoveGeneratedHeader(lines);
            var patchIndex = lines.FindIndex(line =>
                string.Equals(line.TrimEnd(), "patch:", StringComparison.Ordinal));
            if (patchIndex < 0)
            {
                if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0)
                    lines.Add(string.Empty);
                lines.Add(GeneratedHeader);
                lines.Add("patch:");
                patchIndex = lines.Count - 1;
            }
            else
            {
                lines.Insert(patchIndex, GeneratedHeader);
                patchIndex++;
            }
            RemoveBlock(lines, patchIndex, "schema_list");
            RemoveBlock(lines, patchIndex, "switcher/fix_schema_list_order");

            var generated = new List<string>
            {
                "  schema_list:"
            };
            generated.AddRange(enabled.Select(id => "    - schema: " + id));
            generated.Add("  switcher/fix_schema_list_order: true");
            lines.InsertRange(patchIndex + 1, generated);
            return string.Join(newline, lines).TrimEnd() + newline;
        }

        public static IReadOnlyList<string> Save(
            string rimeDirectory,
            string selectedSchema,
            IEnumerable<string> availableSchemaIds)
        {
            var available = new HashSet<string>(
                availableSchemaIds, StringComparer.OrdinalIgnoreCase);
            if (!available.Contains(selectedSchema))
                throw new InvalidOperationException("所选方案文件不存在：" + selectedSchema);
            var path = DefaultCustomPath(rimeDirectory);
            Directory.CreateDirectory(rimeDirectory);
            var existing = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
            var existingEnabled = ReadEnabled(existing ?? string.Empty);
            var enabled = new List<string> { selectedSchema };
            enabled.AddRange(PreferredOrder(available));
            enabled.AddRange(existingEnabled);
            var updated = BuildCustomYaml(existing, selectedSchema, enabled);
            if (File.Exists(path) && updated != existing &&
                !File.Exists(path + ".before-decade-ime.bak"))
                File.Copy(path, path + ".before-decade-ime.bak");
            File.WriteAllText(path, updated, new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(rimeDirectory, SelectionFileName),
                selectedSchema,
                new UTF8Encoding(false));
            return ReadEnabled(updated);
        }

        public static string? LoadSelected(
            string rimeDirectory,
            IEnumerable<RimeSchemaDefinition> available)
        {
            var ids = available.Select(schema => schema.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var statePath = Path.Combine(rimeDirectory, SelectionFileName);
            if (File.Exists(statePath))
            {
                var saved = File.ReadAllText(statePath, Encoding.UTF8).Trim();
                if (ids.Contains(saved))
                    return ids.First(id => id.Equals(saved, StringComparison.OrdinalIgnoreCase));
            }
            var defaultPath = DefaultCustomPath(rimeDirectory);
            if (File.Exists(defaultPath))
            {
                var enabled = ReadEnabled(File.ReadAllText(defaultPath, Encoding.UTF8));
                var first = enabled.FirstOrDefault(ids.Contains);
                if (first != null)
                    return ids.First(id => id.Equals(first, StringComparison.OrdinalIgnoreCase));
            }
            return available.FirstOrDefault()?.Id;
        }

        private static void RemoveGeneratedHeader(List<string> lines)
        {
            for (var i = lines.Count - 1; i >= 0; i--)
            {
                if (lines[i].StartsWith("# 十年输入法：由设置中心维护方案顺序", StringComparison.Ordinal))
                    lines.RemoveAt(i);
            }
        }

        private static void RemoveBlock(List<string> lines, int patchIndex, string key)
        {
            for (var i = patchIndex + 1; i < lines.Count;)
            {
                var line = lines[i];
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                {
                    i++;
                    continue;
                }
                var indent = line.Length - line.TrimStart().Length;
                if (indent <= 2 && !trimmed.StartsWith(key + ":", StringComparison.Ordinal))
                {
                    i++;
                    continue;
                }
                if (indent == 2 && trimmed.StartsWith(key + ":", StringComparison.Ordinal))
                {
                    lines.RemoveAt(i);
                    while (i < lines.Count)
                    {
                        var child = lines[i];
                        if (child.Trim().Length == 0)
                        {
                            i++;
                            continue;
                        }
                        var childIndent = child.Length - child.TrimStart().Length;
                        if (childIndent <= 2)
                            break;
                        lines.RemoveAt(i);
                    }
                    continue;
                }
                i++;
            }
        }
    }
}
