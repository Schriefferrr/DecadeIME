using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Core.Tests
{
    [TestClass]
    public sealed class RimeModeBridgeTests
    {
        [TestMethod]
        public void SchemaCustomizationPrependsPassiveProcessorAndKeepsExistingLists()
        {
            const string existing =
                "patch:\n" +
                "  engine:\n" +
                "    processors:\n" +
                "      - ascii_composer\n";

            var updated = RimeSchemaBranding.UpsertModeBridge(existing);

            StringAssert.Contains(
                updated,
                "  engine/processors/@before 0: lua_processor@*decade_mode_bridge");
            StringAssert.Contains(
                updated,
                "  engine/processors/@before 1: lua_processor@*decade_en_commit");
            StringAssert.Contains(updated, "      - ascii_composer");
            Assert.AreEqual(updated, RimeSchemaBranding.UpsertModeBridge(updated));
        }

        [TestMethod]
        public void EnglishCommitProcessorRunsBeforeAsciiComposerWithoutChangingMode()
        {
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "require('decade_en_gloss_data')");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "representation ~= env.commit_shortcut");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "context:has_menu()");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "get_selected_candidate()");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "env.engine:commit_text(gloss)");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "context:clear()");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "return 1");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "return 2");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "env.swallow_control");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "representation:match('^Control_[LR]$')");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "representation:match('^Control%+Control_[LR]$')");
            StringAssert.Contains(RimeEnglishGloss.CommitScript, "representation:match('^Control%+')");
            StringAssert.Contains(RimeEnglishGloss.Script, "ShadowCandidate(cand, cand.type, cand.text, gloss)");
            Assert.IsFalse(RimeEnglishGloss.Script.Contains(
                "genuine.comment =", StringComparison.Ordinal));
            Assert.IsFalse(RimeEnglishGloss.CommitScript.Contains("set_option", StringComparison.Ordinal));

            var order = RimeSchemaBranding.UpsertModeBridge(
                "patch:\n  engine/processors:\n    - ascii_composer\n");
            var commitAt = order.IndexOf(
                "lua_processor@*decade_en_commit", StringComparison.Ordinal);
            var composerAt = order.IndexOf("ascii_composer", StringComparison.Ordinal);
            Assert.IsTrue(commitAt >= 0);
            Assert.IsTrue(composerAt >= 0);
            Assert.IsTrue(commitAt < composerAt);
        }

        [TestMethod]
        public void LuaBridgeNeverConsumesAKeyAndSubscribesToModeOption()
        {
            StringAssert.Contains(RimeModeBridge.Script, "option_update_notifier");
            StringAssert.Contains(RimeModeBridge.Script, "ascii_mode");
            StringAssert.Contains(RimeModeBridge.Script, "function M.func(key, env)");
            StringAssert.Contains(RimeModeBridge.Script, "return 2");
            StringAssert.Contains(RimeModeBridge.Script, "decade-ime-mode-state.txt");
            StringAssert.Contains(RimeModeBridge.Script, "env.last_mode");
            StringAssert.Contains(RimeModeBridge.Script, "if mode == env.last_mode then return end");
            Assert.IsFalse(
                RimeModeBridge.Script.Contains(
                    "publish(env.engine.context)",
                    StringComparison.Ordinal),
                "Processor initialization must not publish a mode change.");
            Assert.AreEqual(RimeModeBridge.Script, RimeModeBridge.Upsert(null));
            Assert.AreEqual(
                RimeModeBridge.Script,
                RimeModeBridge.Upsert(RimeModeBridge.Script.Replace("\n", "\r\n")));
        }

        [TestMethod]
        public void CanonicalLuaAssetMatchesEmbeddedBridge()
        {
            var assetPath = Path.Combine(AppContext.BaseDirectory, RimeModeBridge.ScriptFileName);
            var asset = File.ReadAllText(assetPath, Encoding.UTF8)
                .Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd('\n');
            var embedded = RimeModeBridge.Script
                .Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd('\n');

            Assert.AreEqual(embedded, asset);
        }

        [TestMethod]
        public void PhraseTranslatorContainsExactPinyinConversationalFixes()
        {
            StringAssert.Contains(RimeEnglishGloss.PhraseScript, "cand.quality = 100");
            StringAssert.Contains(RimeEnglishGloss.PhraseDictionary, "wohenlei\t我很累");
            StringAssert.Contains(RimeEnglishGloss.PhraseDictionary, "nihaoma\t你好吗");
            StringAssert.Contains(RimeEnglishGloss.PhraseDictionary, "xishoujianzainali\t洗手间在哪里");
            StringAssert.Contains(RimeEnglishGloss.PhraseDictionary, "buhaoyisi\t不好意思");
            StringAssert.Contains(RimeEnglishGloss.PhraseDictionary, "shangmian\t上面");
            StringAssert.Contains(RimeEnglishGloss.PhraseDictionary, "xingbuxing\t行不行");
        }

        [TestMethod]
        public void CommonWordGlossesAreConciseAndAvoidEncyclopediaDescriptions()
        {
            var dictionary = RimeEnglishGloss.Dictionary
                .Replace("\r\n", "\n")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('\t', 2))
                .Where(parts => parts.Length == 2)
                .ToDictionary(parts => parts[0], parts => parts[1], StringComparer.Ordinal);

            Assert.AreEqual("speed", dictionary["速度"]);
            Assert.AreEqual("era", dictionary["时代"]);
            Assert.AreEqual("casual", dictionary["随便"]);
            Assert.AreEqual("casual", dictionary["随意"]);
            Assert.AreEqual("method", dictionary["手段"]);
            Assert.AreEqual("depth", dictionary["深度"]);
            Assert.IsFalse(dictionary["时代"].Contains("magazine", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(dictionary.Values.Any(value =>
                value.Length > 24 || value.Contains(',') || value.Contains(';')));
        }

        [TestMethod]
        public void LuaBridgeUsesEscapedWindowsPathSeparator()
        {
            StringAssert.Contains(
                RimeModeBridge.Script,
                "api:get_user_data_dir() .. '\\\\decade-ime-mode-state.txt'");
            Assert.IsFalse(RimeModeBridge.Script.Contains(
                "api:get_user_data_dir() .. '\\decade-ime-mode-state.txt'",
                StringComparison.Ordinal));
        }

        [TestMethod]
        public void ModeStateReadsModeAndRejectsStaleOrIncompleteWrites()
        {
            var directory = Path.Combine(Path.GetTempPath(), "DecadeIME-tests-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            try
            {
                var path = Path.Combine(directory, DecadeModeState.FileName);
                File.WriteAllText(path, "english\n1700000000\n0.5\n", new UTF8Encoding(false));

                var state = DecadeModeState.Read(path);

                Assert.IsNotNull(state);
                Assert.AreEqual(InputMode.English, state!.Value.Mode);
                Assert.AreEqual("英文", DecadeModeState.DisplayText(state.Value.Mode));
                Assert.IsNull(DecadeModeState.Read(path, 1700000000));
                File.WriteAllText(path, "english\n1700000001\n", new UTF8Encoding(false));
                Assert.IsNull(DecadeModeState.Read(path));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
