using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Tests
{
    [TestClass]
    public sealed class PreviewProjectionTests
    {
        private static readonly IReadOnlyList<string> Words =
            new[] { "你好", "拟定", "内容", "逆光", "年度" };
        private static readonly IReadOnlyList<string> Comments =
            new[] { "hello", "draft", "content" };

        [TestMethod]
        public void PreviewSeparatesHighlightedLabelAndCandidateColors()
        {
            var style = new CandidateStyle
            {
                CandidateCount = 3,
                LabelColor = "#111111",
                HilitedLabelColor = "#ABCDEF",
                CandidateTextColor = "#222222",
                HilitedCandidateTextColor = "#FEDCBA",
                HilitedCandidateBackColor = "#123456",
                CommentTextColor = "#336699",
                HilitedCommentTextColor = "#FFCC00"
            };

            var items = MainWindow.BuildPreviewItems(
                style, Words, name => new FontFamily(name), Comments);

            Assert.AreEqual(3, items.Count);
            Assert.AreEqual("#FFABCDEF", items[0].LabelForeground.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual("#FFFEDCBA", items[0].Foreground.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual("#FF123456", items[0].Background.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual("hello", items[0].Comment);
            Assert.AreEqual("#FFFFCC00", items[0].CommentForeground.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual("#FF111111", items[1].LabelForeground.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual("#FF222222", items[1].Foreground.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual("#00FFFFFF", items[1].Background.ToString(CultureInfo.InvariantCulture));
            Assert.AreEqual("draft", items[1].Comment);
            Assert.AreEqual("#FF336699", items[1].CommentForeground.ToString(CultureInfo.InvariantCulture));
        }

        [TestMethod]
        public void PreviewShowsCandidateShadowsOnlyWhenRadiusIsEnabled()
        {
            var style = new CandidateStyle
            {
                CandidateCount = 2,
                ShadowRadius = 4,
                CandidateShadowColor = "#112233",
                HilitedCandidateShadowColor = "#445566"
            };

            var items = MainWindow.BuildPreviewItems(style, Words, name => new FontFamily(name));

            Assert.IsNotNull(items[0].Effect);
            Assert.IsNotNull(items[1].Effect);
            Assert.AreEqual(Color.FromRgb(0x44, 0x55, 0x66), items[0].Effect!.Color);
            Assert.AreEqual(Color.FromRgb(0x11, 0x22, 0x33), items[1].Effect!.Color);
            style.ShadowRadius = 0;
            items = MainWindow.BuildPreviewItems(style, Words, name => new FontFamily(name));
            Assert.IsNull(items[0].Effect);
            Assert.IsNull(items[1].Effect);
        }

        [TestMethod]
        public void ChoosingVisibleShadowColorEnablesZeroShadowRadius()
        {
            Assert.IsTrue(MainWindow.ShouldEnableShadowRadius("#000000", 0));
            Assert.IsTrue(MainWindow.ShouldEnableShadowRadius("#80000000", 0));
            Assert.IsFalse(MainWindow.ShouldEnableShadowRadius("#00000000", 0));
            Assert.IsFalse(MainWindow.ShouldEnableShadowRadius("#000000", 4));
            Assert.IsFalse(MainWindow.ShouldEnableShadowRadius("not-a-color", 0));
        }

        [TestMethod]
        public void PreviewCandidatesStayOnOneLine()
        {
            var template = MainWindow.BuildCandidatePanel();

            Assert.IsNotNull(template.VisualTree);
            Assert.AreEqual(typeof(StackPanel), template.VisualTree.Type);
            Assert.AreEqual(Orientation.Horizontal, MainWindow.PreviewCandidateOrientation);
        }

        [TestMethod]
        public void PreviewConvertsPointSizesToWpfDips()
        {
            var style = new CandidateStyle
            {
                FontPoint = 18,
                LabelFontPoint = 12,
                CandidateCount = 2
            };

            var items = MainWindow.BuildPreviewItems(style, Words, name => new FontFamily(name));

            Assert.AreEqual(24d, items[0].FontSize, 0.001d);
            Assert.AreEqual(16d, items[0].LabelFontSize, 0.001d);
        }

        [TestMethod]
        public void PreviewUsesWeaselNormalizedCandidateAndHighlightSpacing()
        {
            var style = new CandidateStyle
            {
                CandidateCount = 3,
                CandidateSpacing = 5,
                HilitePadding = 4,
                HiliteSpacing = 2
            };

            var items = MainWindow.BuildPreviewItems(style, Words, name => new FontFamily(name));

            Assert.AreEqual(0d, items[0].Margin.Right, 0.001d);
            Assert.AreEqual(0d, items[1].Margin.Right, 0.001d);
            Assert.AreEqual(0d, items[2].Margin.Right, 0.001d);
            Assert.AreEqual(4d, items[0].Padding.Left, 0.001d);
            Assert.AreEqual(4d, items[0].Padding.Right, 0.001d);
            Assert.AreEqual(4d, items[0].LabelMargin.Right, 0.001d);
        }

        [TestMethod]
        public void PreviewRetainsVisibleGapWhenCandidateSpacingExceedsPadding()
        {
            var style = new CandidateStyle
            {
                CandidateCount = 3,
                CandidateSpacing = 16,
                HilitePadding = 4
            };

            var items = MainWindow.BuildPreviewItems(style, Words, name => new FontFamily(name));

            Assert.AreEqual(8d, items[0].Margin.Right, 0.001d);
            Assert.AreEqual(8d, items[1].Margin.Right, 0.001d);
            Assert.AreEqual(0d, items[2].Margin.Right, 0.001d);
        }

        [TestMethod]
        public void PreviewScalingResizesTypographyAndGeometryTogether()
        {
            var style = new CandidateStyle
            {
                CandidateCount = 2,
                FontPoint = 18,
                LabelFontPoint = 12,
                CommentFontPoint = 16,
                HilitePadding = 4,
                CornerRadius = 10
            };

            var items = MainWindow.BuildPreviewItems(
                style,
                Words,
                name => new FontFamily(name),
                Comments,
                scale: 0.5);

            Assert.AreEqual(12d, items[0].FontSize, 0.001d);
            Assert.AreEqual(8d, items[0].LabelFontSize, 0.001d);
            Assert.AreEqual(10.6667d, items[0].CommentFontSize, 0.001d);
            Assert.AreEqual(2d, items[0].Padding.Left, 0.001d);
            Assert.AreEqual(5d, items[0].CornerRadius.TopLeft, 0.001d);
        }
    }
}
