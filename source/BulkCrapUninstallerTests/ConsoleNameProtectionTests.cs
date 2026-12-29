using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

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
            try
            {
                InstalledGuard.NameRoots = new[] { InstalledGuard.ResolvePath(root) };
                var removed = new ApplicationUninstallerEntry { DisplayName = "Python 3.13.17", InstallLocation = location };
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
            try
            {
                InstalledGuard.NameRoots = new[] { InstalledGuard.ResolvePath(root) };
                var removed = new ApplicationUninstallerEntry { DisplayName = "Python 3.13.17", InstallLocation = location };
                var text = location + "\\";

                CollectionAssert.DoesNotContain(InstalledGuard.TextSegmentsBelowInstallParent(text, removed), "Python");
                CollectionAssert.Contains(InstalledGuard.TextSegmentsBelowInstallParent(text, removed), "Python313");
                // Text that is not a path inside the install folder is split as before
                CollectionAssert.Contains(InstalledGuard.TextSegmentsBelowInstallParent("Python;Other", removed), "Python");
            }
            finally
            {
                InstalledGuard.NameRoots = old;
                System.IO.Directory.Delete(root, true);
            }
        }
    }
}
