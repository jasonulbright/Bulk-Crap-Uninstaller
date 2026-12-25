using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.Factory
{
    [TestClass]
    public class FactoryCacheFileTests
    {
        private string _tempDir;
        private string _cacheFile;

        [TestInitialize]
        public void CreateTempDir()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "repro", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            _cacheFile = Path.Combine(_tempDir, "cache.xml");
        }

        [TestCleanup]
        public void DeleteTempDir()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        private static ApplicationUninstallerEntry MakeEntry(string keyName, string quietUninstallString)
        {
            return new ApplicationUninstallerEntry
            {
                RegistryKeyName = keyName,
                RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + keyName,
                DisplayName = keyName,
                UninstallString = @"C:\Program Files\" + keyName + @"\uninstall.exe",
                QuietUninstallString = quietUninstallString
            };
        }

        [TestMethod]
        public void SaveAndRead_ValueWithControlCharacter_KeepsEveryEntry()
        {
            // A registry value can hold a character that XML text can not hold
            var broken = MakeEntry("ContosoBroken", "\"C:\\Program Files\\ContosoBroken\\uninstall.exe\" /S\u0001");
            var normal = MakeEntry("ContosoNormal", "\"C:\\Program Files\\ContosoNormal\\uninstall.exe\" /S");
            var cache = new ApplicationUninstallerFactoryCache(_cacheFile);
            cache.TryCacheItem(broken);
            cache.TryCacheItem(normal);

            cache.Save();

            var loaded = new ApplicationUninstallerFactoryCache(_cacheFile);
            loaded.Read();
            Assert.IsTrue(File.Exists(_cacheFile), "The cache file was deleted because it could not be read.");
            Assert.AreEqual(broken.QuietUninstallString, loaded.TryGetCachedItem(broken)?.QuietUninstallString);
            Assert.AreEqual(normal.QuietUninstallString, loaded.TryGetCachedItem(normal)?.QuietUninstallString);
        }

        [TestMethod]
        public void Save_ReplacesTheOldFileAndLeavesNoTemporaryFile()
        {
            File.WriteAllText(_cacheFile, "old content");
            var entry = MakeEntry("ContosoNormal", "\"C:\\Program Files\\ContosoNormal\\uninstall.exe\" /S");
            var cache = new ApplicationUninstallerFactoryCache(_cacheFile);
            cache.TryCacheItem(entry);

            cache.Save();

            Assert.HasCount(1, Directory.GetFiles(_tempDir));
            var loaded = new ApplicationUninstallerFactoryCache(_cacheFile);
            loaded.Read();
            Assert.AreEqual(entry.QuietUninstallString, loaded.TryGetCachedItem(entry)?.QuietUninstallString);
        }
    }
}
