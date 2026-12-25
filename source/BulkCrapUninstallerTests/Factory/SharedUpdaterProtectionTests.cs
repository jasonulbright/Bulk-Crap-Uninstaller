using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.Factory
{
    /// <summary>
    ///     The updater that several products of one vendor share is in "Program Files (x86)\Vendor\Update" and has
    ///     no uninstall key. Its folder entry must be protected while a product of the vendor is registered.
    ///     Everything is in a temporary folder that stands in for the program files directories.
    /// </summary>
    [TestClass]
    public class SharedUpdaterProtectionTests
    {
        private string _tempDir, _pf, _pf86;

        [TestInitialize]
        public void CreateTempDir()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "brave", Guid.NewGuid().ToString("N"));
            _pf = Path.Combine(_tempDir, "Program Files");
            _pf86 = Path.Combine(_tempDir, "Program Files (x86)");
            Directory.CreateDirectory(_pf);
            Directory.CreateDirectory(_pf86);
        }

        [TestCleanup]
        public void DeleteTempDir()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        private string[] Roots => new[] { _pf86, _pf };

        private static ApplicationUninstallerEntry Folder(string location) => new()
        {
            DisplayName = Path.GetFileName(location), InstallLocation = location, IsOrphaned = true,
            UninstallerKind = UninstallerType.SimpleDelete
        };

        private static ApplicationUninstallerEntry Registered(string installLocation, string uninstaller = null) => new()
        {
            DisplayName = "Contoso", IsRegistered = true, InstallLocation = installLocation,
            UninstallString = uninstaller == null ? null : "\"" + uninstaller + "\" --uninstall"
        };

        /// <summary>True when the folder entry is protected in a scan result that also holds the other entries.</summary>
        private bool IsProtected(ApplicationUninstallerEntry folder, params ApplicationUninstallerEntry[] others)
        {
            SharedUpdaterProtection.MarkProtectedEntries(others.Append(folder), Roots);
            return folder.IsProtected;
        }

        [TestMethod]
        public void UpdaterFolder_ProductOfTheVendorIsRegisteredInTheOtherProgramFiles_IsProtected()
        {
            var updater = Path.Combine(_pf86, "ContosoSoft", "Update");
            var product = Registered(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser", "Application"));

            Assert.IsTrue(IsProtected(Folder(updater), product));
            Assert.IsFalse(product.IsProtected);
        }

        [TestMethod]
        public void UpdaterFolder_OnlyTheUninstallerOfTheProductIsKnown_IsProtected()
        {
            var updater = Path.Combine(_pf86, "ContosoSoft", "Update");
            var uninstaller = Path.Combine(_pf, "ContosoSoft", "Contoso-Browser", "Application", "1.2.3", "Installer", "setup.exe");

            Assert.IsTrue(IsProtected(Folder(updater), Registered(null, uninstaller)));
        }

        [TestMethod]
        [DataRow("Update")]
        [DataRow("update")]
        [DataRow("Updater")]
        [DataRow("ContosoSoftUpdate")]
        [DataRow("ContosoSoftUpdater")]
        public void UpdaterFolderNames_AreProtected(string name)
        {
            var product = Registered(Path.Combine(_pf, "contososoft", "Contoso-Browser"));

            Assert.IsTrue(IsProtected(Folder(Path.Combine(_pf86, "ContosoSoft", name)), product));
        }

        [TestMethod]
        public void UpdaterFolder_TrailingSeparatorAndQuotes_IsProtected()
        {
            var updater = "\"" + Path.Combine(_pf86, "ContosoSoft", "Update") + "\\\"";
            var product = Registered(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser") + "\\");

            Assert.IsTrue(IsProtected(Folder(updater), product));
        }

        [TestMethod]
        public void UpdaterFolder_NoProductOfTheVendorIsRegistered_IsNotProtected()
        {
            var updater = Path.Combine(_pf86, "ContosoSoft", "Update");

            Assert.IsFalse(IsProtected(Folder(updater), Registered(Path.Combine(_pf, "Fabrikam", "Viewer"))));
            Assert.IsFalse(IsProtected(Folder(updater)));
        }

        [TestMethod]
        public void UpdaterFolder_ProductOfTheVendorIsOnlyAFolderWithoutUninstallKey_IsNotProtected()
        {
            var updater = Path.Combine(_pf86, "ContosoSoft", "Update");
            var product = Folder(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser"));

            Assert.IsFalse(IsProtected(Folder(updater), product));
            Assert.IsFalse(product.IsProtected);
        }

        [TestMethod]
        public void UpdaterFolder_OnlyRegisteredEntryIsInTheUpdaterFolderItself_IsNotProtected()
        {
            var updater = Path.Combine(_pf86, "ContosoSoft", "Update");

            Assert.IsFalse(IsProtected(Folder(updater), Registered(Path.Combine(updater, "1.3.0"))));
        }

        [TestMethod]
        public void UpdaterFolder_VendorNameOnlyStartsTheSame_IsNotProtected()
        {
            var updater = Path.Combine(_pf86, "ContosoSoft", "Update");

            Assert.IsFalse(IsProtected(Folder(updater), Registered(Path.Combine(_pf, "ContosoSoftware", "Editor"))));
        }

        [TestMethod]
        public void OtherFoldersOfTheVendor_AreNotProtected()
        {
            var product = Registered(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser"));
            var folders = new[]
            {
                // An application of the vendor that has no uninstall key
                Path.Combine(_pf, "ContosoSoft", "Contoso Editor"),
                // A product whose name only ends like an updater
                Path.Combine(_pf, "ContosoSoft", "Driver Updater"),
                // Below a product folder, not below the vendor folder
                Path.Combine(_pf, "ContosoSoft", "Contoso Editor", "Update"),
                // An application named Update directly in the program files directory
                Path.Combine(_pf, "Update"),
                // Outside the program files directories
                Path.Combine(_tempDir, "Portable", "ContosoSoft", "Update")
            }.Select(Folder).ToList();

            SharedUpdaterProtection.MarkProtectedEntries(folders.Append(product), Roots);

            Assert.IsFalse(folders.Any(x => x.IsProtected), string.Join("; ", folders.Where(x => x.IsProtected).Select(x => x.InstallLocation)));
            Assert.IsFalse(product.IsProtected);
        }

        [TestMethod]
        public void RegisteredEntryInTheUpdaterFolder_IsNotChanged()
        {
            var registeredUpdater = Registered(Path.Combine(_pf86, "ContosoSoft", "Update"));
            var product = Registered(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser"));

            Assert.IsFalse(IsProtected(registeredUpdater, product));
        }

        [TestMethod]
        public void NoEntryIsRemovedAndProtectionIsNeverCleared()
        {
            var protectedBefore = Folder(Path.Combine(_pf, "Fabrikam", "Viewer"));
            protectedBefore.IsProtected = true;
            var entries = new List<ApplicationUninstallerEntry>
            {
                protectedBefore,
                Folder(Path.Combine(_pf86, "ContosoSoft", "Update")),
                Registered(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser"))
            };

            SharedUpdaterProtection.MarkProtectedEntries(entries, Roots);

            Assert.HasCount(3, entries);
            CollectionAssert.AreEqual(new[] { true, true, false }, entries.Select(x => x.IsProtected).ToArray());
        }

        [TestMethod]
        public void MalformedLocations_DoNotThrowAndAreNotProtected()
        {
            var entries = new[]
            {
                null, Folder(null), Folder(string.Empty), Folder("  "), Folder("Update"), Folder(_pf86), Folder(_pf86 + @"\"),
                Registered(null), Registered("\"\""), Registered(_pf)
            };

            SharedUpdaterProtection.MarkProtectedEntries(entries, new[] { null, string.Empty, _pf, _pf86 });

            Assert.IsFalse(entries.Any(x => x != null && x.IsProtected));
        }

        [TestMethod]
        public void ScannedVendorFolder_UpdaterFoundByTheFolderScan_IsProtectedOnlyWhileTheProductIsRegistered()
        {
            var updater = Path.Combine(_pf86, "ContosoSoft", "Update");
            Directory.CreateDirectory(updater);
            File.WriteAllBytes(Path.Combine(updater, "ContosoUpdate.exe"), [0x4D, 0x5A]);

            ApplicationUninstallerEntry Scan()
            {
                var found = DirectoryFactory.TryCreateFromDirectory(new DirectoryInfo(Path.Combine(_pf86, "ContosoSoft")),
                    new List<string>()).ToList();
                Assert.HasCount(1, found);
                Assert.IsTrue(PathTools.PathsEqual(updater, found[0].InstallLocation));
                return found[0];
            }

            Assert.IsFalse(IsProtected(Scan()));
            Assert.IsTrue(IsProtected(Scan(), Registered(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser", "Application"))));
        }

        [TestMethod]
        public void ProtectedUpdaterFolder_IsNotATargetOfTheConsoleUninstall()
        {
            var updater = Folder(Path.Combine(_pf86, "ContosoSoft", "Update"));
            updater.IsValid = true;
            Assert.IsTrue(IsProtected(updater, Registered(Path.Combine(_pf, "ContosoSoft", "Contoso-Browser"))));

            var target = BCU_console.UninstallTargets.Create(new[] { updater }, false, true).Single();

            Assert.AreEqual(UninstallTools.Uninstaller.UninstallStatus.Protected, target.CurrentStatus);
            Assert.AreEqual(UninstallTools.Uninstaller.UninstallStatus.Waiting,
                BCU_console.UninstallTargets.InitialStatus(updater, true, false));
        }
    }
}
