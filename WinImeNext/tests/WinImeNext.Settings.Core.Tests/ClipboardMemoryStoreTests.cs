using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Core.Tests
{
    [TestClass]
    public sealed class ClipboardMemoryStoreTests
    {
        private string _directory = string.Empty;
        private ClipboardMemoryStore _store = null!;

        [TestInitialize]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "WinImeNext-Settings-Core-Tests",
                Guid.NewGuid().ToString("N"));
            _store = new ClipboardMemoryStore(_directory, Path.Combine(_directory, "settings"));
        }

        [TestCleanup]
        public void CleanUp()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }

        [TestMethod]
        public void CapturePersistsNewestEntryFirst()
        {
            Assert.IsTrue(_store.Capture("first"));
            Assert.IsTrue(_store.Capture("second"));

            var entries = _store.Load();

            Assert.AreEqual(2, entries.Count);
            Assert.AreEqual("second", entries[0].Text);
            Assert.AreEqual("first", entries[1].Text);
            Assert.IsTrue(File.Exists(_store.MemoryPath));
        }

        [TestMethod]
        public void CaptureIgnoresWhitespaceAndConsecutiveDuplicate()
        {
            Assert.IsFalse(_store.Capture(null));
            Assert.IsFalse(_store.Capture("   "));
            Assert.IsTrue(_store.Capture("  copied text  "));
            Assert.IsFalse(_store.Capture("copied text"));

            Assert.AreEqual(1, _store.Load().Count);
            Assert.AreEqual("copied text", _store.Load()[0].Text);
        }

        [TestMethod]
        public void CaptureDoesNotLimitEntryCount()
        {
            for (var index = 0; index < 105; index++)
                Assert.IsTrue(_store.Capture($"entry-{index}"));

            var entries = _store.Load();

            Assert.AreEqual(105, entries.Count);
            Assert.AreEqual("entry-104", entries[0].Text);
            Assert.AreEqual("entry-0", entries[104].Text);
        }

        [TestMethod]
        public void CaptureDoesNotTruncateLongText()
        {
            var text = new string('x', 4500);

            Assert.IsTrue(_store.Capture(text));

            var saved = _store.Load().Single().Text;
            Assert.AreEqual(4500, saved.Length);
        }

        [TestMethod]
        public void ManualEntriesCanBeAddedEditedAndRemoved()
        {
            var entry = _store.Add("manual");

            Assert.AreEqual("manual", _store.Load().Single().Text);
            Assert.IsTrue(_store.Update(entry.Id, "edited"));
            Assert.AreEqual("edited", _store.Load().Single().Text);
            Assert.IsTrue(_store.Remove(entry.Id));
            Assert.AreEqual(0, _store.Load().Count);
        }

        [TestMethod]
        public void StorageDirectoryCanBeChangedWithoutLosingEntries()
        {
            _store.Capture("keep me");
            var newDirectory = Path.Combine(_directory, "custom");

            _store.SetStorageDirectory(newDirectory);

            Assert.AreEqual(Path.Combine(newDirectory, "clipboard-memory.dat"), _store.MemoryPath);
            Assert.AreEqual("keep me", _store.Load().Single().Text);
        }

        [TestMethod]
        public void ExportTextIncludesTimestampsAndContent()
        {
            var entry = _store.Add("line one\nline two");
            _store.TogglePinned(entry.Id);

            var text = ClipboardMemoryStore.ExportText(_store.Load());

            StringAssert.Contains(text, "[1] ");
            StringAssert.Contains(text, "[置顶]");
            StringAssert.Contains(text, "line one");
            StringAssert.Contains(text, "line two");
        }

        [TestMethod]
        public void ClearRemovesPersistedMemory()
        {
            _store.Capture("remember me");
            Assert.IsTrue(File.Exists(_store.MemoryPath));

            _store.Clear();

            Assert.IsFalse(File.Exists(_store.MemoryPath));
            Assert.AreEqual(0, _store.Load().Count);
        }

        [TestMethod]
        public void LoadReadsLegacyThreeColumnEntries()
        {
            Directory.CreateDirectory(_directory);
            var capturedAt = new DateTimeOffset(2026, 12, 20, 8, 30, 0, TimeSpan.FromHours(8));
            var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes("旧版内容"));
            File.WriteAllText(
                _store.MemoryPath,
                $"{capturedAt:O}\tlegacy-id\t{encoded}",
                new UTF8Encoding(false));

            var entry = _store.Load().Single();

            Assert.AreEqual("legacy-id", entry.Id);
            Assert.AreEqual("旧版内容", entry.Text);
            Assert.AreEqual(capturedAt, entry.CapturedAt);
            Assert.IsFalse(entry.IsPinned);
        }

        [TestMethod]
        public void PinnedEntriesRemainFirstAndCanBeUnpinned()
        {
            _store.Capture("older");
            _store.Capture("newer");
            var older = _store.Load().Single(entry => entry.Text == "older");

            Assert.IsTrue(_store.TogglePinned(older.Id));
            var pinned = _store.Query(null, 0, 10);
            Assert.AreEqual("older", pinned.Entries[0].Text);
            Assert.IsTrue(pinned.Entries[0].IsPinned);
            Assert.AreEqual("newer", pinned.Entries[1].Text);

            Assert.IsTrue(_store.TogglePinned(older.Id));
            var unpinned = _store.Query(null, 0, 10);
            Assert.AreEqual("newer", unpinned.Entries[0].Text);
            Assert.IsFalse(unpinned.Entries[1].IsPinned);
        }

        [TestMethod]
        public void QueryFiltersAllTermsWithoutChangingStoredOrder()
        {
            _store.Capture("Alpha beta");
            _store.Capture("alpha only");
            _store.Capture("Beta only");

            var page = _store.Query("ALPHA  BET", 0, 10);

            Assert.AreEqual(1, page.TotalCount);
            Assert.AreEqual(3, page.OverallCount);
            Assert.AreEqual("Alpha beta", page.Entries.Single().Text);
            Assert.AreEqual("Beta only", _store.Load()[0].Text);
        }

        [TestMethod]
        public void QueryPaginatesAndClampsOutOfRangePage()
        {
            for (var index = 0; index < 7; index++)
                _store.Capture($"entry-{index}");

            var first = _store.Query(null, 0, 3);
            var last = _store.Query(null, 99, 3);

            Assert.AreEqual(7, first.TotalCount);
            Assert.AreEqual(3, first.PageCount);
            Assert.AreEqual(3, first.Entries.Count);
            Assert.AreEqual("entry-6", first.Entries[0].Text);
            Assert.AreEqual(2, last.PageIndex);
            Assert.AreEqual("entry-0", last.Entries.Single().Text);
        }
    }
}
