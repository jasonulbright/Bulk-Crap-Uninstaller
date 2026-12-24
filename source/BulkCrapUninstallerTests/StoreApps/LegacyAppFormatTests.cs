using System;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class LegacyAppFormatTests
    {
        private static readonly PackageFixture Fixture = PackageFixture.Load();

        [TestMethod]
        public void SelectListed_KeepsOnlyUsableMainPackagesWithManifest()
        {
            var catalog = new FakeCatalog(Fixture);

            var listed = LegacyAppFormat.SelectListed(catalog.ListPackages(QueryScope.CurrentUser, true))
                .Select(p => p.FullName).ToList();

            CollectionAssert.AreEquivalent(new[]
            {
                "Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe",
                "Contoso.Notes_2.0.0.0_x64__8wekyb3d8bbwe",
                "Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe"
            }, listed);
        }

        [TestMethod]
        public void Format_ProducesLinesThatTheFactoryParserReadsBack()
        {
            var package = Fixture.Get("Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe");

            var text = LegacyAppFormat.Format(package) + Environment.NewLine
                       + LegacyAppFormat.Format(Fixture.Get("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe"));
            var parsed = FactoryTools.ExtractAppDataSetsFromHelperOutput(text).ToList();

            Assert.AreEqual(2, parsed.Count);
            Assert.AreEqual(package.FullName, parsed[0]["FullName"]);
            Assert.AreEqual("Microsoft Store", parsed[0]["DisplayName"]);
            Assert.AreEqual("True", parsed[0]["IsProtected"]);
            Assert.AreEqual(package.InstallPath, parsed[0]["InstalledLocation"]);
            Assert.AreEqual("False", parsed[1]["IsProtected"]);
            Assert.AreEqual("Contoso Ltd", parsed[1]["PublisherDisplayName"]);
        }

        [TestMethod]
        public void Format_WritesEmptyValueWhenLogoIsMissing()
        {
            var text = LegacyAppFormat.Format(Fixture.Get("Microsoft.WindowsStore_22601.1401.5.0_x64__8wekyb3d8bbwe"));

            var parsed = FactoryTools.ExtractAppDataSetsFromHelperOutput(text).Single();

            Assert.AreEqual("", parsed["Logo"]);
        }

        [TestMethod]
        public void Fixture_LoadsAllRecordFields()
        {
            var notes = Fixture.Get("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe");

            Assert.AreEqual(PackageKind.Main, notes.Kind);
            Assert.AreEqual(PackageSignature.Store, notes.Signature);
            Assert.AreEqual(2, notes.Users.Count);
            Assert.AreEqual("Installed", notes.Users[0].State);
            Assert.AreEqual("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe", notes.DependsOn.Single());
            Assert.IsTrue(notes.IsProvisioned);
            Assert.IsNotNull(notes.InstalledDate);
        }

        [TestMethod]
        public void LibraryAssemblyHasNoWindowsRuntimeReferences()
        {
            var referenced = typeof(PackageRecord).Assembly.GetReferencedAssemblies()
                .Select(a => a.Name ?? "").ToList();

            Assert.IsFalse(referenced.Any(n => n.Contains("Windows.SDK", StringComparison.OrdinalIgnoreCase)
                                               || n.StartsWith("WinRT", StringComparison.OrdinalIgnoreCase)
                                               || n.StartsWith("Windows.", StringComparison.OrdinalIgnoreCase)),
                "References: " + string.Join(", ", referenced));
        }
    }
}
