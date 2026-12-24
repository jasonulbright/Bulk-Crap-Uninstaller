using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ApplicationUninstallerEntryTests
    {
        [TestMethod]
        [DataRow("Tweak-TestEntry", true)]
        [DataRow("tweak-TestEntry", true)]
        [DataRow("Steam App 42", false)]
        [DataRow(null, false)]
        public void IsScriptTweak_MatchesCurrentTweakIdFormat(string ratingId, bool expected)
        {
            var entry = new ApplicationUninstallerEntry
            {
                RatingId = ratingId
            };

            Assert.AreEqual(expected, entry.IsScriptTweak);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public void IsStillPresent_EntryWithoutRegistryKey_IsPresent(string registryPath)
        {
            // Steam, Store, Scoop, Chocolatey and portable entries have no registry key and must keep protecting their folders
            var entry = new ApplicationUninstallerEntry { RegistryPath = registryPath, InstallLocation = @"D:\Games\Example" };

            Assert.IsTrue(entry.IsStillPresent());
            Assert.IsFalse(entry.RegKeyStillExists());
        }

        [TestMethod]
        public void IsStillPresent_EntryWhoseRegistryKeyIsGone_IsNotPresent()
        {
            var entry = new ApplicationUninstallerEntry
            {
                RegistryPath = @"HKEY_CURRENT_USER\Software\BcuTestsMissing-" + System.Guid.NewGuid().ToString("N")
            };

            Assert.IsFalse(entry.IsStillPresent());
        }

        [TestMethod]
        public void GetEntriesThatProtectFolders_DropsOnlyRegistrylessEntriesThatAreRemovedNow()
        {
            var removedNow = new ApplicationUninstallerEntry { DisplayName = "Steam game removed now" };
            var otherStore = new ApplicationUninstallerEntry { DisplayName = "Installed Store app" };
            var goneRegistered = new ApplicationUninstallerEntry
            {
                DisplayName = "Registered, key gone",
                RegistryPath = @"HKEY_CURRENT_USER\Software\BcuTestsMissing-" + System.Guid.NewGuid().ToString("N")
            };

            var result = BulkCrapUninstaller.Functions.AppUninstaller.GetEntriesThatProtectFolders(
                [removedNow, otherStore, goneRegistered], [removedNow]);

            CollectionAssert.AreEqual(new[] { otherStore }, result);
        }

        [TestMethod]
        public void IsStillPresent_EntryWithExistingRegistryKey_IsPresent()
        {
            var entry = new ApplicationUninstallerEntry { RegistryPath = @"HKEY_CURRENT_USER\Software\Microsoft" };

            Assert.IsTrue(entry.IsStillPresent());
        }
    }
}
