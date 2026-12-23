using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using System.Text;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Core.Tests
{
    [TestClass]
    public sealed class RimeSchemaPreferencesTests
    {
        private static readonly string[] AllSchemas =
            { "rime_ice", "wubi86", "double_pinyin_flypy" };
        private static readonly string[] TwoSchemas = { "rime_ice", "wubi86" };
        private static readonly string[] OneSchema = { "rime_ice" };
        private static readonly string[] InstalledSchemas =
        {
            "rime_ice", "wubi86", "wubi_pinyin", "wubi_trad",
            "double_pinyin", "double_pinyin_abc", "double_pinyin_mspy",
            "double_pinyin_sogou", "double_pinyin_flypy",
            "double_pinyin_ziguang", "double_pinyin_jiajia", "t9",
            "pinyin_simp"
        };
        private static readonly string[] UserSchemas = { "user_schema" };
        private static readonly string[] DisplayOrder =
            { "rime_ice", "wubi86", "double_pinyin" };
        private static readonly string[] DisplayExpected =
            { "rime_ice", "wubi86", "double_pinyin", "extra" };
        private static readonly string[] InstallOrder =
        {
            "double_pinyin_abc", "rime_ice", "wubi86", "wubi_pinyin"
        };
        private static readonly string[] InstallFiles =
        {
            "rime_ice", "wubi86", "wubi_pinyin", "double_pinyin_abc"
        };
        private string _root = null!;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "decade-schema-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [TestMethod]
        public void CatalogDiscoversBuiltInAndUserSchemas()
        {
            var shared = Path.Combine(_root, "shared");
            var user = Path.Combine(_root, "user");
            Directory.CreateDirectory(shared);
            Directory.CreateDirectory(user);
            File.WriteAllText(Path.Combine(shared, "luna_pinyin.schema.yaml"),
                "schema:\n  schema_id: luna_pinyin\n  name: 朙月拼音\n");
            File.WriteAllText(Path.Combine(user, "wubi86.schema.yaml"),
                "schema:\n  schema_id: wubi86\n  name: 五笔86\n");
            File.WriteAllText(Path.Combine(user, "double_pinyin_flypy.schema.yaml"),
                "schema:\n  schema_id: double_pinyin_flypy\n  name: 小鹤双拼\n");
            var schemas = RimeSchemaCatalog.Discover(user, new[] { shared });
            Assert.AreEqual(3, schemas.Count);
            Assert.AreEqual("双拼", schemas[0].Group);
            Assert.AreEqual("五笔", schemas[1].Group);
            Assert.AreEqual("小狼毫内置", schemas[2].Group);
            Assert.IsTrue(schemas[2].IsBuiltIn);
        }

        [TestMethod]
        public void SaveMovesSelectedFirstAndPreservesOtherPatch()
        {
            File.WriteAllText(Path.Combine(_root, "default.custom.yaml"),
                "patch:\n  menu/page_size: 8\n  schema_list:\n    - schema: rime_ice\n  custom_key: keep\n",
                new UTF8Encoding(false));
            var enabled = RimeSchemaPreferences.Save(_root, "wubi86", AllSchemas);
            Assert.AreEqual("wubi86", enabled[0]);
            Assert.IsTrue(enabled.Contains("rime_ice", StringComparer.Ordinal));
            var text = File.ReadAllText(Path.Combine(_root, "default.custom.yaml"));
            StringAssert.Contains(text, "menu/page_size: 8");
            StringAssert.Contains(text, "custom_key: keep");
            StringAssert.Contains(text, "switcher/fix_schema_list_order: true");
            Assert.AreEqual(1, text.Split("schema_list:", StringSplitOptions.None).Length - 1);
            Assert.AreEqual("wubi86", RimeSchemaPreferences.LoadSelected(
                _root, TwoSchemas.Select(id => new RimeSchemaDefinition { Id = id })));
        }

        [TestMethod]
        public void SaveRejectsUnknownSchema()
        {
            Assert.ThrowsException<System.InvalidOperationException>(() =>
                RimeSchemaPreferences.Save(_root, "missing", OneSchema));
        }

        [TestMethod]
        public void InstallListEnablesEveryDiscoveredWubiAndShuangpinSchema()
        {
            var discovered = InstalledSchemas.Select(id => new RimeSchemaDefinition
            {
                Id = id,
                Group = id.StartsWith("wubi", StringComparison.Ordinal) ? "五笔" :
                    id.StartsWith("double_pinyin", StringComparison.Ordinal) ? "双拼" :
                    id == "t9" ? "九宫格" : "拼音"
            }).ToList();
            var additional = RimeSchemaPreferences.FindAdditionalSchemas(discovered);
            CollectionAssert.Contains(additional.ToList(), "wubi_pinyin");
            CollectionAssert.Contains(additional.ToList(), "double_pinyin_abc");
            Assert.AreEqual(10, additional.Count);

            var enabled = RimeSchemaPreferences.BuildInstallList(
                "wubi86", UserSchemas, InstalledSchemas, additional);
            Assert.AreEqual("wubi86", enabled[0]);
            Assert.IsFalse(enabled.Contains("user_schema"));
            foreach (var id in additional)
                CollectionAssert.Contains(enabled.ToList(), id);
        }

        [TestMethod]
        public void PreferredOrderPutsRimeIceFirstAndWubi86Second()
        {
            var ordered = RimeSchemaPreferences.PreferredOrder(InstalledSchemas);
            Assert.AreEqual("rime_ice", ordered[0]);
            Assert.AreEqual("wubi86", ordered[1]);
            Assert.AreEqual("wubi_pinyin", ordered[2]);
            Assert.AreEqual("wubi_trad", ordered[3]);
            Assert.IsTrue(ordered.ToList().IndexOf("double_pinyin") >
                          ordered.ToList().IndexOf("wubi_trad"));
        }

        [TestMethod]
        public void DisplayOrderUsesDeployedSchemaListBeforeUnlistedSchemas()
        {
            var discovered = new[]
            {
                new RimeSchemaDefinition { Id = "rime_ice", Name = "雾凇拼音", Group = "拼音" },
                new RimeSchemaDefinition { Id = "wubi86", Name = "五笔86", Group = "五笔" },
                new RimeSchemaDefinition { Id = "double_pinyin", Name = "自然码双拼", Group = "双拼" },
                new RimeSchemaDefinition { Id = "extra", Name = "额外方案", Group = "拼音" }
            };
            var ordered = RimeSchemaPreferences.OrderForDisplay(
                discovered, DisplayOrder);
            CollectionAssert.AreEqual(
                DisplayExpected,
                ordered.Select(schema => schema.Id).ToArray());
        }

        [TestMethod]
        public void InstallListDefaultsToRimeIceFirstAndWubi86Second()
        {
            var enabled = RimeSchemaPreferences.BuildInstallList(
                "rime_ice", null, InstalledSchemas, RimeSchemaPreferences.PreferredOrder(InstalledSchemas));
            Assert.AreEqual("rime_ice", enabled[0]);
            Assert.AreEqual("wubi86", enabled[1]);
            Assert.AreEqual("wubi_pinyin", enabled[2]);
            Assert.AreEqual("wubi_trad", enabled[3]);
        }

        [TestMethod]
        public void SaveKeepsSelectedFirstThenStableWubiOrder()
        {
            foreach (var id in InstalledSchemas)
                File.WriteAllText(Path.Combine(_root, id + ".schema.yaml"), "schema: {}");
            var enabled = RimeSchemaPreferences.Save(_root, "rime_ice", InstalledSchemas);
            Assert.AreEqual("rime_ice", enabled[0]);
            Assert.AreEqual("wubi86", enabled[1]);
            Assert.AreEqual("wubi_pinyin", enabled[2]);
            Assert.AreEqual("wubi_trad", enabled[3]);
        }

        [TestMethod]
        public void SaveInstallListKeepsSelectedFirstAndAllDiscoveredSchemes()
        {
            foreach (var id in InstallFiles)
                File.WriteAllText(Path.Combine(_root, id + ".schema.yaml"), "schema: {}");
            var enabled = RimeSchemaPreferences.SaveInstallList(
                _root,
                "double_pinyin_abc",
                InstallOrder);
            Assert.AreEqual("double_pinyin_abc", enabled[0]);
            CollectionAssert.Contains(enabled.ToList(), "wubi86");
            CollectionAssert.Contains(enabled.ToList(), "wubi_pinyin");
            Assert.AreEqual(1, RimeSchemaPreferences.ReadEnabled(
                File.ReadAllText(RimeSchemaPreferences.DefaultCustomPath(_root))).Count(
                id => id == "double_pinyin_abc"));
        }
    }
}
