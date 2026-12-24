using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The registry is never opened: results are made of fixed key names and the subkey count is a fake.
    /// </summary>
    [TestClass]
    public class JunkManagerGuardTests
    {
        private static readonly ApplicationUninstallerEntry App = new() { DisplayName = "Example Application", InstallLocation = @"E:\Games\Whatever" };

        private sealed class StubScanner : IJunkCreator
        {
            public string CategoryName => "Stub";
            public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers) { }
            public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target) => [];
        }

        private static readonly StubScanner Stub = new();

        private static RegistryKeyJunk Key(string path, bool explicitConnection = true)
        {
            var junk = new RegistryKeyJunk(path, App, Stub);
            if (explicitConnection) junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            return junk;
        }

        private static List<IJunkResult> ManyKeys(int count) =>
            Enumerable.Range(0, count).Select(i => (IJunkResult)Key($@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\CLSID\{{{i:D8}-0000-0000-0000-000000000001}}")).ToList();

        [TestMethod]
        public void ApplyResultSetGuard_AtTheLimit_LeavesResultsAlone()
        {
            var results = ManyKeys(JunkManager.MaxRegistryResultsPerScannerAndTarget);

            JunkManager.ApplyResultSetGuard(results);

            Assert.IsTrue(results.All(x => x.Confidence.GetConfidence() == ConfidenceLevel.Good));
        }

        [TestMethod]
        public void ApplyResultSetGuard_AboveTheLimit_RemovesExplicitConnectionAndPenalizes()
        {
            var results = ManyKeys(10_000);
            Assert.IsTrue(results.All(x => x.Confidence.GetConfidence() == ConfidenceLevel.Good));

            JunkManager.ApplyResultSetGuard(results);

            foreach (var result in results)
            {
                Assert.IsFalse(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
                Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.TooManyMatches));
                Assert.AreEqual(ConfidenceLevel.Bad, result.Confidence.GetConfidence());
            }
        }

        [TestMethod]
        public void ApplyResultSetGuard_KeepsOtherEvidenceOfTheResults()
        {
            var results = ManyKeys(JunkManager.MaxRegistryResultsPerScannerAndTarget + 1);
            results[0].Confidence.Add(ConfidenceRecords.ProductNamePerfectMatch);

            JunkManager.ApplyResultSetGuard(results);

            Assert.IsTrue(results[0].Confidence.ConfidenceParts.Contains(ConfidenceRecords.ProductNamePerfectMatch));
        }

        [TestMethod]
        public void ApplyResultSetGuard_OnlyRegistryResultsAreCounted()
        {
            var results = ManyKeys(JunkManager.MaxRegistryResultsPerScannerAndTarget - 1);
            var folder = new FileSystemJunk(new System.IO.DirectoryInfo(@"E:\Games\Whatever"), App, Stub);
            folder.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            results.AddRange(Enumerable.Range(0, 5).Select(_ => (IJunkResult)folder));

            JunkManager.ApplyResultSetGuard(results);

            Assert.IsTrue(folder.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            Assert.IsTrue(results.OfType<RegistryKeyJunk>().All(x => x.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection)));
        }

        [TestMethod]
        public void ImplausibleResultSet_HasNoGoodResultAfterCleanUp()
        {
            var results = ManyKeys(10_000);

            JunkManager.ApplyResultSetGuard(results);
            var cleaned = JunkManager.CleanUpResults(results, _ => 0).ToList();

            Assert.IsTrue(cleaned.Count > 0);
            Assert.IsFalse(cleaned.Any(x => x.Confidence.GetConfidence() is ConfidenceLevel.Good or ConfidenceLevel.VeryGood));
        }

        [TestMethod]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\")]
        [DataRow(@"HKLM\SOFTWARE\Classes")]
        [DataRow(@"hkey_local_machine\software\classes\clsid")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Interface")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\TypeLib")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node\CLSID")]
        [DataRow(@"HKEY_CURRENT_USER\SOFTWARE\Classes")]
        [DataRow(@"HKEY_CURRENT_USER\SOFTWARE\Classes\CLSID")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Wow6432Node")]
        [DataRow(@"HKEY_CURRENT_USER\SOFTWARE")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")]
        [DataRow(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services")]
        public void CleanUpResults_ContainerKey_IsNeverOffered(string path)
        {
            var cleaned = JunkManager.CleanUpResults([Key(path)], _ => 0).ToList();

            Assert.AreEqual(0, cleaned.Count);
        }

        [TestMethod]
        public void CleanUpResults_SpecificSubKeysOfContainers_AreOffered()
        {
            var keys = new[]
            {
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\CLSID\{11111111-2222-3333-4444-555555555555}",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Interface\{11111111-2222-3333-4444-555555555555}",
                @"HKEY_CURRENT_USER\SOFTWARE\Vendor Tools"
            };

            var cleaned = JunkManager.CleanUpResults(keys.Select(x => (IJunkResult)Key(x)), _ => 3).ToList();

            Assert.AreEqual(3, cleaned.Count);
        }

        [TestMethod]
        public void CleanUpResults_RegistryValueInContainerKey_IsOffered()
        {
            var value = new RegistryValueJunk(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes", "SomeValue", App, Stub);
            value.Confidence.Add(ConfidenceRecords.ExplicitConnection);

            Assert.AreEqual(1, JunkManager.CleanUpResults([value], _ => 0).Count());
        }

        [TestMethod]
        public void CleanUpResults_KeyWithManySubKeys_IsOfferedOnlyIfNameMatchesProduct()
        {
            var vendorKey = Key(@"HKEY_LOCAL_MACHINE\SOFTWARE\Some Vendor Group");
            var productKey = Key(@"HKEY_LOCAL_MACHINE\SOFTWARE\Example Application");
            var small = Key(@"HKEY_LOCAL_MACHINE\SOFTWARE\Small Vendor Group");

            var cleaned = JunkManager.CleanUpResults([vendorKey, productKey, small],
                path => path.EndsWith("Small Vendor Group") ? 5 : JunkManager.MaxSubKeysOfOfferedKey + 1).ToList();

            CollectionAssert.AreEquivalent(new[] { productKey, small }, cleaned);
        }

        [TestMethod]
        public void CleanUpResults_UnreadableSubKeyCount_DoesNotHideTheKey()
        {
            var cleaned = JunkManager.CleanUpResults([Key(@"HKEY_LOCAL_MACHINE\SOFTWARE\Some Vendor Group")], _ => null).ToList();

            Assert.AreEqual(1, cleaned.Count);
        }
    }
}
