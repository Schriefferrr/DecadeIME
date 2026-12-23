using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings;

namespace WinImeNext.Settings.Tests
{
    [TestClass]
    public sealed class PreviewVisibilityTests
    {
        [DataTestMethod]
        [DataRow("外观")]
        [DataRow("候选布局")]
        public void AppearanceAndLayoutPagesShowPreview(string title)
        {
            Assert.IsTrue(MainWindow.PageShowsPreview(title));
        }

        [DataTestMethod]
        [DataRow("快捷键")]
        [DataRow("剪切板")]
        [DataRow("输入方案")]
        [DataRow("")]
        public void OtherPagesHidePreview(string title)
        {
            Assert.IsFalse(MainWindow.PageShowsPreview(title));
        }
    }
}
