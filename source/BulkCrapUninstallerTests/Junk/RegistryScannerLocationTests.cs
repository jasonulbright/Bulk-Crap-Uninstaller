using System.Collections.Generic;
using System.IO;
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
        private static readonly string ProgramFiles = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles);

        /// <summary>Test paths are written below C:\ and moved below Program Files so that the location is trusted.</summary>
        private static string P(string path) =>
            path != null && path.StartsWith(@"C:\", System.StringComparison.Ordinal) && path.Length > 3 ? ProgramFiles + @"\" + path.Substring(3) : path;

        private static ApplicationUninstallerEntry Target(string location) =>
            new()
            {
                InstallLocation = location, DisplayName = "Test",
                SortedExecutables = string.IsNullOrEmpty(location) ? null : [Path.Combine(location, "app.exe")],
                // The uninstaller inside the folder is what makes the location trusted
                UninstallString = string.IsNullOrEmpty(location) ? null : "\"" + Path.Combine(location, "unins000.exe") + "\""
            };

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
            var values = new[] { P(@"C:\App\x.exe"), P(@"C:\App2\x.exe"), P(@"C:\Application"), P(@"C:\Other\x.exe") };

            var results = new AppCompatFlagScanner().FindMatchingValues(Target(P(@"C:\App")), "KEY", values).Cast<RegistryValueJunk>().ToList();

            AssertExplicit(results, 1);
            Assert.AreEqual(P(@"C:\App\x.exe"), results[0].ValueName);
        }

        [TestMethod]
        [DataRow(@"C:\")]
        [DataRow(@"C:")]
        [DataRow(@"\\server\share")]
        [DataRow(@"")]
        public void AppCompat_RootLocationMatchesNothing(string location)
        {
            var values = new[] { P(@"C:\App\x.exe"), P(@"C:\x.exe"), @"\\server\share\x.exe" };

            Assert.AreEqual(0, new AppCompatFlagScanner().FindMatchingValues(Target(location), "KEY", values).Count());
        }

        [TestMethod]
        public void UserAssist_MatchesWholeSegmentsOnly()
        {
            var values = new[] { P(@"C:\App\x.exe"), P(@"C:\App2\x.exe"), P(@"C:\Other\x.exe"), "UEME_CTLSESSION" }
                .Select(UserAssistScanner.Rot13).ToList();

            var results = new UserAssistScanner().FindMatchingValues(Target(P(@"C:\App")), "KEY", values).Cast<RegistryValueJunk>().ToList();

            AssertExplicit(results, 1);
            Assert.AreEqual(P(@"C:\App\x.exe"), results[0].DisplayValueName);
        }

        [TestMethod]
        public void UserAssist_RootLocationMatchesNothing()
        {
            var values = new[] { P(@"C:\App\x.exe"), P(@"C:\x.exe") }.Select(UserAssistScanner.Rot13).ToList();

            Assert.AreEqual(0, new UserAssistScanner().FindMatchingValues(Target(@"C:\"), "KEY", values).Count());
        }

        private static KeyValuePair<string, string> Rule(string name, string appPath) =>
            new(name, $"v2.30|Action=Allow|Active=TRUE|Dir=In|App={appPath}|Name=Rule|");

        [TestMethod]
        public void Firewall_MatchesWholeSegmentsOnly()
        {
            var rules = new[]
            {
                Rule("a", P(@"C:\App\x.exe")), Rule("b", P(@"C:\App2\x.exe")), Rule("c", P(@"C:\Other\x.exe")),
                new KeyValuePair<string, string>("d", "v2.30|Action=Allow|")
            };

            var results = new FirewallRuleScanner().FindMatchingRules(Target(P(@"C:\App")), rules).Cast<RegistryValueJunk>().ToList();

            AssertExplicit(results, 1);
            Assert.AreEqual("a", results[0].ValueName);
        }

        [TestMethod]
        public void Firewall_RootLocationMatchesNothing()
        {
            var rules = new[] { Rule("a", P(@"C:\App\x.exe")), Rule("b", P(@"C:\x.exe")) };

            Assert.AreEqual(0, new FirewallRuleScanner().FindMatchingRules(Target(@"C:\"), rules).Count());
        }

        [TestMethod]
        public void AudioPolicy_MatchesWholeSegmentsOnly()
        {
            var unrootedProgramFiles = ProgramFiles.Substring(Path.GetPathRoot(ProgramFiles).Length);
            var keys = new[]
            {
                new KeyValuePair<string, string>("k1", Path.Combine(ProgramFiles, "App", "x.exe")),
                new KeyValuePair<string, string>("k2", Path.Combine(ProgramFiles, "App2", "x.exe")),
                // Volume relative path, has no drive letter
                new KeyValuePair<string, string>("k3", @"\Device\HarddiskVolume3\" + unrootedProgramFiles + @"\App\x.exe"),
                new KeyValuePair<string, string>("k4", Path.Combine(ProgramFiles, "MyApp", "x.exe")),
                new KeyValuePair<string, string>("k5", null)
            };

            var results = new AudioPolicyConfigScanner().FindMatchingKeys(Target(Path.Combine(ProgramFiles, "App")), keys).Cast<RegistryKeyJunk>().ToList();

            AssertExplicit(results, 2);
            CollectionAssert.AreEquivalent(new[] { "k1", "k3" }, results.Select(x => x.FullRegKeyPath).ToList());
        }

        [TestMethod]
        public void AudioPolicy_PathOnAnotherDrive_DoesNotMatch()
        {
            var otherDrive = ProgramFiles.StartsWith("E:", System.StringComparison.OrdinalIgnoreCase) ? "F:" : "E:";
            var unrooted = ProgramFiles.Substring(2);
            var keys = new[]
            {
                new KeyValuePair<string, string>("k1", otherDrive + unrooted + @"\App\x.exe"),
                new KeyValuePair<string, string>("k2", @"\\srv\share" + unrooted + @"\App\x.exe")
            };

            Assert.AreEqual(0, new AudioPolicyConfigScanner().FindMatchingKeys(Target(Path.Combine(ProgramFiles, "App")), keys).Count());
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

            // The location itself has no trust, so nothing matches. The matcher alone also rejects all of these.
            Assert.AreEqual(0, new AudioPolicyConfigScanner().FindMatchingKeys(Target(ProgramFiles), keys).Count());
            Assert.IsFalse(keys.Any(x => Klocman.Tools.PathTools.ContainsPathSegments(x.Value, @"D:\Program Files")));
        }

        [TestMethod]
        public void AudioPolicy_RootLocationMatchesNothing()
        {
            var keys = new[] { new KeyValuePair<string, string>("k1", P(@"C:\App\x.exe")) };

            Assert.AreEqual(0, new AudioPolicyConfigScanner().FindMatchingKeys(Target(@"C:\"), keys).Count());
        }

        [TestMethod]
        public void DebugTracing_RootOrRelativeLocationIsNotUsable()
        {
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"C:\")));
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"C:")));
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"")));
            Assert.IsFalse(DebugTracingScanner.HasUsableLocation(Target(@"App")));
            Assert.IsTrue(DebugTracingScanner.HasUsableLocation(Target(P(@"C:\App"))));
        }
    }
}
