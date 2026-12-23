using System;
using System.Collections.Generic;

namespace WinImeNext.Settings.Core
{
    public sealed class CandidateStyle
    {
        private static readonly char[] InvalidSchemeCharacters = { ' ', ':', '#', '[', ']' };
        private static readonly char[] InvalidShortcutCharacters = { ' ', '\t', '\r', '\n', ':', '#', '[', ']' };
        private static readonly HashSet<string> ValidShortcutKeys = BuildValidShortcutKeys();

        public string ColorSchemeName { get; set; } = "DecadeIme";
        public string DisplayName { get; set; } = "十年输入法";
        public string FontFace { get; set; } = "Microsoft YaHei";
        public string LabelFontFace { get; set; } = "Microsoft YaHei";
        public string CommentFontFace { get; set; } = "Segoe UI Semilight";
        public string PreeditType { get; set; } = "composition";
        public double FontPoint { get; set; } = 14;
        public double LabelFontPoint { get; set; } = 14;
        public double CommentFontPoint { get; set; } = 10;
        public bool Horizontal { get; set; } = true;
        public bool VerticalText { get; set; }
        public bool InlinePreedit { get; set; }
        public bool PagingOnScroll { get; set; }
        public bool ClickToCapture { get; set; }
        public string LabelFormat { get; set; } = "%s.";
        public string MarkText { get; set; } = string.Empty;
        public int CandidateAbbreviateLength { get; set; }
        public string HoverType { get; set; } = "none";
        public int CandidateCount { get; set; } = 5;
        public bool ArrowKeyPaging { get; set; } = true;
        public bool CommaPeriodKeyPaging { get; set; }
        public bool ControlSpaceModeSwitch { get; set; }
        public bool ShiftModeSwitch { get; set; }
        // Ctrl is reserved for the fixed candidate and English-commit chords.
        public bool ControlModeSwitch { get; set; }
        public bool ShiftSpaceFullShape { get; set; }
        public bool ControlPeriodAsciiPunctuation { get; set; } = true;
        public bool MinusEqualKeyPaging { get; set; }
        public bool BracketKeyPaging { get; set; }
        public bool ShowEnglishComments { get; set; } = true;
        // Retained for configuration compatibility; RimePreferences always
        // writes the fixed Control+Up binding.
        public string EnglishCommitShortcut { get; set; } = RimePreferences.EnglishCommitShortcut;

        public int BorderWidth { get; set; } = 1;
        public int MarginX { get; set; } = 12;
        public int MarginY { get; set; } = 8;
        public int Spacing { get; set; } = 8;
        public int CandidateSpacing { get; set; } = 6;
        public int HiliteSpacing { get; set; } = 4;
        public int HilitePadding { get; set; } = 4;
        public int CornerRadius { get; set; } = 10;
        public int ShadowRadius { get; set; }
        public int ShadowOffsetX { get; set; } = 2;
        public int ShadowOffsetY { get; set; } = 2;
        public int MinWidth { get; set; } = 160;
        public int MinHeight { get; set; }
        public int MaxWidth { get; set; }
        public int MaxHeight { get; set; }
        public int LineSpacing { get; set; }
        public int Baseline { get; set; }
        public string AlignType { get; set; } = "bottom";

        public string TextColor { get; set; } = "#000000";
        public string CandidateTextColor { get; set; } = "#1F2937";
        public string CommentTextColor { get; set; } = "#8064748B";
        public string LabelColor { get; set; } = "#64748B";
        public string BackColor { get; set; } = "#FFFFFF";
        public string CandidateBackColor { get; set; } = "#00FFFFFF";
        public string BorderColor { get; set; } = "#CBD5E1";
        public string ShadowColor { get; set; } = "#33000000";
        public string HilitedTextColor { get; set; } = "#000000";
        public string HilitedBackColor { get; set; } = "#00000000";
        public string HilitedLabelColor { get; set; } = "#FFFFFF";
        public string HilitedCandidateTextColor { get; set; } = "#FFFFFF";
        public string HilitedCandidateBackColor { get; set; } = "#0F766E";
        public string HilitedCommentTextColor { get; set; } = "#CCFFFFFF";
        public string CandidateShadowColor { get; set; } = "#00000000";
        public string HilitedCandidateShadowColor { get; set; } = "#00000000";

