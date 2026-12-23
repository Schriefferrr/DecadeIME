using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings;

namespace WinImeNext.Settings.Tests
{
    [TestClass]
    public sealed class FontCatalogTests
    {
        private static readonly string[] ExpectedFonts =
        {
            "Microsoft YaHei",
            "Noto Sans SC",
            "Noto Serif SC",
            "KaiTi",
            "FangSong",
            "SimSun",
            "DengXian",
            "Ma Shan Zheng",
            "ZCOOL KuaiLe",
            "ZCOOL XiaoWei"
        };

        [TestMethod]
        public void CatalogShowsOnlyTheFirstTenCuratedFonts()
        {
            var names = FontCatalog.All.Select(item => item.FamilyName).ToArray();

            Assert.AreEqual(FontCatalog.VisibleEntryLimit, names.Length);
            CollectionAssert.AreEqual(ExpectedFonts, names);
        }

        [TestMethod]
        public void SavedFontOutsideTheShortListIsStillResolvable()
        {
            var entry = FontCatalog.Ensure("Long Cang");

            Assert.AreEqual("Long Cang", entry.FamilyName);
            Assert.IsFalse(FontCatalog.All.Contains(entry));
        }
    }
}
