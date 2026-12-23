using System.Windows.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings;

namespace WinImeNext.Settings.Tests
{
    [TestClass]
    public sealed class ShortcutCaptureTests
    {
        [TestMethod]
        public void CapturesModifiersAndCanonicalRimeKeyNames()
        {
            Assert.IsTrue(ShortcutCapture.TryCapture(
                Key.Return, ModifierKeys.Control | ModifierKeys.Alt, out var enter));
            Assert.AreEqual("Control+Alt+Return", enter);

            Assert.IsTrue(ShortcutCapture.TryCapture(
                Key.OemPeriod, ModifierKeys.Control, out var period));
            Assert.AreEqual("Control+period", period);

            Assert.IsTrue(ShortcutCapture.TryCapture(
                Key.D2, ModifierKeys.Control | ModifierKeys.Shift, out var at));
            Assert.AreEqual("Control+Shift+at", at);

            Assert.IsTrue(ShortcutCapture.TryCapture(
                Key.NumPad5, ModifierKeys.Control | ModifierKeys.Alt, out var numpad));
            Assert.AreEqual("Control+Alt+KP_5", numpad);
        }

        [TestMethod]
        public void RejectsPlainAndModifierOnlyKeys()
        {
            Assert.IsFalse(ShortcutCapture.TryCapture(Key.A, ModifierKeys.None, out _));
            Assert.IsFalse(ShortcutCapture.TryCapture(Key.LeftCtrl, ModifierKeys.Control, out _));
            Assert.IsFalse(ShortcutCapture.TryCapture(
                Key.A, ModifierKeys.Control | ModifierKeys.Windows, out _));
        }

        [TestMethod]
        public void NormalizesLegacyTruncatedReturnBinding()
        {
            Assert.AreEqual("Control+Up", ShortcutCapture.Normalize("Control+Alt+Retur"));
            Assert.AreEqual("Alt+space", ShortcutCapture.Normalize("Alt+space"));
        }
    }
}
