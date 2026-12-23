using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings;

namespace WinImeNext.Settings.Tests
{
    [TestClass]
    public sealed class MaintenanceCleanupTests
    {
        [TestMethod]
        public void ArchiveRootDetectionIgnoresDirectoryOnlyEntries()
        {
            var path = Path.Combine(
                Path.GetTempPath(), "decade-archive-" + Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
                {
                    archive.CreateEntry("rime-wubi-master/");
                    var entry = archive.CreateEntry("rime-wubi-master/wubi86.schema.yaml");
                    using var writer = new StreamWriter(entry.Open());
                    writer.Write("schema: {}");
                }
                using var reopened = ZipFile.OpenRead(path);
                Assert.AreEqual(
                    "rime-wubi-master",
                    MaintenanceService.FindSingleRootDirectory(reopened));
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [TestMethod]
        public void CleanupTargetsIncludeUserRimeAndCustomClipboardButNotArbitraryFiles()
        {
            var root = Path.Combine(
                Path.GetTempPath(), "decade-maintenance-" + Guid.NewGuid().ToString("N"));
            var rime = Path.Combine(root, "Rime");
            var settings = Path.Combine(root, "WinImeNext");
            var customClipboard = Path.Combine(root, "ClipboardExport");
            var unrelated = Path.Combine(root, "KeepMe.txt");
            try
            {
                Directory.CreateDirectory(Path.Combine(rime, "wubi86.userdb"));
                Directory.CreateDirectory(settings);
                Directory.CreateDirectory(customClipboard);
                File.WriteAllText(Path.Combine(rime, "wubi86.userdb", "0001.userdb"), "word");
                File.WriteAllText(Path.Combine(rime, "default.custom.yaml"), "patch: {}");
                File.WriteAllText(Path.Combine(customClipboard, "clipboard-memory.dat"), "clip");
                File.WriteAllText(Path.Combine(customClipboard, "Keep.txt"), "keep");
                File.WriteAllText(Path.Combine(settings, "clipboard-memory-location.dat"), customClipboard);
                File.WriteAllText(unrelated, "keep");

                var targets = MaintenanceService.CleanupTargets(rime, settings);

                CollectionAssert.Contains(
                    targets.ToList(), Path.Combine(rime, "wubi86.userdb", "0001.userdb"));
                CollectionAssert.Contains(
                    targets.ToList(), Path.Combine(rime, "default.custom.yaml"));
                CollectionAssert.Contains(
                    targets.ToList(), Path.Combine(customClipboard, "clipboard-memory.dat"));
                CollectionAssert.DoesNotContain(
                    targets.ToList(), Path.Combine(customClipboard, "Keep.txt"));
                CollectionAssert.DoesNotContain(targets.ToList(), unrelated);
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, true);
            }
        }
    }
}
