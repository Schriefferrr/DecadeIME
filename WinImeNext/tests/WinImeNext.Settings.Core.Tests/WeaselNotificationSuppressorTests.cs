using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Core.Tests
{
    [TestClass]
    public sealed class WeaselNotificationSuppressorTests
    {
        [DataTestMethod]
        [DataRow("小狼毫算法服务")]
        [DataRow(" 小狼毫算法服務 ")]
        [DataRow("Weasel algorithm service")]
        public void RecognizesWeaselServiceDisplayNames(string displayName)
        {
            Assert.IsTrue(WeaselNotificationSuppressor.IsWeaselServiceName(displayName));
        }

        [DataTestMethod]
        [DataRow("")]
        [DataRow("小狼毫")]
        [DataRow("Windows Input")]
        [DataRow("Weasel")]
        public void DoesNotSuppressUnrelatedNotifications(string displayName)
        {
            Assert.IsFalse(WeaselNotificationSuppressor.IsWeaselServiceName(displayName));
        }
    }
}
