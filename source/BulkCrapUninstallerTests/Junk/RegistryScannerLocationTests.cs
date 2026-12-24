using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The registry scanners match paths found in the registry against the install location.
    /// These tests feed the matching code fixed values and never open the registry.
    /// </summary>
    [TestClass]
    public class RegistryScannerLocationTests
    {
        private static ApplicationUninstallerEntry Target(string location) => new() { InstallLocation = location, DisplayName = "Test" };

        private static void AssertExplicit(IEnumerable<IJunkResult> results, int expectedCount)
        {
            var list = results.ToList();
            Assert.AreEqual(expectedCount, list.Count);
            foreach (var result in list)
                Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
        }

        [TestMethod]
        public void AppCompat_MatchesWholeSegmentsOnly()
        {
            var values = new[] { @"C:\App\x.exe", @"C:\App2\x.exe", @"C:\Application", @"C:\Other\x.exe" };

            var results = new AppCompatFlagScanner().FindMatchingValues(Target(@"C:\App"), "KEY", values).Cast<RegistryValueJunk>().ToList();

            AssertExplicit(results, 1);
            Assert.AreEqual(@"C:\App\x.exe", results[0].ValueName);
        }

        [TestMethod]
        [DataRow(@"C:\")]
        [DataRow(@"C:")]
        [DataRow(@"\\server\share")]
        [DataRow(@"")]
        public void AppCompat_RootLocationMatchesNothing(string location)
        {
            var values = new[] { @"C:\App\x.exe", @"C:\x.exe", @"\\server\share\x.exe" };

            Assert.AreEqual(0, new AppCompatFlagScanner().FindMatchingValues(Target(location), "KEY", values).Count());
        }

        [TestMethod]
        public void UserAssist_MatchesWholeSegmentsOnly()
        {
            var values = new[] { @"C:\App\x.exe", @"C:\App2\x.exe", @"C:\Other\x.exe", "UEME_CTLSESSION" }
                .Select(UserAssistScanner.Rot13).ToList();

            var results = new UserAssistScanner().FindMatchingValues(Target(@"C:\App"), "KEY", values).Cast<RegistryValueJunk>().ToList();

            AssertExplicit(results, 1);
            Assert.AreEqual(@"C:\App\x.exe", results[0].DisplayValueName);
        }

        [TestMethod]
        public void UserAssist_RootLocationMatchesNothing()
        {
            var values = new[] { @"C:\App\x.exe", @"C:\x.exe" }.Select(UserAssistScanner.Rot13).ToList();

            Assert.AreEqual(0, new UserAssistScanner().FindMatchingValues(Target(@"C:\"), "KEY", values).Count());
        }

        private static KeyValuePair<string, string> Rule(string name, string appPath) =>
            new(name, $"v2.30|Action=Allow|Active=TRUE|Dir=In|App={appPath}|Name=Rule|");

        [TestMethod]
        public void Firewall_MatchesWholeSegmentsOnly()
        {
            var rules = new[]
            {
                Rule("a", @"C:\App\x.exe"), Rule("b", @"C:\App2\x.exe"), Rule("c", @"C:\Other\x.exe"),
                new KeyValuePair<string, string>("d", "v2.30|Action=Allow|")
            };

            var results = new FirewallRuleScanner().FindMatchingRules(Target(@"C:\App"), rules).Cast<RegistryValueJunk>().ToList();

            AssertExplicit(results, 1);
            Assert.AreEqual("a", results[0].ValueName);
        }

        [TestMethod]
        public void Firewall_RootLocationMatchesNothing()
        {
            var rules = new[] { Rule("a", @"C:\App\x.exe"), Rule("b", @"C:\x.exe") };

            Assert.AreEqual(0, new FirewallRuleScanner().FindMatchingRules(Target(@"C:\"), rules).Count());
        }

        [TestMethod]
        public void AudioPolicy_MatchesWholeSegmentsOnly()
        {
            var keys = new[]
            {
                new KeyValuePair<string, string>("k1", @"D:\Program Files\App\x.exe"),
                new KeyValuePair<string, string>("k2", @"D:\Program Files\App2\x.exe"),
                // Volume relative path, has no drive letter
                new KeyValuePair<string, string>("k3", @"\Device\HarddiskVolume3\Program Files\App\x.exe"),
                new KeyValuePair<string, string>("k4", null)
            };

            var results = new AudioPolicyConfigScanner().FindMatchingKeys(Target(@"D:\Program Files\App"), keys).Cast<RegistryKeyJunk>().ToList();

            AssertExplicit(results, 2);
            CollectionAssert.AreEquivalent(new[] { "k1", "k3" }, results.Select(x => x.FullRegKeyPath).ToList());
        }

        [TestMethod]
        public void AudioPolicy_PathOnAnotherDrive_DoesNotMatch()
        {
            var keys = new[]
            {
                new KeyValuePair<string, string>("k1", @"E:\Program Files\App\x.exe"),
                new KeyValuePair<string, string>("k2", @"\srv\share\Program Files\App\x.exe")
            };

            Assert.AreEqual(0, new AudioPolicyConfigScanner().FindMatchingKeys(Target(@"D:\Program Files\App"), keys).Count());
        }

        [TestMethod]
        public void AudioPolicy_ProgramFilesLocationDoesNotMatchUnrelatedValues()
        {
            var keys = new[]
            {
                new KeyValuePair<string, string>("k1", @"C:\Program Files (x86)\Other\x.exe"),
                new KeyValuePair<string, string>("k2", @"C:\Program Files Backup\x.exe"),
                new KeyValuePair<string, string>("k3", @"C:\My Program Files\x.exe")
            };

            Assert.AreEqual(0, new AudioPolicyConfigScanner().FindMatchingKeys(Target(@"D:\Program Files"), keys).Count());
        }

        [TestMethod]
        public void AudioPolicy_RootLocationMatchesNothing()
        {
            var keys = new[] { new KeyValuePair<string, string>("k1", @"C:\App\x.exe") };

            Assert.AreEqual(0, new AudioPolicyConfigScanner().FindMatchingKeys(Target(@"C:\"), keys).Count());
        }

        [TestMethod]
        public void DebugTracing_RootOrRelativeLocationIsNotUsable()
        {
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"C:\")));
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"C:")));
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"")));
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"App")));
            Assert.IsTrue(DebugTracingScanner.HasUsableLocation(Target(@"C:\App")));
        }
    }
}
