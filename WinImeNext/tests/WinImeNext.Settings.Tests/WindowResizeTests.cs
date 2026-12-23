using System.Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings;

namespace WinImeNext.Settings.Tests
{
    [TestClass]
    public sealed class WindowResizeTests
    {
        private const double Width = 1180;
        private const double Height = 780;

        [DataTestMethod]
        [DataRow(2d, 300d, 10)]
        [DataRow(1178d, 300d, 11)]
        [DataRow(500d, 2d, 12)]
        [DataRow(500d, 778d, 15)]
        [DataRow(2d, 2d, 13)]
        [DataRow(1178d, 2d, 14)]
        [DataRow(2d, 778d, 16)]
        [DataRow(1178d, 778d, 17)]
        public void WindowEdgesExposeNativeResizeDirections(
            double x,
            double y,
            int expected)
        {
            var hit = MainWindow.GetResizeHitTest(
                WindowState.Normal,
                Width,
                Height,
                new Point(x, y));

            Assert.AreEqual(new System.IntPtr(expected), hit);
        }

        [DataTestMethod]
        [DataRow(300d, 300d)]
        [DataRow(20d, 20d)]
        [DataRow(1160d, 760d)]
        public void WindowInteriorKeepsNormalHitTesting(double x, double y)
        {
            var hit = MainWindow.GetResizeHitTest(
                WindowState.Normal,
                Width,
                Height,
                new Point(x, y));

            Assert.AreEqual(System.IntPtr.Zero, hit);
        }

        [TestMethod]
        public void MaximizedWindowDoesNotExposeResizeFrame()
        {
            var hit = MainWindow.GetResizeHitTest(
                WindowState.Maximized,
                Width,
                Height,
                new Point(2, 2));

            Assert.AreEqual(System.IntPtr.Zero, hit);
        }
    }
}
