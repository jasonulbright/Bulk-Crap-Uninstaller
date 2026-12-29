using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     A name that only shares letters with the name of an installed application is not a leftover of that
    ///     application, and does not keep a leftover of another one. The name of an installed application, a word
    ///     boundary of it, or a generic word after it still does. The entries are built in code.
    /// </summary>
    [TestClass]
    public class ConsoleNameProtectionTests
    {
        private static ApplicationUninstallerEntry Installed(string name, string publisher = null) => new()
        {
            DisplayName = name,
            Publisher = publisher
        };

        private static string Owner(string name, params ApplicationUninstallerEntry[] installed) =>
            new InstalledIndex(installed).FindOwner(name)?.DisplayName;

        // The names of the lab run: leftovers of one program and the installed program that the old rule tied to them
        [TestMethod]
        [DataRow("GitHubDesktop", "Git")]
        [DataRow("GitHub Desktop", "Git")]
        [DataRow("Notepad++", "Windows Notepad")]
        [DataRow("ShortCuts", "Easy Access Keyboard Shortcuts")]
        [DataRow("download", "Showing Downloads under This PC")]
        public void ALongerOrSharedName_IsNotTheInstalledApplication(string name, string installed)
        {
            Assert.IsFalse(InstalledGuard.NameLooksLike(name, installed), name + " / " + installed);
            Assert.IsNull(Owner(name, Installed(installed)), name + " / " + installed);
        }

        [TestMethod]
        [DataRow("Git", "Git")]
        [DataRow("git", "Git")]
        [DataRow("Git 2", "Git")]
        [DataRow("GitData", "Git")]
        [DataRow("Git Data", "Git")]
        [DataRow("Notepad++", "Notepad++")]
        [DataRow("Notepad", "Notepad++ (64-bit x64)")]
        [DataRow("Windows Notepad", "Windows Notepad")]
        [DataRow("Shortcuts", "Shortcuts Manager")]
        [DataRow("Downloads", "Downloads Helper Pro")]
        [DataRow("SpectraPDF", "Spectra PDF")]
        [DataRow("DBeaverData", "DBeaver 26.3.1")]
        [DataRow("com.spectrapdf.app", "Spectra PDF")]
        [DataRow("SpectraPDF.ExplorerCommands_x", "Spectra PDF")]
        public void TheNameOfTheInstalledApplication_IsStillItsName(string name, string installed)
        {
            Assert.AreEqual(installed, Owner(name, Installed(installed)), name);
        }

        [TestMethod]
        public void ThePublisherOfAnotherInstalledApplication_DoesNotProtectTheKeyOfARemovedProduct()
        {
            var thunderbird = new[] { Installed("Mozilla Thunderbird", "Mozilla") };

            // "Mozilla" is the vendor key of every product of the publisher. "Firefox" is not Thunderbird.
            Assert.IsFalse(InstalledGuard.IsVendorOrProductKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Mozilla\Firefox", thunderbird, out _,
                new ApplicationUninstallerEntry { DisplayName = "Mozilla Firefox (x64 en-US)", Publisher = "Mozilla" }));
            Assert.IsFalse(InstalledGuard.IsVendorOrProductKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node\Mozilla\Firefox\62.0", thunderbird, out _,
                new ApplicationUninstallerEntry { DisplayName = "Mozilla Firefox (x64 en-US)", Publisher = "Mozilla" }));
        }

        [TestMethod]
        public void TheVendorKeyItself_AndTheKeyOfTheInstalledProduct_StayProtected()
        {
            var thunderbird = new[] { Installed("Mozilla Thunderbird", "Mozilla") };
            var removed = new ApplicationUninstallerEntry { DisplayName = "Mozilla Firefox (x64 en-US)", Publisher = "Mozilla" };

            Assert.IsTrue(InstalledGuard.IsVendorOrProductKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Mozilla", thunderbird, out var owner, removed));
            Assert.AreEqual("Mozilla Thunderbird", owner);
            Assert.IsTrue(InstalledGuard.IsVendorOrProductKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Mozilla\Thunderbird", thunderbird, out _, removed));
            Assert.IsTrue(InstalledGuard.IsVendorOrProductKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Mozilla\Mozilla Thunderbird\102.0", thunderbird, out _, removed));
        }

        [TestMethod]
        public void AKeyWithoutAKnownRemovedProduct_KeepsTheProtectionOfThePublisher()
        {
            var acme = new[] { Installed("Acme Widget", "Acme") };

            // Nothing says that "Legacy" is a product of another application, so the publisher keeps it
            Assert.IsTrue(InstalledGuard.IsVendorOrProductKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Acme\Legacy", acme, out _));
            Assert.IsTrue(InstalledGuard.IsVendorOrProductKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Acme\Legacy", acme, out _,
                new ApplicationUninstallerEntry { DisplayName = "Gadget", Publisher = "Other" }));
        }

        [TestMethod]
        public void TheFoldersAboveTheInstallFolder_NameNoOwner()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BcuNameTests" + System.Guid.NewGuid().ToString("N"));
            var location = System.IO.Path.Combine(root, "Python", "Python313");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(location, "Lib"));
            var old = InstalledGuard.NameRoots;
            var oldFolders = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                // The temporary folder stands in for a program folder, so that an install folder in it can be trusted
                UninstallToolsGlobalConfig.CustomProgramFiles = new[] { root };
                InstalledGuard.NameRoots = new[] { InstalledGuard.ResolvePath(root) };
                var removed = new ApplicationUninstallerEntry { DisplayName = "Python 3.13.17", InstallLocation = location, UninstallerFullFilename = System.IO.Path.Combine(location, "unins000.exe") };
                var other = new ApplicationUninstallerEntry { DisplayName = "Other", InstallLocation = location + "x" };
                var item = System.IO.Path.Combine(location, "Lib");

                // The folder "Python" is shared with the installed "Python Launcher": it is not a name of the item
                CollectionAssert.DoesNotContain(InstalledGuard.PathSegmentsBelowInstallParent(item, removed), "Python");
                CollectionAssert.Contains(InstalledGuard.PathSegmentsBelowInstallParent(item, removed), "Python313");
                // An application without that location keeps every name of the path
                CollectionAssert.Contains(InstalledGuard.PathSegmentsBelowInstallParent(item, other), "Python");
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = oldFolders;
                InstalledGuard.NameRoots = old;
                System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void TheFoldersAboveTheInstallFolder_InAPathValue_NameNoOwner()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BcuNameTests" + System.Guid.NewGuid().ToString("N"));
            var location = System.IO.Path.Combine(root, "Python", "Python313");
            System.IO.Directory.CreateDirectory(location);
            var old = InstalledGuard.NameRoots;
            var oldFolders = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                // The temporary folder stands in for a program folder, so that an install folder in it can be trusted
                UninstallToolsGlobalConfig.CustomProgramFiles = new[] { root };
                InstalledGuard.NameRoots = new[] { InstalledGuard.ResolvePath(root) };
                var removed = new ApplicationUninstallerEntry { DisplayName = "Python 3.13.17", InstallLocation = location, UninstallerFullFilename = System.IO.Path.Combine(location, "unins000.exe") };
                var text = location + "\\";

                CollectionAssert.DoesNotContain(InstalledGuard.TextSegmentsBelowInstallParent(text, removed), "Python");
                CollectionAssert.Contains(InstalledGuard.TextSegmentsBelowInstallParent(text, removed), "Python313");
                // Text that is not a path inside the install folder is split as before
                CollectionAssert.Contains(InstalledGuard.TextSegmentsBelowInstallParent("Python;Other", removed), "Python");
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = oldFolders;
                InstalledGuard.NameRoots = old;
                System.IO.Directory.Delete(root, true);
            }
        }

        // --- every owner of a name

        private static ApplicationUninstallerEntry Removed() => new()
        {
            DisplayName = "Mozilla Firefox 130.0 (x64 en-US)",
            Publisher = "Mozilla"
        };

        private static FileSystemJunk Leftover(string name) =>
            new(new System.IO.DirectoryInfo(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BcuOwnerTests", name)), Removed(), null);

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ANameThatTwoInstalledApplicationsCouldOwn_IsReleasedOnlyWhenItNamesTheRemovedProductForBoth(bool thunderbirdFirst)
        {
            var thunderbird = Installed("Mozilla Thunderbird", "Mozilla");
            var esr = Installed("Mozilla Firefox ESR", "Mozilla");
            var installed = thunderbirdFirst ? new[] { thunderbird, esr } : new[] { esr, thunderbird };

            // The installed ESR is named "Mozilla Firefox" too, so it keeps the item, whatever the order of the list
            Assert.IsTrue(JunkExecutor.BelongsToInstalledApplication(Leftover("Mozilla Firefox"), installed, out var reason));
            StringAssert.Contains(reason, "Mozilla Firefox ESR");
            // Without the ESR the name is the product that was removed
            Assert.IsFalse(JunkExecutor.BelongsToInstalledApplication(Leftover("Mozilla Firefox"), new[] { thunderbird }, out _));
        }

        [TestMethod]
        public void FindOwners_GivesEveryApplicationThatTheNameCouldBelongTo_AndTheFirstIsTheOwner()
        {
            var thunderbird = Installed("Mozilla Thunderbird", "Mozilla");
            var esr = Installed("Mozilla Firefox ESR", "Mozilla");
            var index = new InstalledIndex(new[] { thunderbird, esr });

            CollectionAssert.AreEquivalent(new[] { thunderbird, esr }, index.FindOwners("Mozilla Firefox").ToList());
            Assert.AreSame(index.FindOwners("Mozilla Firefox")[0], index.FindOwner("Mozilla Firefox"));
            Assert.IsEmpty(index.FindOwners("Nothing Alike"));
        }

        [TestMethod]
        public void TheOtherNamesOfTheOwner_AlsoKeepTheItem()
        {
            var removed = Removed();
            var owner = new ApplicationUninstallerEntry
            {
                DisplayName = "Edition Pack",
                RegistryDisplayName = "Mozilla Firefox Extended",
                Publisher = "Mozilla"
            };

            // The registry name of the installed application is "Mozilla Firefox Extended", so "Mozilla Firefox" could be it
            Assert.IsFalse(InstalledGuard.NamesRemovedProduct("Mozilla Firefox", removed, owner));
            owner.RegistryDisplayName = "Pack";
            Assert.IsTrue(InstalledGuard.NamesRemovedProduct("Mozilla Firefox", removed, owner));
        }

        [TestMethod]
        public void TheInstallFolderNameOfTheOwner_AlsoKeepsTheItem()
        {
            var removed = Removed();
            var owner = new ApplicationUninstallerEntry
            {
                DisplayName = "Edition Pack",
                Publisher = "Mozilla",
                InstallLocation = @"C:\Tools\Mozilla Firefox Dev"
            };

            Assert.IsFalse(InstalledGuard.NamesRemovedProduct("Mozilla Firefox", removed, owner));
        }

        // --- the folders above the install folder

        private static string CreateRoot(out string location)
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BcuNameTests" + System.Guid.NewGuid().ToString("N"));
            location = System.IO.Path.Combine(root, "Suite", "Suite Main");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(location, "Lib"));
            return root;
        }

        private static ApplicationUninstallerEntry StrongApp(string location) => new()
        {
            DisplayName = "Suite Main 1.0",
            Publisher = "Suite Vendor",
            InstallLocation = location,
            UninstallerFullFilename = System.IO.Path.Combine(location, "unins000.exe")
        };

        [TestMethod]
        public void AWeakLocation_KeepsTheNamesOfTheFoldersAbove()
        {
            var root = CreateRoot(out var location);
            var old = InstalledGuard.NameRoots;
            var oldFolders = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                // The temporary folder stands in for a program folder, so that an install folder in it can be trusted
                UninstallToolsGlobalConfig.CustomProgramFiles = new[] { root };
                InstalledGuard.NameRoots = new[] { InstalledGuard.ResolvePath(root) };
                var strong = StrongApp(location);
                Assert.AreEqual(InstallLocationTrust.Strong, strong.GetInstallLocationTrust());
                var weak = new ApplicationUninstallerEntry { DisplayName = "Something Else", InstallLocation = location };
                Assert.AreNotEqual(InstallLocationTrust.Strong, weak.GetInstallLocationTrust());
                var item = System.IO.Path.Combine(location, "Lib");

                CollectionAssert.DoesNotContain(InstalledGuard.PathSegmentsBelowInstallParent(item, strong), "Suite");
                CollectionAssert.Contains(InstalledGuard.PathSegmentsBelowInstallParent(item, weak), "Suite");
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = oldFolders;
                InstalledGuard.NameRoots = old;
                System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void ASuitePartWithoutALocation_KeepsTheNamesOfTheFoldersAbove()
        {
            var root = CreateRoot(out var location);
            var old = InstalledGuard.NameRoots;
            var oldFolders = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                // The temporary folder stands in for a program folder, so that an install folder in it can be trusted
                UninstallToolsGlobalConfig.CustomProgramFiles = new[] { root };
                InstalledGuard.NameRoots = new[] { InstalledGuard.ResolvePath(root) };
                var removed = StrongApp(location);
                var item = System.IO.Path.Combine(location, "Lib");
                var otherPublisher = new ApplicationUninstallerEntry { DisplayName = "Unrelated", Publisher = "Another Vendor" };
                var samePublisherWithLocation = new ApplicationUninstallerEntry
                    { DisplayName = "Suite Tool", Publisher = "Suite Vendor", InstallLocation = @"C:\Elsewhere\Suite Tool" };
                var suitePart = new ApplicationUninstallerEntry { DisplayName = "Suite Shared Files", Publisher = "Suite Vendor" };

                CollectionAssert.DoesNotContain(
                    InstalledGuard.PathSegmentsBelowInstallParent(item, removed, [otherPublisher, samePublisherWithLocation]), "Suite");
                // The part of the same publisher has no location: its files can be in the folder "Suite"
                CollectionAssert.Contains(InstalledGuard.PathSegmentsBelowInstallParent(item, removed, [suitePart]), "Suite");
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = oldFolders;
                InstalledGuard.NameRoots = old;
                System.IO.Directory.Delete(root, true);
            }
        }

        // --- the names that start with each other, in both directions

        [TestMethod]
        [DataRow("VisualStudio", "Visual Studio Code")]
        [DataRow("Edge", "Edge WebView2 Runtime")]
        [DataRow("7zip", "7-Zip ZS")]
        [DataRow("AdobeAcrobat", "Adobe Acrobat Reader")]
        [DataRow("Python313", "Python 3.12")]
        [DataRow("Python 3.13", "Python 3.12")]
        [DataRow("Java", "JavaFX")]
        public void AnInstalledNameThatStartsWithTheNameOfTheItem_KeepsTheItem(string item, string installed)
        {
            Assert.IsTrue(InstalledGuard.NameLooksLike(item, installed), item + " / " + installed);
            Assert.AreEqual(installed, Owner(item, Installed(installed)), item);
        }

        [TestMethod]
        [DataRow("Firefox", "Mozilla Firefox ESR (x64 en-US)", "Mozilla")]
        [DataRow("Acrobat Reader", "Adobe Acrobat Reader DC", "Adobe")]
        [DataRow("WebView2", "Microsoft Edge WebView2 Runtime", "Microsoft Corporation")]
        [DataRow("Firefox", "Mozilla Firefox", "Mozilla")]
        public void AnItemThatIsAWholeWordGroupInsideTheInstalledName_KeepsTheItem(string item, string installed, string publisher)
        {
            Assert.AreEqual(installed, Owner(item, Installed(installed, publisher)), item);
        }

        [TestMethod]
        [DataRow("Notepad++", "Windows Notepad", "Microsoft Corporation")]
        [DataRow("ShortCuts", "Easy Access Keyboard Shortcuts", "Microsoft Corporation")]
        [DataRow("Notepad", "Windows Notepad", "Microsoft Corporation")]
        public void AnItemThatEndsAnotherNameBehindOtherWords_IsNotTheInstalledApplication(string item, string installed, string publisher)
        {
            Assert.IsNull(Owner(item, Installed(installed, publisher)), item);
        }

        [TestMethod]
        public void ARemovedApplicationWithoutAPublisher_KeepsTheNamesOfTheFoldersAbove()
        {
            var root = CreateRoot(out var location);
            var old = InstalledGuard.NameRoots;
            var oldFolders = UninstallToolsGlobalConfig.CustomProgramFiles;
            try
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = new[] { root };
                InstalledGuard.NameRoots = new[] { InstalledGuard.ResolvePath(root) };
                var removed = StrongApp(location);
                removed.Publisher = null;
                var item = System.IO.Path.Combine(location, "Lib");
                var installed = new[] { new ApplicationUninstallerEntry { DisplayName = "Unrelated", Publisher = "Another Vendor", InstallLocation = @"C:\X\Unrelated" } };

                CollectionAssert.Contains(InstalledGuard.PathSegmentsBelowInstallParent(item, removed, installed), "Suite");
            }
            finally
            {
                UninstallToolsGlobalConfig.CustomProgramFiles = oldFolders;
                InstalledGuard.NameRoots = old;
                System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        [DataRow("JavaFX", "Java")]
        [DataRow("GitHubDesktop", "Git")]
        [DataRow("VisualStudioCode", "Visual")]
        public void AnItemWhoseNameStartsWithTheInstalledName_IsNotTheInstalledApplication(string item, string installed)
        {
            Assert.IsFalse(InstalledGuard.NameLooksLike(item, installed), item + " / " + installed);
        }
    }
}
