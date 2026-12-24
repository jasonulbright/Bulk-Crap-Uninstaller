using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class StoreAppScanTests
    {
        private static readonly PackageFixture Fixture = PackageFixture.Load();

        private static string JsonOutput(params PackageRecord[] packages) =>
            string.Join("\r\n", packages.Select(StoreAppProtocol.WritePackage)) + "\r\n";

        private static FactoryTools.HelperRunResult Ran(int exitCode, string output) => new(true, true, exitCode, output);

        [TestMethod]
        public void Scan_ReadsJsonOutput()
        {
            var calls = new List<string>();

            var result = StoreAppScan.Scan(args =>
            {
                calls.Add(args);
                return Ran(0, JsonOutput(Fixture.Packages.ToArray()));
            });

            CollectionAssert.AreEqual(new[] { "query" }, calls);
            Assert.AreEqual(Fixture.Packages.Count, result.Packages.Count);
            Assert.AreEqual(0, result.Messages.Count);
        }

        [TestMethod]
        public void Scan_FallsBackToTheOriginalCommandWhenHelperDoesNotKnowTheNewOne()
        {
            var calls = new List<string>();
            var legacyText = LegacyAppFormat.Format(Fixture.Packages[0]);

            var result = StoreAppScan.Scan(args =>
            {
                calls.Add(args);
                return args == "query" ? Ran(160, "") : Ran(0, legacyText);
            });

            CollectionAssert.AreEqual(new[] { "query", "/query" }, calls);
            Assert.AreEqual(1, result.Packages.Count);
            Assert.AreEqual(Fixture.Packages[0].FullName, result.Packages[0].FullName);
            Assert.AreEqual(0, result.Messages.Count);
        }

        [TestMethod]
        public void Scan_ReportsTimeoutAndReturnsNoPackages()
        {
            var result = StoreAppScan.Scan(_ => new FactoryTools.HelperRunResult(true, false, -1, null));

            Assert.AreEqual(0, result.Packages.Count);
            Assert.AreEqual(1, result.Messages.Count);
            StringAssert.Contains(result.Messages[0], "too long");
        }

        [TestMethod]
        public void Scan_PutsHelperErrorTextInTheMessage()
        {
            var error = StoreAppProtocol.WriteError(new ProtocolError("0x80070005", "Access is denied", "AccessDenied"));

            var result = StoreAppScan.Scan(_ => Ran(5, error));

            Assert.AreEqual(0, result.Packages.Count);
            Assert.AreEqual(1, result.Messages.Count);
            StringAssert.Contains(result.Messages[0], "0x80070005");
            StringAssert.Contains(result.Messages[0], "Access is denied");
        }

        [TestMethod]
        public void Scan_KeepsPackagesThatWereReadBeforeAFailure()
        {
            var output = JsonOutput(Fixture.Packages[0]) +
                         StoreAppProtocol.WriteError(new ProtocolError("0x80004005", "Failed", "Failed"));

            var result = StoreAppScan.Scan(_ => Ran(1627, output));

            Assert.AreEqual(1, result.Packages.Count);
            Assert.AreEqual(1, result.Messages.Count);
        }

        [TestMethod]
        public void Scan_ReportsExitCodeWhenHelperGivesNoErrorText()
        {
            var result = StoreAppScan.Scan(_ => Ran(1627, ""));

            Assert.AreEqual(1, result.Messages.Count);
            StringAssert.Contains(result.Messages[0], "0x0000065B");
        }

        [TestMethod]
        public void Scan_IsSilentWhenHelperIsMissing()
        {
            var result = StoreAppScan.Scan(_ => new FactoryTools.HelperRunResult(false, false, -1, null));

            Assert.AreEqual(0, result.Packages.Count);
            Assert.AreEqual(0, result.Messages.Count);
        }
    }

    [TestClass]
    public class StoreAppEntryTests
    {
        private static readonly PackageFixture Fixture = PackageFixture.Load();
        private const string Helper = @"C:\BCU\StoreAppHelper.exe";

        [TestMethod]
        public void CreateEntry_MapsPackageFields()
        {
            var package = Fixture.Get("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe");

            var entry = StoreAppFactory.CreateEntry(package, Helper, @"C:\Windows");

            Assert.AreEqual(package.FullName, entry.Comment);
            Assert.AreEqual(package.FullName, entry.CacheIdOverride);
            Assert.AreEqual("Contoso.Notes", entry.RatingId);
            Assert.AreEqual("Contoso Notes", entry.RawDisplayName);
            Assert.AreEqual("Contoso Ltd", entry.Publisher);
            Assert.AreEqual(package.InstallPath, entry.InstallLocation);
            Assert.AreEqual(UninstallTools.UninstallerType.StoreApp, entry.UninstallerKind);
            Assert.AreEqual($"\"{Helper}\" /uninstall \"{package.FullName}\"", entry.UninstallString);
            Assert.AreEqual(entry.UninstallString, entry.QuietUninstallString);
            Assert.IsFalse(entry.IsProtected);
            Assert.IsFalse(entry.SystemComponent);
        }

        [TestMethod]
        public void CreateEntry_ProtectsSystemSignedPackages()
        {
            var entry = StoreAppFactory.CreateEntry(
                Fixture.Get("Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe"), Helper, @"C:\Windows");

            Assert.IsTrue(entry.IsProtected);
            Assert.IsTrue(entry.SystemComponent);
        }

        [TestMethod]
        public void CreateEntry_UsesFullNameWhenManifestHasNoDisplayName()
        {
            var package = Fixture.Get("Fabrikam.Game_1.0.0.0_x86__abc123def456");

            var entry = StoreAppFactory.CreateEntry(package, Helper, @"C:\Windows");

            Assert.AreEqual(package.FullName, entry.RawDisplayName);
        }

        [TestMethod]
        public void CreateEntry_MarksPackagesInsideTheWindowsFolderAsSystemComponents()
        {
            var package = Fixture.Get("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe")
                with { InstallPath = @"C:\Windows\SystemApps\Contoso.Notes_1.0" };

            var entry = StoreAppFactory.CreateEntry(package, Helper, @"C:\Windows");

            Assert.IsTrue(entry.SystemComponent);
            Assert.IsFalse(entry.IsProtected);
        }
    }
}
