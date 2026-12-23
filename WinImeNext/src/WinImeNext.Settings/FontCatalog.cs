using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace WinImeNext.Settings
{
    public sealed class FontEntry
    {
        public FontEntry(string familyName, string displayName, FontFamily previewFontFamily, bool bundled)
        {
            FamilyName = familyName;
            DisplayName = displayName;
            PreviewFontFamily = previewFontFamily;
            IsBundled = bundled;
        }

        public string FamilyName { get; }
        public string DisplayName { get; }
        public FontFamily PreviewFontFamily { get; }
        public bool IsBundled { get; }

        public override string ToString() => DisplayName;
    }

    public static class FontCatalog
    {
        public const int VisibleEntryLimit = 10;

        private static readonly IReadOnlyList<FontEntry> Entries = BuildEntries();

        public static IReadOnlyList<FontEntry> All => Entries;

        public static FontFamily Resolve(string familyName)
        {
            var entry = Entries.FirstOrDefault(item =>
                string.Equals(item.FamilyName, familyName, StringComparison.OrdinalIgnoreCase));
            return entry?.PreviewFontFamily ?? new FontFamily(familyName);
        }

        public static FontEntry Ensure(string familyName)
        {
            var existing = Entries.FirstOrDefault(item =>
                string.Equals(item.FamilyName, familyName, StringComparison.OrdinalIgnoreCase));
            return existing ?? new FontEntry(familyName, familyName, new FontFamily(familyName), false);
        }

        private static List<FontEntry> BuildEntries()
        {
            var result = new List<FontEntry>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Add(result, names, "Microsoft YaHei", "微软雅黑  ·  Microsoft YaHei", null);
            Add(result, names, "Noto Sans SC", "思源黑体  ·  Noto Sans SC", null);
            Add(result, names, "Noto Serif SC", "思源宋体  ·  Noto Serif SC", null);
            Add(result, names, "KaiTi", "楷体  ·  KaiTi", null);
            Add(result, names, "FangSong", "仿宋  ·  FangSong", null);
            Add(result, names, "SimSun", "宋体  ·  SimSun", null);
            Add(result, names, "DengXian", "等线  ·  DengXian", null);

            AddBundled(result, names, "Ma Shan Zheng", "马善政毛笔楷书  ·  Ma Shan Zheng", "MaShanZheng-Regular.ttf");
            AddBundled(result, names, "ZCOOL KuaiLe", "站酷快乐体  ·  ZCOOL KuaiLe", "ZCOOLKuaiLe-Regular.ttf");
            AddBundled(result, names, "ZCOOL XiaoWei", "站酷小薇体  ·  ZCOOL XiaoWei", "ZCOOLXiaoWei-Regular.ttf");

            // Keep the curated entries above as the only visible choices. A
            // previously saved font outside this list is inserted by the
            // caller when loading a style.
            return result;
        }

        private static void AddBundled(
            List<FontEntry> result,
            HashSet<string> names,
            string familyName,
            string displayName,
            string fileName)
        {
            // Bundled fonts are installed into the current user's font
            // collection at startup, so resolve them by family name. This
            // avoids a pack:// URI that is invalid outside a WPF Application.
            var previewFamily = new FontFamily(familyName);
            if (names.Add(familyName))
                result.Add(new FontEntry(familyName, displayName, previewFamily, true));
        }

        private static void Add(
            List<FontEntry> result,
            HashSet<string> names,
            string familyName,
            string displayName,
            FontFamily? family)
        {
            if (names.Add(familyName))
                result.Add(new FontEntry(familyName, displayName, family ?? new FontFamily(familyName), false));
        }
    }
}
