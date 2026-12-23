using System;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Core.Tests
{
    [TestClass]
    public sealed class RimePreferencesTests
    {
        private readonly string _root =
            Path.Combine(Path.GetTempPath(), "DecadeIME-tests-" + Guid.NewGuid());

        [TestMethod]
        public void UpsertWritesFixedShortcutGroupsAndIsIdempotent()
        {
            const string existing =
                "# keep this comment\n" +
                "patch:\n" +
                "  menu/page_size: 5\n" +
                "  switcher/hotkeys:\n" +
                "    - F4\n";
            var style = new CandidateStyle
            {
                CandidateCount = 8,
                ControlSpaceModeSwitch = true,
                ShiftModeSwitch = false,
                ControlModeSwitch = true,
                ShiftSpaceFullShape = true,
                ControlPeriodAsciiPunctuation = true,
                CommaPeriodKeyPaging = true,
                MinusEqualKeyPaging = false,
                BracketKeyPaging = true,
                EnglishCommitShortcut = "Alt+Return"
            };

            var first = RimePreferences.Upsert(existing, style);
            var second = RimePreferences.Upsert(first, style);

            Assert.AreEqual(first, second);
            StringAssert.Contains(first, "# keep this comment");
            StringAssert.Contains(first, "    - F4");
            StringAssert.Contains(first, "  menu/page_size: 8");
            StringAssert.Contains(first, "ascii_composer/switch_key/Control_L: unset_ascii_mode");
            StringAssert.Contains(first, "ascii_composer/switch_key/Control_R: unset_ascii_mode");
            StringAssert.Contains(first, "ascii_composer/switch_key/Shift_L: noop");
            StringAssert.Contains(first, "accept: Shift+space, toggle: full_shape");
            StringAssert.Contains(first, "accept: Control+period, toggle: ascii_punct");
            StringAssert.Contains(first, "accept: comma, send: Page_Up");
            StringAssert.Contains(first, "accept: Up, send: Page_Up");
            StringAssert.Contains(first, "key_binder/import_preset: null");
            StringAssert.Contains(first, "accept: bracketleft, send: Page_Up");
            StringAssert.Contains(first, "key_binder/select_first_character: null");
            StringAssert.Contains(first, "engine/translators/@after last: lua_translator@*decade_en_phrases");
            Assert.IsFalse(first.Contains("pin_cand_filter/+:", StringComparison.Ordinal));
            StringAssert.Contains(first, "selector/bindings/Control+Left: previous_candidate");
            StringAssert.Contains(first, "selector/bindings/Control+Right: next_candidate");
            StringAssert.Contains(first, "editor/bindings/Control+Up: commit_comment");
            StringAssert.Contains(first, "decade_en_gloss/commit_shortcut: \"Control+Up\"");
            StringAssert.Contains(first, "decade_ime/control_mode_switch: false");
            Assert.IsFalse(first.Contains("accept: Control+space, toggle: ascii_mode", StringComparison.Ordinal));
            Assert.IsFalse(first.Contains("editor/bindings/Alt+Return", StringComparison.Ordinal));
            Assert.IsFalse(first.Contains("accept: Alt+Left", StringComparison.Ordinal));
            Assert.IsFalse(first.Contains("accept: Alt+Right", StringComparison.Ordinal));
            Assert.IsFalse(first.Contains("accept: Control+Left", StringComparison.Ordinal));
            Assert.IsFalse(first.Contains("accept: Control+Right", StringComparison.Ordinal));
            Assert.IsFalse(first.Contains("accept: minus", StringComparison.Ordinal));
            Assert.IsFalse(first.Contains("key_binder/bindings/+:", StringComparison.Ordinal));
            StringAssert.Contains(first, "  menu/page_size: 5");
            Assert.AreEqual(1, CountOccurrences(first, "# decade-ime:preferences:start"));
        }

        [TestMethod]
        public void EmptyPagingSelectionReplacesImportedListWithEmptyList()
        {
            const string existing =
                "patch:\n" +
                "  key_binder/bindings/+:\n" +
                "    - { when: always, accept: F4, toggle: traditionalization }\n" +
                "  menu/page_size: 7\n";
            var style = new CandidateStyle
            {
                CandidateCount = 6,
                ControlSpaceModeSwitch = false,
                ShiftModeSwitch = false,
                ControlModeSwitch = false,
                ShiftSpaceFullShape = false,
                ControlPeriodAsciiPunctuation = false
            };

            var updated = RimePreferences.Upsert(existing, style);

            Assert.IsFalse(updated.Contains("accept: F4", StringComparison.Ordinal));
            StringAssert.Contains(updated, "  menu/page_size: 6");
            StringAssert.Contains(updated, "  key_binder/bindings:");
            StringAssert.Contains(updated, "accept: Up, send: Page_Up");
            StringAssert.Contains(updated, "accept: Tab, send: Shift+Right");
            StringAssert.Contains(updated, "accept: KP_Enter, send: Return");
            Assert.IsFalse(updated.Contains("accept: minus, send: Page_Up", StringComparison.Ordinal));
            Assert.IsFalse(updated.Contains("accept: comma, send: Page_Up", StringComparison.Ordinal));
            Assert.IsFalse(updated.Contains("accept: bracketleft, send: Page_Up", StringComparison.Ordinal));
        }

        [TestMethod]
        public void ApplyToReadsEveryShortcutChoice()
        {
            var style = new CandidateStyle
            {
                CandidateCount = 9,
                ControlSpaceModeSwitch = false,
                ShiftModeSwitch = true,
                ControlModeSwitch = false,
                ShiftSpaceFullShape = true,
                ControlPeriodAsciiPunctuation = false,
                CommaPeriodKeyPaging = false,
                MinusEqualKeyPaging = true,
                BracketKeyPaging = true
            };
            var yaml = RimePreferences.Upsert(null, style);
            var parsed = new CandidateStyle();

            RimePreferences.ApplyTo(yaml, parsed);

            Assert.AreEqual(9, parsed.CandidateCount);
            Assert.IsFalse(parsed.ControlSpaceModeSwitch);
            Assert.IsTrue(parsed.ShiftModeSwitch);
            Assert.IsFalse(parsed.ControlModeSwitch);
            Assert.IsTrue(parsed.ShiftSpaceFullShape);
            Assert.IsFalse(parsed.ControlPeriodAsciiPunctuation);
            Assert.IsFalse(parsed.CommaPeriodKeyPaging);
            Assert.IsTrue(parsed.MinusEqualKeyPaging);
            Assert.IsTrue(parsed.BracketKeyPaging);
            Assert.AreEqual("Control+Up", parsed.EnglishCommitShortcut);
        }

        [TestMethod]
        public void ApplyToKeepsScreenshotDefaultsForLegacyPreferences()
        {
            const string legacy =
                "patch:\n" +
                "  # decade-ime:preferences:start\n" +
                "  menu/page_size: 6\n" +
                "  key_binder/bindings/+:\n" +
                "    - { when: has_menu, accept: Up, send: Page_Up }\n" +
                "    - { when: has_menu, accept: comma, send: Page_Up }\n" +
                "    - { when: has_menu, accept: period, send: Page_Down }\n" +
                "  editor/bindings/Control+Alt+Return: commit_comment\n" +
                "  # decade-ime:preferences:end\n";
            var parsed = new CandidateStyle
            {
                ControlSpaceModeSwitch = false,
                ControlModeSwitch = true,
                ShiftSpaceFullShape = false,
                ControlPeriodAsciiPunctuation = true
            };

            RimePreferences.ApplyTo(legacy, parsed);

            Assert.IsFalse(parsed.ControlSpaceModeSwitch);
            Assert.IsFalse(parsed.ShiftModeSwitch);
            Assert.IsFalse(parsed.ControlModeSwitch);
            Assert.IsFalse(parsed.ShiftSpaceFullShape);
            Assert.IsTrue(parsed.ControlPeriodAsciiPunctuation);
            Assert.IsTrue(parsed.CommaPeriodKeyPaging);
            Assert.IsFalse(parsed.MinusEqualKeyPaging);
            Assert.IsFalse(parsed.BracketKeyPaging);
        }

        [TestMethod]
        public void FixedEnglishShortcutOverridesLegacyValuesAndRejectsInvalidValues()
        {
            var style = new CandidateStyle { EnglishCommitShortcut = "Alt+Return" };
            var yaml = RimePreferences.Upsert(null, style);
            var parsed = new CandidateStyle { EnglishCommitShortcut = "Control+Alt+Return" };

            RimePreferences.ApplyTo(yaml, parsed);

            Assert.AreEqual("Control+Up", parsed.EnglishCommitShortcut);
            StringAssert.Contains(yaml, "editor/bindings/Control+Up: commit_comment");
            Assert.IsFalse(yaml.Contains("Control+space", StringComparison.Ordinal));
            Assert.IsFalse(yaml.Contains("Alt+Return", StringComparison.Ordinal));
            Assert.IsTrue(CandidateStyle.IsValidShortcut("Control+Alt+space"));
            Assert.IsTrue(CandidateStyle.IsValidShortcut("Control+Alt+Return"));
            Assert.IsTrue(CandidateStyle.IsValidShortcut("Control+Shift+period"));
            Assert.IsTrue(CandidateStyle.IsValidShortcut("Alt+F4"));
            Assert.IsFalse(CandidateStyle.IsValidShortcut("Return"));
            Assert.IsFalse(CandidateStyle.IsValidShortcut("Control"));
            Assert.IsFalse(CandidateStyle.IsValidShortcut("Control+notakey"));
            Assert.IsFalse(CandidateStyle.IsValidShortcut("Control+Control+Return"));
            Assert.IsFalse(CandidateStyle.IsValidShortcut("Control+Return: bad"));
        }

        [TestMethod]
        public void UpsertMigratesOldControlSpaceCommitBindingToControlUp()
        {
            const string legacy =
                "patch:\n" +
                "  # decade-ime:preferences:start\n" +
                "  editor/bindings/Control+space: commit_comment\n" +
                "  decade_en_gloss/commit_shortcut: \"Control+space\"\n" +
                "  # decade-ime:preferences:end\n";
            var style = new CandidateStyle();

            var updated = RimePreferences.Upsert(legacy, style);

            StringAssert.Contains(updated, "editor/bindings/Control+Up: commit_comment");
            StringAssert.Contains(updated, "decade_en_gloss/commit_shortcut: \"Control+Up\"");
            Assert.IsFalse(updated.Contains("Control+space", StringComparison.Ordinal));
        }

        [TestMethod]
        public void CtrlBasedEnglishShortcutSuppressesControlModeSwitch()
        {
            var style = new CandidateStyle
            {
                ControlModeSwitch = true,
                EnglishCommitShortcut = "Control+Up"
            };

            var yaml = RimePreferences.Upsert(null, style);

            StringAssert.Contains(yaml, "ascii_composer/switch_key/Control_L: unset_ascii_mode");
            StringAssert.Contains(yaml, "ascii_composer/switch_key/Control_R: unset_ascii_mode");
            StringAssert.Contains(yaml, "decade_ime/control_mode_switch: false");
            var parsed = new CandidateStyle { ControlModeSwitch = false };
            RimePreferences.ApplyTo(yaml, parsed);
            Assert.IsFalse(parsed.ControlModeSwitch);
        }

        [TestMethod]
        public void StoreRoundTripsWeaselAndRimePreferences()
        {
            var directory = Path.Combine(Path.GetTempPath(), "DecadeIME-tests-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(
                    Path.Combine(directory, "rime_ice.custom.yaml"),
                    "patch:\n  switcher/hotkeys:\n    - F4\n",
                    new UTF8Encoding(false));
                var store = new WeaselConfigStore(directory);
                var original = new CandidateStyle
                {
                    CandidateCount = 8,
                    ControlSpaceModeSwitch = true,
                    ControlModeSwitch = true,
                    ShiftSpaceFullShape = false,
                    ControlPeriodAsciiPunctuation = false,
                    CommaPeriodKeyPaging = true,
                    MinusEqualKeyPaging = true,
                    BracketKeyPaging = false,
                    TextColor = "#112233",
                    HilitedTextColor = "#445566",
                    HilitedBackColor = "#00000000"
                };

                store.Save(original);
                var loaded = store.Load();

                Assert.IsNotNull(loaded);
                Assert.AreEqual(8, loaded!.CandidateCount);
                Assert.IsFalse(loaded.ControlSpaceModeSwitch);
                Assert.IsFalse(loaded.ControlModeSwitch);
                Assert.IsFalse(loaded.ShiftModeSwitch);
                Assert.IsFalse(loaded.ShiftSpaceFullShape);
                Assert.IsFalse(loaded.ControlPeriodAsciiPunctuation);
                Assert.IsTrue(loaded.CommaPeriodKeyPaging);
                Assert.IsTrue(loaded.MinusEqualKeyPaging);
                Assert.IsFalse(loaded.BracketKeyPaging);
                Assert.AreEqual("DecadeIme", loaded.ColorSchemeName);
                Assert.AreEqual("#FF112233", loaded.TextColor);
                Assert.AreEqual("#FF445566", loaded.HilitedTextColor);
                var weasel = File.ReadAllText(store.CustomPath);
                StringAssert.Contains(weasel, "display_tray_icon: false");
                Assert.IsFalse(weasel.Contains("menu/page_size", StringComparison.Ordinal));
                var rime = File.ReadAllText(store.SchemaCustomPath);
                StringAssert.Contains(rime, "menu/page_size: 8");
                StringAssert.Contains(rime, "accept: minus, send: Page_Up");
                StringAssert.Contains(rime, "    - F4");
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void SaveUpdatesEveryEnabledSchemaNotOnlyRimeIce()
        {
            var rime = Path.Combine(_root, "Rime");
            Directory.CreateDirectory(rime);
            try
            {
                File.WriteAllText(
                    Path.Combine(rime, "default.custom.yaml"),
                    "patch:\n  schema_list:\n" +
                    "    - schema: wubi86\n" +
                    "    - schema: double_pinyin_flypy\n" +
                    "    - schema: rime_ice\n",
                    new UTF8Encoding(false));
            foreach (var id in new[] { "wubi86", "double_pinyin_flypy" })
                    File.WriteAllText(
                        Path.Combine(rime, id + ".schema.yaml"),
                        "schema:\n  schema_id: " + id + "\n",
                        new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(rime, "rime_ice.schema.yaml"),
                "schema:\n  schema_id: rime_ice\n",
                new UTF8Encoding(false));
                var store = new WeaselConfigStore(rime);
                store.Save(new CandidateStyle { CandidateCount = 7 });
                foreach (var id in new[] { "wubi86", "double_pinyin_flypy", "rime_ice" })
                {
                    var yaml = File.ReadAllText(Path.Combine(rime, id + ".custom.yaml"));
                    StringAssert.Contains(yaml, "menu/page_size: 7");
                    StringAssert.Contains(yaml, "Control+Up: commit_comment");
                }
            }
            finally
            {
                if (Directory.Exists(_root))
                    Directory.Delete(_root, true);
            }
        }

        [TestMethod]
        public void UpsertRepairsOrphanedModeBridgeWhilePreservingPreferences()
        {
            const string damaged =
                "patch:\n" +
                "  # decade-ime:mode-bridge:start\n" +
                "  engine/processors/@before 0: lua_processor@*decade_mode_bridge\n" +
                "  # decade-ime:mode-bridge:end\n" +
                "  engine/processors/@before 0: lua_processor@*decade_mode_bridge\n" +
                "  # decade-ime:mode-bridge:end\r\n";
            var style = new CandidateStyle { CandidateCount = 8 };

            var updated = RimePreferences.Upsert(damaged, style);

            Assert.AreEqual(1, CountOccurrences(updated, "lua_processor@*decade_mode_bridge"));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:mode-bridge:start"));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:mode-bridge:end"));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:preferences:start"));
            StringAssert.Contains(updated, "  menu/page_size: 8");
        }

        [TestMethod]
        public void UpsertRemovesOrphanedPreferenceTailSoOldPageSizeCannotWin()
        {
            const string damaged =
                "patch:\n" +
                "  # decade-ime:preferences:start\n" +
                "  menu/page_size: 5\n" +
                "  # decade-ime:preferences:end\n" +
                "  engine/translators/@after last: lua_translator@*decade_en_phrases\n" +
                "  menu/page_size: 8\n" +
                "  engine/filters/@after last: lua_filter@*decade_en_gloss\n" +
                "  # decade-ime:preferences:end\n";
            var updated = RimePreferences.Upsert(damaged, new CandidateStyle { CandidateCount = 5 });

            Assert.AreEqual(1, CountOccurrences(updated, "menu/page_size:"));
            StringAssert.Contains(updated, "  menu/page_size: 5");
            Assert.IsFalse(updated.Contains("menu/page_size: 8", StringComparison.Ordinal));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:preferences:start"));
            Assert.AreEqual(1, CountOccurrences(updated, "# decade-ime:preferences:end"));
            var second = RimePreferences.Upsert(updated, new CandidateStyle { CandidateCount = 5 });
            Assert.AreEqual(1, CountOccurrences(second, "menu/page_size:"));
            StringAssert.Contains(second, "  menu/page_size: 5");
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
