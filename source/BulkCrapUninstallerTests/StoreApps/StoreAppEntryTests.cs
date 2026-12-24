using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class StoreAppEntryTests
    {
        private static readonly PackageFixture Fixture = PackageFixture.Load();
        private const string Helper = @"C:\BCU\StoreAppHelper.exe";
        private const string Notes = "Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe";
        private const string Store = "Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe";

        private static bool Exists(string path) => true;
        private static bool Missing(string path) => false;

        private static ApplicationUninstallerEntry Create(PackageRecord package, Func<string, bool> exists = null,
            BlockReason? blockedBecause = null) =>
            StoreAppFactory.CreateEntry(package, Helper, @"C:\Windows", exists ?? Exists, blockedBecause);

        [TestMethod]
        public void CreateEntry_MapsPackageFields()
        {
            var package = Fixture.Get(Notes);

            var entry = Create(package);

            Assert.AreEqual(package.FullName, entry.Comment);
            Assert.AreEqual(package.FullName, entry.CacheIdOverride);
            Assert.AreEqual("Contoso.Notes", entry.RatingId);
            Assert.AreEqual("Contoso Notes", entry.RawDisplayName);
            Assert.AreEqual("Contoso Ltd", entry.Publisher);
            Assert.AreEqual(package.InstallPath, entry.InstallLocation);
            Assert.AreEqual(UninstallerType.StoreApp, entry.UninstallerKind);
            Assert.AreEqual($"\"{Helper}\" remove --full-name \"{package.FullName}\" --scope user", entry.UninstallString);
            Assert.AreEqual(entry.UninstallString, entry.QuietUninstallString);
            Assert.IsFalse(entry.IsProtected);
            Assert.IsFalse(entry.SystemComponent);
        }

        [TestMethod]
        public void CreateEntry_UsesPackageInstalledDateAndVersion()
        {
            var package = Fixture.Get(Notes) with { Version = "2.1.0.0" };

            var entry = Create(package);

            Assert.AreEqual(new DateTimeOffset(2026, 3, 4, 10, 20, 30, TimeSpan.Zero).LocalDateTime, entry.InstallDate);
            Assert.AreEqual("2.1.0.0", entry.DisplayVersion);
        }

        [TestMethod]
        public void CreateEntry_LeavesDateEmptyWhenPackageHasNoInstalledDate()
        {
            var entry = Create(Fixture.Get("Fabrikam.Game_1.0.0.0_x86__abc123def456"));

            Assert.AreEqual(default, entry.InstallDate);
            Assert.IsNull(Create(Fixture.Get(Notes) with { Version = "" }).DisplayVersion);
        }

        [TestMethod]
        public void CreateEntry_ProtectsSystemSignedPackages()
        {
            var entry = Create(Fixture.Get(Store));

            Assert.IsTrue(entry.IsProtected);
            Assert.IsTrue(entry.SystemComponent);
        }

        [TestMethod]
        public void CreateEntry_UsesFullNameWhenNoNameIsKnown()
        {
            var package = Fixture.Get("Fabrikam.Game_1.0.0.0_x86__abc123def456");

            Assert.AreEqual(package.FullName, Create(package).RawDisplayName);
        }

        [TestMethod]
        public void CreateEntry_KeepsPackageWhoseFolderIsMissing()
        {
            var package = Fixture.Get(Notes);

            var entry = Create(package, Missing);

            Assert.IsNull(entry.InstallLocation);
            Assert.AreEqual(package.FullName, entry.Comment);
            Assert.IsTrue(entry.IsValid);
            Assert.IsFalse(string.IsNullOrEmpty(entry.UninstallString));
        }

        [TestMethod]
        public void CreateEntry_KeepsPackageWithoutInstallPath()
        {
            var entry = Create(Fixture.Get(Notes) with { InstallPath = null });

            Assert.IsNull(entry.InstallLocation);
        }

        [TestMethod]
        public void CreateEntry_MarksPackagesInsideTheWindowsFolderAsSystemComponents()
        {
            var package = Fixture.Get(Notes) with { InstallPath = @"C:\Windows\SystemApps\Contoso.Notes_1.0" };

            var entry = Create(package);

            Assert.IsTrue(entry.SystemComponent);
            Assert.IsFalse(entry.IsProtected);
        }

        [TestMethod]
        [DataRow("Microsoft.DesktopAppInstaller")]
        [DataRow("Microsoft.VCLibs.140.00")]
        [DataRow("Microsoft.WindowsStore")]
        public void CreateEntry_ProtectsPackagesThatMustNotBeRemoved(string name)
        {
            var package = Fixture.Get(Notes) with { Name = name };

            var entry = Create(package);

            Assert.IsTrue(entry.IsProtected);
        }

        [TestMethod]
        public void SetRemovalScope_ChangesTheCommandOfAStoreEntry()
        {
            var entry = Create(Fixture.Get(Notes));

            StoreAppFactory.SetRemovalScope(entry, RemovalScope.AllUsers);

            StringAssert.EndsWith(entry.UninstallString, "--scope all");
            StringAssert.Contains(entry.UninstallString, Notes);
            Assert.AreEqual(entry.UninstallString, entry.QuietUninstallString);

            StoreAppFactory.SetRemovalScope(entry, RemovalScope.CurrentUser);

            StringAssert.EndsWith(entry.UninstallString, "--scope user");
        }

        [TestMethod]
        public void SetRemovalScope_LeavesOtherEntriesAlone()
        {
            var entry = new ApplicationUninstallerEntry { UninstallString = "x.exe /u", UninstallerKind = UninstallerType.Nsis };

            StoreAppFactory.SetRemovalScope(entry, RemovalScope.AllUsers);

            Assert.AreEqual("x.exe /u", entry.UninstallString);
        }

        [TestMethod]
        public void TryDescribe_GivesTextForCodesTheHelperReturns()
        {
            foreach (var code in new[] { RemovalCodes.Protected, RemovalCodes.InUse, RemovalCodes.HasDependents,
                         RemovalCodes.NotInstalledForUser, RemovalCodes.NotFound, RemovalCodes.TimedOut, RemovalCodes.DeprovisionFailed })
            {
                Assert.IsTrue(StoreAppErrors.TryDescribe(code, out var text), code.ToString());
                Assert.IsFalse(string.IsNullOrWhiteSpace(text));
            }

            Assert.IsFalse(StoreAppErrors.TryDescribe(1, out _));
        }

        [TestMethod]
        public void IsListed_ListsComponentsOnlyWhenAskedTo()
        {
            var framework = Fixture.Get("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe");

            Assert.IsFalse(StoreAppFactory.IsListed(framework));
            Assert.IsTrue(StoreAppFactory.IsListed(framework, true));
            Assert.IsFalse(StoreAppFactory.IsListed(framework with { IsDisabled = true }, true));
        }

        [TestMethod]
        public void CreateEntry_ProtectsAFrameworkThatOtherPackagesNeed()
        {
            var framework = Fixture.Get("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe");
            var reason = RemovalPlanner.Plan(framework.FullName, RemovalScope.AllUsers, Fixture.Packages, null).Reason;

            var entry = Create(framework, blockedBecause: reason);

            Assert.AreEqual(BlockReason.HasDependents, reason);
            Assert.IsTrue(entry.IsProtected);
        }

        [TestMethod]
        public void CreateEntry_OffersAFrameworkThatNobodyNeeds()
        {
            var framework = Fixture.Get("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe");
            var others = Fixture.Packages.Where(p => p.FullName != Notes).ToList();
            var reason = RemovalPlanner.Plan(framework.FullName, RemovalScope.AllUsers, others, null).Reason;

            var entry = Create(framework, blockedBecause: reason);

            Assert.IsFalse(entry.IsProtected);
        }

        [TestMethod]
        public void SetRemovalScope_AddsDeprovisionOnlyForProvisionedPackagesAndAllUsers()
        {
            var provisioned = Create(Fixture.Get(Notes));
            provisioned.StorePackage = Fixture.Get(Notes);
            var notProvisioned = Create(Fixture.Get(Notes) with { IsProvisioned = false });
            notProvisioned.StorePackage = Fixture.Get(Notes) with { IsProvisioned = false };

            StoreAppFactory.SetRemovalScope(provisioned, RemovalScope.AllUsers, true);
            StoreAppFactory.SetRemovalScope(notProvisioned, RemovalScope.AllUsers, true);

            StringAssert.EndsWith(provisioned.UninstallString, "--scope all --deprovision");
            StringAssert.EndsWith(notProvisioned.UninstallString, "--scope all");

            StoreAppFactory.SetRemovalScope(provisioned, RemovalScope.CurrentUser, true);
            StringAssert.EndsWith(provisioned.UninstallString, "--scope user");
        }

        [TestMethod]
        public void IsListed_AcceptsOnlyUsableMainPackages()
        {
            Assert.IsTrue(StoreAppFactory.IsListed(Fixture.Get(Notes)));
            Assert.IsTrue(StoreAppFactory.IsListed(Fixture.Get("Fabrikam.Game_1.0.0.0_x86__abc123def456")),
                "A package without a readable manifest is still listed");
            Assert.IsFalse(StoreAppFactory.IsListed(Fixture.Get("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe")));
            Assert.IsFalse(StoreAppFactory.IsListed(Fixture.Get("Fabrikam.Broken_3.0.0.0_neutral__abc123def456")));
            Assert.IsFalse(StoreAppFactory.IsListed(Fixture.Get(Notes) with { IsNotAvailable = true }));
        }
    }
}
