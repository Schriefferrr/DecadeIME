using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Core.Tests
{
    [TestClass]
    public sealed class WeaselLocatorTests
    {
        private string _directory = string.Empty;

        [TestInitialize]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(),
                "WinImeNext-WeaselLocator-Tests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TestCleanup]
        public void CleanUp()
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }

        [TestMethod]
        public void FindsDeployerInVersionedDirectory()
        {
            var root = Path.Combine(_directory, "Rime");
            var install = Path.Combine(root, "weasel-0.18.0");
            Directory.CreateDirectory(install);
            var deployer = Path.Combine(install, "WeaselDeployer.exe");
            File.WriteAllText(deployer, string.Empty);

            var found = WeaselLocator.FindDeployer(new[] { root }, _ => null);

            Assert.AreEqual(deployer, found);
        }

        [TestMethod]
        public void PrefersRegistryInstallDirectoryOverCandidateRoot()
        {
            var candidateRoot = Path.Combine(_directory, "candidate");
            var candidateInstall = Path.Combine(candidateRoot, "weasel-0.17.0");
            Directory.CreateDirectory(candidateInstall);
            File.WriteAllText(Path.Combine(candidateInstall, "WeaselDeployer.exe"), string.Empty);

            var registryRoot = Path.Combine(_directory, "registered");
            Directory.CreateDirectory(registryRoot);
            var registeredDeployer = Path.Combine(registryRoot, "WeaselDeployer.exe");
            File.WriteAllText(registeredDeployer, string.Empty);

            var found = WeaselLocator.FindDeployer(
                new[] { candidateRoot },
                root => root == candidateRoot ? registryRoot : root);

            Assert.AreEqual(registeredDeployer, found);
        }

        [TestMethod]
        public void ReturnsNullWhenNoInstallationExists()
        {
            var found = WeaselLocator.FindDeployer(
                new[] { Path.Combine(_directory, "missing") },
                _ => null);

            Assert.IsNull(found);
        }

        [TestMethod]
        public void FindsLatestInstallRootFromVersionedDirectory()
        {
            var root = Path.Combine(_directory, "Rime");
            var older = Path.Combine(root, "weasel-0.17.4");
            var newer = Path.Combine(root, "weasel-0.18.0");
            Directory.CreateDirectory(older);
            Directory.CreateDirectory(newer);
            File.WriteAllText(Path.Combine(older, "WeaselDeployer.exe"), string.Empty);
            File.WriteAllText(Path.Combine(newer, "WeaselDeployer.exe"), string.Empty);

            var found = WeaselLocator.FindLatestInstallRoot(new[] { root }, _ => null);

            Assert.AreEqual(Path.GetFullPath(newer), found);
        }
    }
}