        public IEnumerable<string> Validate()
        {
            if (string.IsNullOrWhiteSpace(ColorSchemeName))
                yield return "配色方案标识不能为空。";
            if (ColorSchemeName.IndexOfAny(InvalidSchemeCharacters) >= 0)
                yield return "配色方案标识不能包含空格或 YAML 控制字符。";
            if (string.IsNullOrWhiteSpace(DisplayName))
                yield return "显示名称不能为空。";
            if (!Horizontal)
                yield return "候选框固定为横排。";
            if (FontPoint < 6 || FontPoint > 72)
                yield return "候选字号必须在 6 到 72 之间。";
            if (LabelFontPoint < 6 || LabelFontPoint > 72)
                yield return "序号字号必须在 6 到 72 之间。";
            if (CommentFontPoint < 6 || CommentFontPoint > 72)
                yield return "注释字号必须在 6 到 72 之间。";
            if (!IsValidShortcut(EnglishCommitShortcut))
                yield return "英文上屏快捷键格式无效，请使用 Control、Alt、Shift 和按键名并用 + 连接。";
            if (CandidateCount < 1 || CandidateCount > 10)
                yield return "候选词数量必须在 1 到 10 之间。";
            if (BorderWidth < 0 || BorderWidth > 32)
                yield return "边框宽度必须在 0 到 32 之间。";
            if (MarginX < 0 || MarginY < 0 || Spacing < 0 || CandidateSpacing < 0 ||
                HiliteSpacing < 0 || HilitePadding < 0)
                yield return "间距和边距不能为负数。";
            if (CornerRadius < 0 || CornerRadius > 64)
                yield return "圆角半径必须在 0 到 64 之间。";
            if (ShadowRadius < 0 || ShadowRadius > 64)
                yield return "阴影半径必须在 0 到 64 之间。";
            if (MinWidth < 0 || MinHeight < 0 || MaxWidth < 0 || MaxHeight < 0)
                yield return "最小/最大尺寸不能为负数。";
            if (MaxWidth > 0 && MaxWidth < MinWidth)
                yield return "最大宽度不能小于最小宽度。";
            if (MaxHeight > 0 && MaxHeight < MinHeight)
                yield return "最大高度不能小于最小高度。";
            foreach (var color in new[]
            {
                TextColor, CandidateTextColor, CommentTextColor, LabelColor,
                BackColor, CandidateBackColor, BorderColor, ShadowColor, HilitedTextColor,
                HilitedBackColor, HilitedLabelColor, HilitedCandidateTextColor,
                HilitedCandidateBackColor, HilitedCommentTextColor,
                CandidateShadowColor,
                HilitedCandidateShadowColor
            })
            {
                if (!ColorCode.IsValid(color))
                {
                    yield return $"颜色值无效：{color}";
                    yield break;
                }
            }
        }

        public static bool IsValidShortcut(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            var parts = value!.Split('+');
            if (parts.Length < 2 || parts.Length > 4)
                return false;
            var modifiers = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < parts.Length; i++)
            {
                var part = parts[i].Trim();
                if (part.Length == 0 || part.IndexOfAny(InvalidShortcutCharacters) >= 0)
                    return false;
                if (i < parts.Length - 1)
                {
                    if (part != "Control" && part != "Alt" && part != "Shift")
                        return false;
                    if (!modifiers.Add(part))
                        return false;
                }
            }
            var key = parts[parts.Length - 1].Trim();
            return modifiers.Count > 0 && ValidShortcutKeys.Contains(key);
        }

        private static HashSet<string> BuildValidShortcutKeys()
        {
            var keys = new HashSet<string>(StringComparer.Ordinal)
            {
                "Return", "space", "Tab", "Escape", "BackSpace", "Delete",
                "Insert", "Home", "End", "Page_Up", "Page_Down", "Prior", "Next",
                "Left", "Up", "Right", "Down", "Print", "Pause", "Menu",
                "KP_Decimal", "KP_Multiply", "KP_Add", "KP_Subtract", "KP_Divide",
                "KP_Enter", "KP_Space", "KP_Tab", "KP_Delete", "KP_Home",
                "KP_Left", "KP_Up", "KP_Right", "KP_Down", "KP_Prior",
                "KP_Page_Up", "KP_Next", "KP_Page_Down", "KP_End", "KP_Begin",
                "KP_Insert", "KP_Equal", "KP_0", "KP_1", "KP_2", "KP_3", "KP_4",
                "KP_5", "KP_6", "KP_7", "KP_8", "KP_9",
                "Cancel", "Clear", "Caps_Lock", "Scroll_Lock", "Num_Lock",
                "Select", "Execute", "Help", "Linefeed",
                "exclam", "quotedbl", "numbersign", "dollar", "percent",
                "ampersand", "apostrophe", "parenleft", "parenright", "asterisk",
                "plus", "comma", "minus", "period", "slash", "colon", "semicolon",
                "less", "equal", "greater", "question", "at", "bracketleft",
                "backslash", "bracketright", "asciicircum", "underscore", "grave",
                "braceleft", "bar", "braceright", "asciitilde"
            };
            for (var letter = 'a'; letter <= 'z'; letter++)
                keys.Add(letter.ToString());
            for (var digit = '0'; digit <= '9'; digit++)
                keys.Add(digit.ToString());
            for (var function = 1; function <= 24; function++)
                keys.Add("F" + function);
            return keys;
        }
    }

    public static class ColorCode
    {
        public static bool IsValid(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            var hex = value![0] == '#' ? value.Substring(1) : value;
            if (hex.Length != 6 && hex.Length != 8)
                return false;
            foreach (var c in hex)
            {
                if (!Uri.IsHexDigit(c))
                    return false;
            }
            return true;
        }

        public static string ToWeasel(string value)
        {
            if (!IsValid(value))
                throw new ArgumentException("Invalid color code.", nameof(value));
            var hex = value[0] == '#' ? value.Substring(1) : value;
            if (hex.Length == 6)
                hex = "FF" + hex;
            return "0x" + hex;
        }

        public static string FromWeasel(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;
            var hex = value.Trim();
            if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                hex = hex.Substring(2);
            if (hex.Length == 6)
                hex = "FF" + hex;
            return hex.Length == 8 ? "#" + hex : string.Empty;
        }
    }
}
