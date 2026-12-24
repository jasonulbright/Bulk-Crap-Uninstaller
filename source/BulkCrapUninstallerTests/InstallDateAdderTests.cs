using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory.InfoAdders;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class InstallDateAdderTests
    {
        private string _root;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "factories", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [TestMethod]
        public void AddMissingInformation_DoesNotUseCreationTimeOfBundledHelper()
        {
            var helperDir = Path.Combine(_root, "bcu");
            var gameDir = Path.Combine(_root, "steamapps", "common", "Game");
            Directory.CreateDirectory(helperDir);
            Directory.CreateDirectory(gameDir);
            var helper = Path.Combine(helperDir, "SteamHelper.exe");
            File.WriteAllText(helper, "x");
            var gameCreated = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Local);
            Directory.SetCreationTime(gameDir, gameCreated);

            var entry = new ApplicationUninstallerEntry
            {
                InstallLocation = gameDir,
                UninstallString = "\"" + helper + "\" uninstall 12345"
            };

            InstallDateAdder.AddMissingInformation(entry, helperDir);

            Assert.AreEqual(gameCreated, entry.InstallDate);
        }

        [TestMethod]
        public void AddMissingInformation_KeepsUsingCreationTimeOfRegularUninstaller()
        {
            var appDir = Path.Combine(_root, "app");
            Directory.CreateDirectory(appDir);
            var uninstaller = Path.Combine(appDir, "unins000.exe");
            File.WriteAllText(uninstaller, "x");
            var created = new DateTime(2019, 5, 6, 7, 8, 9, DateTimeKind.Local);
            File.SetCreationTime(uninstaller, created);

            var entry = new ApplicationUninstallerEntry
            {
                InstallLocation = appDir,
                UninstallString = "\"" + uninstaller + "\" /S"
            };

            InstallDateAdder.AddMissingInformation(entry, Path.Combine(_root, "bcu"));

            Assert.AreEqual(created, entry.InstallDate);
        }
    }
}
