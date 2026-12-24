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
    }
}
