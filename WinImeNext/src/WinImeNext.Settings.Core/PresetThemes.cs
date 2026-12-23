using System;
using System.Collections.Generic;

namespace WinImeNext.Settings.Core
{
    public sealed class PresetTheme
    {
        public PresetTheme(string id, string displayName, CandidateStyle style)
        {
            Id = id;
            DisplayName = displayName;
            Style = style;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public CandidateStyle Style { get; }
    }

    public static class PresetThemes
    {
        public static IReadOnlyList<PresetTheme> All { get; } = new[]
        {
            new PresetTheme("teal", "十年青瓷", new CandidateStyle()),
            new PresetTheme("ocean", "深海", new CandidateStyle
            {
                DisplayName = "深海",
                BackColor = "#0B1F33", BorderColor = "#1E4C6B",
                CandidateTextColor = "#D8EEFF", HilitedCandidateBackColor = "#1976A8",
                HilitedCandidateTextColor = "#FFFFFF", HilitedLabelColor = "#FFFFFF",
                LabelColor = "#8DB9D6",
                CommentTextColor = "#8DB9D6",
                HilitedCommentTextColor = "#D8EEFF",
                ShadowColor = "#55000000"
            }),
            new PresetTheme("ink", "墨黑", new CandidateStyle
            {
                DisplayName = "墨黑",
                BackColor = "#171717", BorderColor = "#3A3A3A",
                CandidateTextColor = "#F1F1F1", HilitedCandidateBackColor = "#E8E8E8",
                HilitedCandidateTextColor = "#171717", HilitedLabelColor = "#171717",
                LabelColor = "#A6A6A6",
                CommentTextColor = "#A6A6A6",
                HilitedCommentTextColor = "#171717",
                ShadowColor = "#66000000"
            }),
            new PresetTheme("sand", "暖砂", new CandidateStyle
            {
                DisplayName = "暖砂",
                BackColor = "#FFF8EC", BorderColor = "#D9B98C",
                CandidateTextColor = "#3F2D1E", HilitedCandidateBackColor = "#B45F32",
                HilitedCandidateTextColor = "#FFFFFF", HilitedLabelColor = "#FFFFFF",
                LabelColor = "#8C6A4A",
                CommentTextColor = "#8C6A4A",
                HilitedCommentTextColor = "#FFF8EC",
                ShadowColor = "#33000000"
            })
        };

        public static void ApplyPalette(CandidateStyle target, PresetTheme theme)
        {
            if (target == null)
                ArgumentNullException.ThrowIfNull(target);
            if (theme == null)
                ArgumentNullException.ThrowIfNull(theme);

            var palette = theme.Style;
            target.DisplayName = palette.DisplayName;
            target.CandidateTextColor = palette.CandidateTextColor;
            target.CommentTextColor = palette.CommentTextColor;
            target.LabelColor = palette.LabelColor;
            target.BackColor = palette.BackColor;
            target.CandidateBackColor = palette.CandidateBackColor;
            target.BorderColor = palette.BorderColor;
            target.ShadowColor = palette.ShadowColor;
            target.HilitedLabelColor = palette.HilitedLabelColor;
            target.HilitedCandidateTextColor = palette.HilitedCandidateTextColor;
            target.HilitedCandidateBackColor = palette.HilitedCandidateBackColor;
            target.HilitedCommentTextColor = palette.HilitedCommentTextColor;
            target.CandidateShadowColor = palette.CandidateShadowColor;
            target.HilitedCandidateShadowColor = palette.HilitedCandidateShadowColor;
        }
    }
}
