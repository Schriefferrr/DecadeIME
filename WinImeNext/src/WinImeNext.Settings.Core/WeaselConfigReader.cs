using System;
using System.Collections.Generic;
using System.Globalization;

namespace WinImeNext.Settings.Core
{
    public static class WeaselConfigReader
    {
        private static readonly char[] LineSeparators = { '\r', '\n' };

        public static CandidateStyle? ParseGeneratedYaml(string yaml)
        {
            if (string.IsNullOrWhiteSpace(yaml))
                return null;

            var style = new CandidateStyle();
            var inColorScheme = false;
            var commentsHidden =
                yaml.Contains("comment_text_color: 0x00000000", StringComparison.OrdinalIgnoreCase) &&
                yaml.Contains("hilited_comment_text_color: 0x00000000", StringComparison.OrdinalIgnoreCase);
            foreach (var raw in yaml.Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = raw.TrimEnd();
                var trimmed = line.TrimStart();
                if (trimmed.Length == 0 || trimmed[0] == '#')
                    continue;
                if (trimmed == "preset_color_schemes:")
                {
                    inColorScheme = true;
                    continue;
                }
                if (!inColorScheme && trimmed == "style:")
                    continue;

                var colon = trimmed.IndexOf(':');
                if (colon <= 0)
                    continue;
                var key = trimmed.Substring(0, colon).Trim();
                var value = StripValue(trimmed.Substring(colon + 1));
                if (inColorScheme && line.Length - trimmed.Length == 6 && key == "name")
                {
                    style.DisplayName = value;
                    continue;
                }
                if (inColorScheme && line.Length - trimmed.Length == 4)
                    continue;
                Apply(style, key, value);
            }
            if (commentsHidden)
            {
                style.ShowEnglishComments = false;
                style.CommentTextColor = "#8064748B";
                style.HilitedCommentTextColor = "#CCFFFFFF";
            }
            return style;
        }

        private static void Apply(CandidateStyle style, string key, string value)
        {
            switch (key)
            {
                case "color_scheme":
                    style.ColorSchemeName = string.Equals(
                        value, "winime_next", StringComparison.OrdinalIgnoreCase)
                        ? "DecadeIme"
                        : value;
                    break;
                case "font_face": style.FontFace = value; break;
                case "label_font_face": style.LabelFontFace = value; break;
                case "comment_font_face": style.CommentFontFace = value; break;
                case "preedit_type": style.PreeditType = value; break;
                case "font_point": style.FontPoint = Double(value, style.FontPoint); break;
                case "label_font_point": style.LabelFontPoint = Double(value, style.LabelFontPoint); break;
                case "comment_font_point": style.CommentFontPoint = 10; break;
                case "horizontal": style.Horizontal = true; break;
                case "vertical_text": style.VerticalText = false; break;
                case "inline_preedit": style.InlinePreedit = false; break;
                case "paging_on_scroll": style.PagingOnScroll = Bool(value, style.PagingOnScroll); break;
                case "click_to_capture": style.ClickToCapture = Bool(value, style.ClickToCapture); break;
                case "label_format": style.LabelFormat = value; break;
                case "mark_text": style.MarkText = value; break;
                case "candidate_abbreviate_length": style.CandidateAbbreviateLength = Integer(value, style.CandidateAbbreviateLength); break;
                case "hover_type": style.HoverType = value; break;
                case "page_size": style.CandidateCount = Integer(value, style.CandidateCount); break;
                case "align_type": style.AlignType = "bottom"; break;
                case "border_width": style.BorderWidth = Integer(value, style.BorderWidth); break;
                case "margin_x": style.MarginX = Integer(value, style.MarginX); break;
                case "margin_y": style.MarginY = Integer(value, style.MarginY); break;
                case "spacing": style.Spacing = Integer(value, style.Spacing); break;
                case "candidate_spacing": style.CandidateSpacing = Integer(value, style.CandidateSpacing); break;
                case "hilite_spacing": style.HiliteSpacing = Integer(value, style.HiliteSpacing); break;
                case "hilite_padding": style.HilitePadding = Integer(value, style.HilitePadding); break;
                case "round_corner":
                case "corner_radius": style.CornerRadius = Integer(value, style.CornerRadius); break;
                case "shadow_radius": style.ShadowRadius = Integer(value, style.ShadowRadius); break;
                case "shadow_offset_x": style.ShadowOffsetX = Integer(value, style.ShadowOffsetX); break;
                case "shadow_offset_y": style.ShadowOffsetY = Integer(value, style.ShadowOffsetY); break;
                case "min_width": style.MinWidth = Integer(value, style.MinWidth); break;
                case "min_height": style.MinHeight = Integer(value, style.MinHeight); break;
                case "max_width": style.MaxWidth = 0; break;
                case "max_height": style.MaxHeight = Integer(value, style.MaxHeight); break;
                case "linespacing": style.LineSpacing = Integer(value, style.LineSpacing); break;
                case "baseline": style.Baseline = Integer(value, style.Baseline); break;
                case "text_color": style.TextColor = Color(value, style.TextColor); break;
                case "candidate_text_color": style.CandidateTextColor = Color(value, style.CandidateTextColor); break;
                case "comment_text_color": style.CommentTextColor = Color(value, style.CommentTextColor); break;
                case "label_color": style.LabelColor = Color(value, style.LabelColor); break;
                case "back_color": style.BackColor = Color(value, style.BackColor); break;
                case "candidate_back_color": style.CandidateBackColor = Color(value, style.CandidateBackColor); break;
                case "border_color": style.BorderColor = Color(value, style.BorderColor); break;
                case "shadow_color": style.ShadowColor = Color(value, style.ShadowColor); break;
                case "hilited_text_color": style.HilitedTextColor = Color(value, style.HilitedTextColor); break;
                case "hilited_back_color": style.HilitedBackColor = Color(value, style.HilitedBackColor); break;
                case "hilited_label_color": style.HilitedLabelColor = Color(value, style.HilitedLabelColor); break;
                case "hilited_candidate_text_color": style.HilitedCandidateTextColor = Color(value, style.HilitedCandidateTextColor); break;
                case "hilited_candidate_back_color": style.HilitedCandidateBackColor = Color(value, style.HilitedCandidateBackColor); break;
                case "hilited_comment_text_color": style.HilitedCommentTextColor = Color(value, style.HilitedCommentTextColor); break;
                case "candidate_shadow_color": style.CandidateShadowColor = Color(value, style.CandidateShadowColor); break;
                case "hilited_candidate_shadow_color": style.HilitedCandidateShadowColor = Color(value, style.HilitedCandidateShadowColor); break;
            }
        }

        private static string StripValue(string value)
        {
            var text = value.Trim();
            if (text.StartsWith('"'))
            {
                text = text.Length >= 2 && text.EndsWith('"')
                    ? text.Substring(1, text.Length - 2)
                    : text.TrimStart('"');
                return text.Replace("\\\"", "\"").Replace("\\\\", "\\");
            }
            var comment = text.IndexOf(" #", StringComparison.Ordinal);
            return (comment >= 0 ? text.Substring(0, comment) : text).Trim();
        }

        private static double Double(string value, double fallback) =>
            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;

        private static int Integer(string value, int fallback) =>
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;

        private static bool Bool(string value, bool fallback) =>
            bool.TryParse(value, out var parsed) ? parsed : fallback;

        private static string Color(string value, string fallback)
        {
            var parsed = ColorCode.FromWeasel(value);
            return string.IsNullOrEmpty(parsed) ? fallback : parsed;
        }
    }
}
