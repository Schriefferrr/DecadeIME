using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Core.Tests
{
    [TestClass]
    public sealed class WeaselConfigWriterTests
    {
        [TestMethod]
        public void BuildCustomYamlWritesPatchStyleAndColorScheme()
        {
            var yaml = WeaselConfigWriter.BuildCustomYaml(new CandidateStyle());

            StringAssert.Contains(yaml, "patch:");
            StringAssert.Contains(yaml, "  show_notifications:");
            StringAssert.Contains(yaml, "    - schema");
            Assert.IsFalse(yaml.Contains("show_notifications: true"));
            StringAssert.Contains(yaml, "  show_notifications_time: 1200");
            StringAssert.Contains(yaml, "  style:");
            StringAssert.Contains(yaml, "color_scheme: \"DecadeIme\"");
            StringAssert.Contains(yaml, "horizontal: true");
            StringAssert.Contains(yaml, "vertical_text: false");
            StringAssert.Contains(yaml, "inline_preedit: false");
            StringAssert.Contains(yaml, "preedit_type: \"composition\"");
            StringAssert.Contains(yaml, "text_color: 0xFF000000");
            StringAssert.Contains(yaml, "hilited_text_color: 0xFF000000");
            StringAssert.Contains(yaml, "hilited_back_color: 0x00000000");
            StringAssert.Contains(yaml, "display_tray_icon: false");
            StringAssert.Contains(yaml, "ascii_tip_follow_cursor: false");
            StringAssert.Contains(yaml, "    round_corner: 10");
            StringAssert.Contains(yaml, "    DecadeIme:");
            StringAssert.Contains(yaml, "    color_format: \"argb\"");
            StringAssert.Contains(yaml, "back_color: 0xFFFFFFFF");
            StringAssert.Contains(yaml, "candidate_back_color: 0x00FFFFFF");
            StringAssert.Contains(yaml, "hilited_candidate_back_color: 0xFF0F766E");
            StringAssert.Contains(yaml, "hilited_label_color: 0xFFFFFFFF");
            StringAssert.Contains(yaml, "candidate_shadow_color: 0x00000000");
            StringAssert.Contains(yaml, "hilited_candidate_shadow_color: 0x00000000");
            Assert.IsFalse(yaml.Contains("  menu:\n", StringComparison.Ordinal));
            Assert.IsFalse(yaml.Contains("page_size", StringComparison.Ordinal));
        }

        [TestMethod]
        public void BuildCustomYamlKeepsHorizontalLayoutAndReflectsCustomFont()
        {
            var style = new CandidateStyle
            {
                FontFace = "Microsoft JhengHei",
                FontPoint = 18,
                CandidateSpacing = 12
            };

            var yaml = WeaselConfigWriter.BuildCustomYaml(style);

            StringAssert.Contains(yaml, "horizontal: true");
            StringAssert.Contains(yaml, "font_face: \"Microsoft JhengHei\"");
            StringAssert.Contains(yaml, "font_point: 18");
            StringAssert.Contains(yaml, "candidate_spacing: 12");
        }

        [TestMethod]
        public void NonHorizontalStyleIsRejected()
        {
            var style = new CandidateStyle { Horizontal = false };

            StringAssert.Contains(string.Join("\n", style.Validate()), "固定为横排");
        }

        [TestMethod]
        public void ParsingLegacyVerticalFlagsKeepsHorizontalLayout()
        {
            var yaml = "patch:\n  style:\n    horizontal: false\n    vertical_text: true\n    inline_preedit: true\n";

            var parsed = WeaselConfigReader.ParseGeneratedYaml(yaml);

            Assert.IsNotNull(parsed);
            Assert.IsTrue(parsed!.Horizontal);
            Assert.IsFalse(parsed.VerticalText);
            Assert.IsFalse(parsed.InlinePreedit);
        }

        [TestMethod]
        public void ValidateRejectsInvalidColorAndTooSmallFont()
        {
            var style = new CandidateStyle
            {
                FontPoint = 2,
                BackColor = "not-a-color"
            };

            var errors = string.Join("\n", style.Validate());

            StringAssert.Contains(errors, "候选字号必须在 6 到 72 之间");
            StringAssert.Contains(errors, "颜色值无效");
            Assert.ThrowsException<InvalidOperationException>(
                () => WeaselConfigWriter.BuildCustomYaml(style));
        }

        [TestMethod]
        public void ParseGeneratedYamlRoundTripsEditableValues()
        {
            var original = new CandidateStyle
            {
                Horizontal = true,
                FontFace = "Microsoft JhengHei",
                FontPoint = 18,
                CandidateSpacing = 12,
                CornerRadius = 18,
                BackColor = "#112233",
                CandidateBackColor = "#33FFFFFF",
                HilitedCandidateBackColor = "#445566",
                HilitedLabelColor = "#ABCDEF",
                CommentTextColor = "#123456",
                HilitedCommentTextColor = "#234567",
                CandidateShadowColor = "#345678",
                HilitedCandidateShadowColor = "#456789",
                DisplayName = "深海主题"
            };

            var parsed = WeaselConfigReader.ParseGeneratedYaml(
                WeaselConfigWriter.BuildCustomYaml(original));

            Assert.IsNotNull(parsed);
            Assert.IsTrue(parsed!.Horizontal);
            Assert.AreEqual("Microsoft JhengHei", parsed.FontFace);
            Assert.AreEqual(18d, parsed.FontPoint);
            Assert.AreEqual(12, parsed.CandidateSpacing);
            Assert.AreEqual(18, parsed.CornerRadius);
            Assert.AreEqual("#FF112233", parsed.BackColor);
            Assert.AreEqual("#33FFFFFF", parsed.CandidateBackColor);
            Assert.AreEqual("#FF445566", parsed.HilitedCandidateBackColor);
            Assert.AreEqual("#FFABCDEF", parsed.HilitedLabelColor);
            Assert.AreEqual("#FF123456", parsed.CommentTextColor);
            Assert.AreEqual("#FF234567", parsed.HilitedCommentTextColor);
            Assert.AreEqual("#FF345678", parsed.CandidateShadowColor);
            Assert.AreEqual("#FF456789", parsed.HilitedCandidateShadowColor);
            Assert.AreEqual("深海主题", parsed.DisplayName);
        }

        [TestMethod]
        public void PresetsAreValidAndRoundTrip()
        {
            foreach (var preset in PresetThemes.All)
            {
                var errors = string.Join("\n", preset.Style.Validate());
                Assert.AreEqual(string.Empty, errors, preset.Id);
                Assert.AreEqual("#000000", preset.Style.TextColor, preset.Id);
                Assert.AreEqual("#000000", preset.Style.HilitedTextColor, preset.Id);
                Assert.AreEqual("#00000000", preset.Style.HilitedBackColor, preset.Id);
                Assert.AreEqual(
                    preset.Id == "ink" ? "#171717" : "#FFFFFF",
                    preset.Style.HilitedLabelColor,
                    preset.Id);
                var yaml = WeaselConfigWriter.BuildCustomYaml(preset.Style);
                var parsed = WeaselConfigReader.ParseGeneratedYaml(yaml);
                Assert.IsNotNull(parsed);
                Assert.AreEqual(preset.Style.DisplayName, parsed!.DisplayName);
            }
        }

        [TestMethod]
        public void HiddenCommentsUseTransparentWeaselColorsWithoutChangingSavedPalette()
        {
            var style = new CandidateStyle
            {
                ShowEnglishComments = false,
                CommentTextColor = "#123456",
                HilitedCommentTextColor = "#234567"
            };
            var yaml = WeaselConfigWriter.BuildCustomYaml(style);

            StringAssert.Contains(yaml, "comment_text_color: 0x00000000");
            StringAssert.Contains(yaml, "hilited_comment_text_color: 0x00000000");
            var parsed = WeaselConfigReader.ParseGeneratedYaml(yaml);
            Assert.IsNotNull(parsed);
            Assert.IsFalse(parsed!.ShowEnglishComments);
            Assert.AreEqual("#8064748B", parsed.CommentTextColor);
            Assert.AreEqual("#CCFFFFFF", parsed.HilitedCommentTextColor);
        }

        [TestMethod]
        public void SchemaBrandingAddsIconsAndPreservesExistingCustomizations()
        {
            var first = RimeSchemaBranding.Upsert("patch:\n  menu:\n    page_size: 9\n");

            StringAssert.Contains(first, "    page_size: 9");
            StringAssert.Contains(first, "    icon: \"mode-zh.ico\"");
            StringAssert.Contains(first, "ascii_icon: \"mode-en.ico\"");
            StringAssert.Contains(first, "full_icon: \"ten-years-tray.ico\"");
            StringAssert.Contains(first, "half_icon: \"ten-years-tray.ico\"");
            var second = RimeSchemaBranding.Upsert(first);
            Assert.AreEqual(first, second);
        }

        [TestMethod]
        public void SchemaBrandingReplacesLegacyUnmarkedSchemaWithoutDuplicatingIt()
        {
            const string legacy =
                "patch:\n" +
                "  schema:\n" +
                "    icon: \"old.ico\"\n" +
                "    ascii_icon: \"old.ico\"\n" +
                "  menu:\n" +
                "    page_size: 9\n";

            var updated = RimeSchemaBranding.Upsert(legacy);

            Assert.AreEqual(1, CountOccurrences(updated, "  schema:\n"));
            Assert.IsFalse(updated.Contains("old.ico", StringComparison.Ordinal));
            StringAssert.Contains(updated, "    icon: \"mode-zh.ico\"");
            StringAssert.Contains(updated, "ascii_icon: \"mode-en.ico\"");
            StringAssert.Contains(updated, "  menu:\n    page_size: 9");
            Assert.AreEqual(updated, RimeSchemaBranding.Upsert(updated));
        }

        [TestMethod]
        public void SchemaBrandingCollapsesDuplicateModeBridgeBlocks()
        {
            const string block =
                "  # decade-ime:mode-bridge:start\n" +
                "  engine/processors/@before 0: lua_processor@*decade_mode_bridge\n" +
                "  # decade-ime:mode-bridge:end\n";
            var duplicate = "patch:\n" + block + block + block;

            var updated = RimeSchemaBranding.UpsertModeBridge(duplicate);

            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:mode-bridge:start"));
            Assert.AreEqual(1, CountOccurrences(updated, "lua_processor@*decade_mode_bridge"));
            Assert.AreEqual(updated, RimeSchemaBranding.UpsertModeBridge(updated));
        }

        [TestMethod]
        public void SchemaBrandingRemovesOrphanedLegacyProcessorAndEndMarker()
        {
            const string orphan =
                "patch:\n" +
                "  engine/processors/@before 0: lua_processor@*decade_mode_bridge\n" +
                "  # decade-ime:mode-bridge:end\n";

            var updated = RimeSchemaBranding.UpsertModeBridge(orphan);

            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:mode-bridge:start"));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:mode-bridge:end"));
            Assert.AreEqual(1, CountOccurrences(updated, "lua_processor@*decade_mode_bridge"));
            Assert.AreEqual(updated, RimeSchemaBranding.UpsertModeBridge(updated));
        }

        [TestMethod]
        public void SchemaBrandingRemovesOrphanMarkersInMixedLineEndings()
        {
            const string mixed =
                "patch:\n" +
                "  menu/page_size: 8\r\n" +
                "  # decade-ime:mode-bridge:start\n" +
                "  engine/processors/@before 0: lua_processor@*decade_mode_bridge\n" +
                "  # decade-ime:mode-bridge:end\n" +
                "  engine/processors/@before 0: lua_processor@*decade_mode_bridge\n" +
                "  # decade-ime:mode-bridge:end\r\n";

            var updated = RimeSchemaBranding.UpsertModeBridge(mixed);

            Assert.IsFalse(updated.Contains('\r'));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:mode-bridge:start"));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:mode-bridge:end"));
            Assert.AreEqual(1, CountOccurrences(updated, "lua_processor@*decade_mode_bridge"));
            Assert.AreEqual(updated, RimeSchemaBranding.UpsertModeBridge(updated));
        }

        [TestMethod]
        public void LegacySchemeNameLoadsAsDecadeIme()
        {
            var yaml = WeaselConfigWriter.BuildCustomYaml(new CandidateStyle())
                .Replace("\"DecadeIme\"", "\"winime_next\"")
                .Replace("    DecadeIme:", "    winime_next:");

            var parsed = WeaselConfigReader.ParseGeneratedYaml(yaml);

            Assert.IsNotNull(parsed);
            Assert.AreEqual("DecadeIme", parsed!.ColorSchemeName);
        }

        [TestMethod]
        public void ApplyingPalettePreservesLayoutAndTypography()
        {
            var current = new CandidateStyle
            {
                FontFace = "Microsoft JhengHei",
                FontPoint = 20,
                CandidateCount = 9,
                CandidateSpacing = 18,
                CornerRadius = 24,
                MinWidth = 360,
                TextColor = "#000000",
                HilitedTextColor = "#000000",
                HilitedBackColor = "#00000000",
                BackColor = "#112233",
                BorderColor = "#445566"
            };
            var theme = PresetThemes.All[1];

            PresetThemes.ApplyPalette(current, theme);

            Assert.AreEqual(theme.Style.DisplayName, current.DisplayName);
            Assert.AreEqual(theme.Style.BackColor, current.BackColor);
            Assert.AreEqual(theme.Style.BorderColor, current.BorderColor);
            Assert.AreEqual(theme.Style.HilitedLabelColor, current.HilitedLabelColor);
            Assert.AreEqual("Microsoft JhengHei", current.FontFace);
            Assert.AreEqual(20d, current.FontPoint);
            Assert.AreEqual(9, current.CandidateCount);
            Assert.AreEqual(18, current.CandidateSpacing);
            Assert.AreEqual(24, current.CornerRadius);
            Assert.AreEqual(360, current.MinWidth);
            Assert.AreEqual("#000000", current.TextColor);
            Assert.AreEqual("#000000", current.HilitedTextColor);
            Assert.AreEqual("#00000000", current.HilitedBackColor);
            Assert.IsTrue(current.Horizontal);
        }

        private static int CountOccurrences(string text, string value)
        {
            var count = 0;
            var index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
