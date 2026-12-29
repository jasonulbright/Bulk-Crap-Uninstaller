using System;
using System.Collections.Generic;
using System.Linq;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The leftover scan after an uninstall gets every application, so that the rules for shared folders keep
    ///     working. The protection checks get only the applications that are still installed.
    /// </summary>
    [TestClass]
    public class ConsoleLeftoverScanListsTests
    {
        private static readonly Guid BundleId = Guid.Parse("9b3415f5-afcc-46ea-9954-a8000df10f86");

        private static ApplicationUninstallerEntry Bundle() => new()
        {
            DisplayName = "Python 3.13.17 (64-bit)",
            IsRegistered = true,
            RegistryKeyName = BundleId.ToString("B"),
            BundleProviderKey = BundleId,
            UninstallString = "\"C:\\ProgramData\\Package Cache\\" + BundleId.ToString("B") + "\\python.exe\" /uninstall"
        };

        private static ApplicationUninstallerEntry Package(Guid id) =>
            new() { DisplayName = "Package " + id, BundleProviderKey = id, IsRegistered = true };

        [TestMethod]
        public void Create_TheScannersGetEveryApplication_AndTheProtectionGetsTheOnesThatStay()
        {
            var package = Package(Guid.NewGuid());
            var other = new ApplicationUninstallerEntry { DisplayName = "Other" };
            var bundle = Bundle();
            var installed = new List<ApplicationUninstallerEntry> { bundle, package, other };
            BurnBundleLocation.Apply(installed, () => new[] { (BundleId, new BurnBundleLocation.PackageLink(package.BundleProviderKey, true)) }
                .ToLookup(x => x.Item1, x => x.Item2));

            var lists = LeftoverScanLists.Create([bundle], installed, true);

            CollectionAssert.AreEquivalent(installed, lists.ForScanners.ToList());
            CollectionAssert.AreEquivalent(new[] { other }, lists.StillInstalled);
            CollectionAssert.AreEquivalent(new[] { package }, lists.RemovedWithBundles.ToList());
        }

        [TestMethod]
        public void Create_ApplicationsWithoutABundle_StayInstalledExceptTheRemovedOnes()
        {
            var removed = new ApplicationUninstallerEntry { DisplayName = "Removed" };
            var other = new ApplicationUninstallerEntry { DisplayName = "Other" };

            var lists = LeftoverScanLists.Create([removed], [removed, other], false);

            CollectionAssert.AreEquivalent(new[] { removed, other }, lists.ForScanners.ToList());
            CollectionAssert.AreEquivalent(new[] { other }, lists.StillInstalled);
            Assert.IsEmpty(lists.RemovedWithBundles);
        }
    }
}
