using System.Text.Json;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;
using UninstallTools;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class EntrySerializationTests
    {
        [TestMethod]
        public void StorePackage_IsNotWrittenToXmlExport()
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "Contoso Notes",
                StorePackage = PackageFixture.Load().Packages[0]
            };

            var xml = ApplicationEntrySerializer.SerializeApplicationEntriesToXml([entry]);

            Assert.IsFalse(xml.Contains("StorePackage"));
            Assert.IsFalse(xml.Contains("S-1-5-21"));
        }

        private static ApplicationUninstallerEntry StoreEntry() => new()
        {
            RawDisplayName = "Contoso Notes",
            StorePackage = PackageFixture.Load().Packages[0],
            StoreAppDataSize = FileSize.FromKilobytes(2048)
        };

        [TestMethod]
        public void JsonExport_HasTheStoreFields()
        {
            var entry = StoreEntry();
            var json = ApplicationEntrySerializer.SerializeApplicationEntriesToJson([entry, new ApplicationUninstallerEntry()]);

            using var document = JsonDocument.Parse(json);
            var store = document.RootElement[0];
            Assert.AreEqual(entry.StoreAppScope, store.GetProperty("StoreAppScope").GetString());
            Assert.AreEqual(entry.StoreAppPackageType, store.GetProperty("StoreAppPackageType").GetString());
            Assert.AreEqual(entry.StorePackage.FamilyName, store.GetProperty("StoreAppFamilyName").GetString());
            Assert.AreEqual(2048, store.GetProperty("StoreAppDataSizeKb").GetInt64());

            var other = document.RootElement[1];
            Assert.AreEqual(string.Empty, other.GetProperty("StoreAppFamilyName").GetString());
            Assert.AreEqual(0, other.GetProperty("StoreAppDataSizeKb").GetInt64());
        }

        [TestMethod]
        public void XmlExport_HasTheStoreFields_AndLeavesThemOutForOtherEntries()
        {
            var entry = StoreEntry();
            var xml = ApplicationEntrySerializer.SerializeApplicationEntriesToXml(
                [entry, new ApplicationUninstallerEntry { RawDisplayName = "Other" }]);

            StringAssert.Contains(xml, "<StoreAppFamilyName>" + entry.StorePackage.FamilyName + "</StoreAppFamilyName>");
            StringAssert.Contains(xml, "<StoreAppScope>" + entry.StoreAppScope + "</StoreAppScope>");
            StringAssert.Contains(xml, "<StoreAppPackageType>" + entry.StoreAppPackageType + "</StoreAppPackageType>");
            StringAssert.Contains(xml, "<StoreAppDataSize");
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(xml, "<StoreAppFamilyName>").Count);
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(xml, "<StoreAppDataSize").Count);
        }

        [TestMethod]
        public void StoreFields_DoNotChangeTheEntryThatIsExported()
        {
            var entry = StoreEntry();
            ApplicationEntrySerializer.SerializeApplicationEntriesToXml([entry]);

            entry.StorePackage = null;
            Assert.AreEqual(string.Empty, entry.StoreAppFamilyName);
        }

        [TestMethod]
        public void MergingStoreEntries_KeepsEachEntrysOwnComputedValues()
        {
            var packages = PackageFixture.Load().Packages;
            var baseEntry = new ApplicationUninstallerEntry { RawDisplayName = "One", StorePackage = packages[0] };
            var other = new ApplicationUninstallerEntry { RawDisplayName = "Two", StorePackage = packages[1] };
            var baseFamily = baseEntry.StoreAppFamilyName;
            var otherFamily = other.StoreAppFamilyName;
            Assert.AreNotEqual(baseFamily, otherFamily);

            new UninstallTools.Factory.InfoAdders.InfoAdderManager().CopyMissingInformation(baseEntry, other);

            Assert.AreEqual(baseFamily, baseEntry.StoreAppFamilyName);
            Assert.AreEqual(otherFamily, other.StoreAppFamilyName);
            Assert.AreEqual(baseEntry.StorePackage.FamilyName, baseEntry.StoreAppFamilyName);
        }
    }
}
