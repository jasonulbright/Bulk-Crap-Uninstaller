using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Drive;
using UninstallTools.Junk.Finders.Misc;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// Scanners may only use the install location to connect junk to an application if the location is trusted.
    /// Registry access is replaced by fixed values.
    /// </summary>
    [TestClass]
    public class InstallLocationTrustScannerTests
    {
        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        private static string StrongLocation => Path.Combine(ProgramFiles, "Example Application");

        private static ApplicationUninstallerEntry Entry(string location) => new() { InstallLocation = location, DisplayName = "Example Application" };

        /// <summary>Strong: inside Program Files, folder named like the application.</summary>
        private static ApplicationUninstallerEntry Strong() => Entry(StrongLocation);

        /// <summary>Weak: outside Program Files, no evidence.</summary>
        private static ApplicationUninstallerEntry Weak() => Entry(@"E:\Games\Whatever");

        /// <summary>None: the Program Files folder itself.</summary>
        private static ApplicationUninstallerEntry None() => Entry(ProgramFiles);

        private static string Inside(ApplicationUninstallerEntry entry, string file) => Path.Combine(entry.InstallLocation, file);

        [TestMethod]
        public void TestEntries_HaveExpectedTrust()
        {
            Assert.AreEqual(InstallLocationTrust.Strong, Strong().GetInstallLocationTrust());
            Assert.AreEqual(InstallLocationTrust.Weak, Weak().GetInstallLocationTrust());
            Assert.AreEqual(InstallLocationTrust.None, None().GetInstallLocationTrust());
        }

        private static void AssertOnlyStrongMatches(Func<ApplicationUninstallerEntry, int> countResults)
        {
            Assert.AreEqual(1, countResults(Strong()), "strong location");
            Assert.AreEqual(0, countResults(Weak()), "weak location");
            Assert.AreEqual(0, countResults(None()), "location without trust");
        }

        [TestMethod]
        public void AppCompat_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
            new AppCompatFlagScanner().FindMatchingValues(t, "KEY", [Inside(t, "x.exe"), @"Q:\Unrelated\y.exe"]).Count());

        [TestMethod]
        public void UserAssist_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
            new UserAssistScanner().FindMatchingValues(t, "KEY", new[] { Inside(t, "x.exe"), @"Q:\Unrelated\y.exe" }.Select(UserAssistScanner.Rot13).ToList()).Count());

        [TestMethod]
        public void Firewall_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
            new FirewallRuleScanner().FindMatchingRules(t, [
                new KeyValuePair<string, string>("a", $"v2.30|Action=Allow|App={Inside(t, "x.exe")}|Name=A|"),
                new KeyValuePair<string, string>("b", @"v2.30|Action=Allow|App=Q:\Unrelated\y.exe|Name=B|")]).Count());

        [TestMethod]
        public void AudioPolicy_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
            new AudioPolicyConfigScanner().FindMatchingKeys(t, [
                new KeyValuePair<string, string>("a", Inside(t, "x.exe")),
                new KeyValuePair<string, string>("b", @"Q:\Unrelated\y.exe")]).Count());

        [TestMethod]
        public void InstallerFolders_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
        {
            var scanner = new InstallerFoldersScanner();
            scanner.Setup(new List<ApplicationUninstallerEntry> { t });
            return scanner.FindMatchingValues(t, "KEY", [Inside(t, "data") + "\\", @"Q:\Unrelated\"]).Count();
        });

        [TestMethod]
        public void EventLog_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
        {
            var node = new EventLogScanner().TryCreateNode(t, [], "KEY", Inside(t, @"bin\messages.dll"));
            return node == null ? 0 : 1;
        });

        [TestMethod]
        public void Com_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
            ComScanner.SelectEntries(t, [
                new ComScanner.ComEntry("{1}") { FullFilename = Inside(t, "server.dll") },
                new ComScanner.ComEntry("{2}") { FullFilename = @"Q:\Unrelated\server.dll" }], _ => false).Count());

        [TestMethod]
        public void Com_InstallFolderDoesNotExist_StillSelectsItsServers()
        {
            // After a normal uninstall the folder is gone. The real system directory check must not treat it as a system folder.
            var target = Strong();
            Assert.IsFalse(Directory.Exists(target.InstallLocation));

            var selected = ComScanner.SelectEntries(target, [
                new ComScanner.ComEntry("{1}") { FullFilename = Inside(target, "server.dll") },
                new ComScanner.ComEntry("{2}") { FullFilename = @"Q:\Unrelated\server.dll" }]).ToList();

            Assert.AreEqual(1, selected.Count);
            Assert.AreEqual("{1}", selected[0].Guid);
        }

        [TestMethod]
        [DataRow("mscoree.dll")]
        [DataRow(@"bin\server.dll")]
        [DataRow(@".\server.dll")]
        [DataRow(@"\Vendor\server.dll")]
        [DataRow(@"C:server.dll")]
        [DataRow(@"%SystemRoot%\System32\BcuTestMissing.dll")]
        [DataRow(@"%windir%\BcuTestMissing\server.dll")]
        [DataRow("\"Q:\\Vendor\\server.dll")]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(null)]
        public void Com_GetServerPath_SkipsRelativeAndSystemPaths(string value)
        {
            Assert.IsNull(ComScanner.GetServerPath(value));
        }

        [TestMethod]
        [DataRow(@"Q:\Vendor\App\server.dll", @"Q:\Vendor\App\server.dll")]
        [DataRow(@"  Q:\Vendor\App\server.dll  ", @"Q:\Vendor\App\server.dll")]
        [DataRow("\"Q:\\Vendor\\My App\\server.dll\"", @"Q:\Vendor\My App\server.dll")]
        [DataRow("\"Q:\\Vendor\\My App\\server.exe\" /automation -embedding", @"Q:\Vendor\My App\server.exe")]
        public void Com_GetServerPath_ReturnsFullPathOfMissingServer(string value, string expected)
        {
            Assert.AreEqual(expected, ComScanner.GetServerPath(value));
        }

        [TestMethod]
        public void Com_GetServerPath_ExpandsEnvironmentVariables()
        {
            var expected = Path.Combine(ProgramFiles, "BcuTestVendor", "server.dll");

            Assert.AreEqual(expected, ComScanner.GetServerPath(@"%ProgramFiles%\BcuTestVendor\server.dll"));
        }

        [TestMethod]
        [DataRow("mscoree.dll")]
        [DataRow(@"bin\server.dll")]
        [DataRow(@"..\Example Application\server.dll")]
        public void Com_ServerWithoutFullPath_IsNeverInsideTheInstallLocation(string serverPath)
        {
            // Such a path must not be resolved against the current directory of the process
            var selected = ComScanner.SelectEntries(Strong(), [new ComScanner.ComEntry("{1}") { FullFilename = serverPath }], _ => false);

            Assert.AreEqual(0, selected.Count());
        }

        [TestMethod]
        public void Com_WideLocationWithManyServers_ReturnsNothing()
        {
            var entries = Enumerable.Range(0, 50)
                .Select(i => new ComScanner.ComEntry("{" + i + "}") { FullFilename = Path.Combine(ProgramFiles, "Vendor" + i, "server.dll") })
                .ToList();

            Assert.AreEqual(0, ComScanner.SelectEntries(None(), entries, _ => false).Count());
            Assert.AreEqual(0, ComScanner.SelectEntries(Entry(@"C:\"), entries, _ => false).Count());
        }

        [TestMethod]
        public void SoftwareRegKey_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
        {
            var values = new Dictionary<string, string> { ["InstallDir"] = Inside(t, "bin") };
            var installDir = SoftwareRegKeyScanner.TestValueForMatches(t, "InstallDir", name => name == null ? null : values.GetValueOrDefault(name));
            var defaultValue = SoftwareRegKeyScanner.TestValueForMatches(t, "Other", name => name == null ? Inside(t, "x.exe") : null);
            Assert.AreEqual(installDir, defaultValue);
            return installDir ? 1 : 0;
        });

        [TestMethod]
        public void SoftwareRegKey_WideBaseDoesNotMatchEveryKey()
        {
            var wide = None();

            Assert.IsFalse(SoftwareRegKeyScanner.TestValueForMatches(wide, "Path", name => Path.Combine(ProgramFiles, "Vendor", "x.exe")));
            Assert.IsFalse(SoftwareRegKeyScanner.TestValueForMatches(wide, "Whatever", name => name == null ? Path.Combine(ProgramFiles, "Vendor") : null));
        }

        [TestMethod]
        public void Shortcut_OnlyStrongLocationMatches() => AssertOnlyStrongMatches(t =>
        {
            var scanner = new ShortcutJunk();
            scanner.SetupWithShortcuts(new List<ApplicationUninstallerEntry> { t }, [
                new KeyValuePair<string, string>(@"Q:\Menu\Example Application.lnk", Inside(t, "x.exe")),
                new KeyValuePair<string, string>(@"Q:\Menu\Other.lnk", @"Q:\Unrelated\y.exe")]);
            return scanner.FindJunk(t).Count();
        });

        [TestMethod]
        public void Shortcut_SiblingFolderWithSamePrefixDoesNotMatch()
        {
            var t = Strong();
            var scanner = new ShortcutJunk();
            scanner.SetupWithShortcuts(new List<ApplicationUninstallerEntry> { t }, [
                new KeyValuePair<string, string>(@"Q:\Menu\Example Application.lnk", t.InstallLocation + "2\\x.exe")]);

            Assert.AreEqual(0, scanner.FindJunk(t).Count());
        }

        [TestMethod]
        public void MatchesInstallFolderName_LocationWithoutTrust_ReturnsFalse()
        {
            var entry = Entry(Path.Combine(@"E:\", "Some Container"));
            entry.DisplayName = "Some Container";
            Assert.IsTrue(ConfidenceGenerators.MatchesInstallFolderName(entry, "Some Container"));

            var container = Entry(@"E:\Suite Folder");
            container.DisplayName = "Suite Folder";
            var other1 = Entry(@"E:\Suite Folder\A");
            var other2 = Entry(@"E:\Suite Folder\B");
            var all = new List<ApplicationUninstallerEntry> { container, other1, other2 };
            InstallLocationTrustClassifier.Prepare(all, all);

            Assert.IsFalse(ConfidenceGenerators.MatchesInstallFolderName(container, "Suite Folder"));
        }

        [TestMethod]
        public void ContainerOfOtherApplications_IsNotOfferedByAnyScanner()
        {
            var root = Path.Combine(Path.GetTempPath(), "BcuTrust-" + Guid.NewGuid().ToString("N"));
            try
            {
                var suite = Path.Combine(root, "Suite");
                Directory.CreateDirectory(Path.Combine(suite, "A"));
                Directory.CreateDirectory(Path.Combine(suite, "B"));
                var container = Entry(suite);
                var a = Entry(Path.Combine(suite, "A"));
                var b = Entry(Path.Combine(suite, "B"));
                var all = new List<ApplicationUninstallerEntry> { container, a, b };
                InstallLocationTrustClassifier.Prepare(all, all);

                var scanner = new InstallLocationScanner();
                scanner.Setup(all);

                Assert.AreEqual(0, scanner.FindJunk(container).Count());
                Assert.AreEqual(1, scanner.FindJunk(a).Count());
                Assert.AreEqual(0, new AppCompatFlagScanner().FindMatchingValues(container, "KEY", [Path.Combine(suite, "A", "x.exe")]).Count());
                Assert.AreEqual(0, new FirewallRuleScanner().FindMatchingRules(container, [new KeyValuePair<string, string>("a", $"v2.30|App={Path.Combine(suite, "A", "x.exe")}|")]).Count());
                Assert.AreEqual(0, ComScanner.SelectEntries(container, [new ComScanner.ComEntry("{1}") { FullFilename = Path.Combine(suite, "A", "s.dll") }], _ => false).Count());
                Assert.IsFalse(SoftwareRegKeyScanner.TestValueForMatches(container, "InstallDir", _ => Path.Combine(suite, "A")));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void DebugTracing_OnlyStrongLocationScans()
        {
            // A weak or untrusted location returns before the registry is touched
            foreach (var target in new[] { Weak(), None() })
            {
                target.SortedExecutables = [Inside(target, "x.exe")];
                Assert.AreEqual(0, new DebugTracingScanner().FindJunk(target).Count());
            }
        }

        private static IEnumerable<IJunkResult> ScanFolder(ApplicationUninstallerEntry target)
        {
            var scanner = new InstallLocationScanner();
            scanner.Setup(new List<ApplicationUninstallerEntry> { target });
            return scanner.FindJunk(target).ToList();
        }

        [TestMethod]
        public void InstallLocationScanner_WeakLocation_HasExplicitConnectionOnlyWithEvidence()
        {
            var root = Path.Combine(Path.GetTempPath(), "BcuTrust-" + Guid.NewGuid().ToString("N"));
            try
            {
                var folder = Path.Combine(root, "Games");
                Directory.CreateDirectory(folder);

                var weak = new ApplicationUninstallerEntry { InstallLocation = folder, DisplayName = "Unrelated Product" };
                Assert.AreEqual(InstallLocationTrust.Weak, weak.GetInstallLocationTrust());
                var result = ScanFolder(weak).Single();
                Assert.IsFalse(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));

                // The temporary folder has a shared name in its path ("Temp"), so even evidence of ownership does not connect the folder
                var withUninstaller = new ApplicationUninstallerEntry { InstallLocation = folder, DisplayName = "Unrelated Product" };
                withUninstaller.UninstallString = "\"" + Path.Combine(folder, "bin", "unins000.exe") + "\"";
                Assert.AreEqual(InstallLocationTrust.Weak, withUninstaller.GetInstallLocationTrust());
                Assert.IsFalse(ScanFolder(withUninstaller).Single().Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));

                var named = new ApplicationUninstallerEntry { InstallLocation = folder, DisplayName = "Games Collection" };
                Assert.IsFalse(ScanFolder(named).Single().Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void InstallLocationScanner_ProgramFilesRoot_IsNotOffered()
        {
            var scanner = new InstallLocationScanner();
            var target = None();
            scanner.Setup(new List<ApplicationUninstallerEntry> { target });

            Assert.AreEqual(0, scanner.FindJunk(target).Count());
        }
    }
}
