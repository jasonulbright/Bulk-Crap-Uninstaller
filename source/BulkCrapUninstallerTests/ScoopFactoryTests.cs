using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ScoopFactoryTests
    {
        private string _root;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "factories", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        private string MakeApp(string name, string installJson, string manifestJson)
        {
            var appDir = Path.Combine(_root, "apps", name);
            var current = Path.Combine(appDir, "current");
            Directory.CreateDirectory(current);
            File.WriteAllText(Path.Combine(current, "install.json"), installJson);
            File.WriteAllText(Path.Combine(current, "manifest.json"), manifestJson);
            File.WriteAllBytes(Path.Combine(current, "app.exe"), new byte[10 * 1024]);
            return appDir;
        }

        [TestMethod]
        public void AddInstallDirectoryInformation_UsesTopLevelBinWhenArchitectureIsMissingFromManifest()
        {
            // The manifest only defines arm64 while install.json records 64bit
            var appDir = MakeApp("flutter",
                "{\"bucket\":\"extras\",\"architecture\":\"64bit\"}",
                "{\"homepage\":\"https://example.test\",\"bin\":\"app.exe\",\"architecture\":{\"arm64\":{\"bin\":\"other.exe\"}}}");
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "flutter" };

            ScoopFactory.AddInstallDirectoryInformation(entry, appDir, new AppExecutablesSearcher());

            Assert.AreEqual("https://example.test", entry.AboutUrl);
            CollectionAssert.AreEqual(new[] { Path.Combine(appDir, "current", "app.exe") }, entry.GetSortedExecutables().ToArray());
        }

        [TestMethod]
        public void AddInstallDirectoryInformation_UsesArchitectureSectionWhenPresent()
        {
            var appDir = MakeApp("tool",
                "{\"architecture\":\"64bit\"}",
                "{\"bin\":\"missing.exe\",\"architecture\":{\"64bit\":{\"bin\":\"app.exe\"}}}");
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "tool" };

            ScoopFactory.AddInstallDirectoryInformation(entry, appDir, new AppExecutablesSearcher());

            CollectionAssert.AreEqual(new[] { Path.Combine(appDir, "current", "app.exe") }, entry.GetSortedExecutables().ToArray());
        }

        [TestMethod]
        public void AddInstallDirectoryInformation_SizeCountsOnlyCurrentVersion()
        {
            var appDir = MakeApp("ffmpeg", "{\"architecture\":\"64bit\"}", "{\"bin\":\"app.exe\"}");
            var oldVersion = Path.Combine(appDir, "1.0");
            Directory.CreateDirectory(oldVersion);
            File.WriteAllBytes(Path.Combine(oldVersion, "big.bin"), new byte[500 * 1024]);
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "ffmpeg" };

            ScoopFactory.AddInstallDirectoryInformation(entry, appDir, new AppExecutablesSearcher());

            // app.exe (10 KB) plus the two json files, nowhere near the 500 KB old version
            var kb = entry.EstimatedSize.GetKbSize();
            Assert.IsTrue(kb >= 10 && kb < 100, "Size was " + kb + " KB");
            Assert.AreEqual(appDir, entry.InstallLocation);
        }

        [TestMethod]
        public void AddInstallDirectoryInformation_SizeFollowsCurrentJunction()
        {
            // Scoop makes "current" a junction to the active version directory
            var appDir = Path.Combine(_root, "apps", "junctioned");
            var active = Path.Combine(appDir, "2.0");
            var old = Path.Combine(appDir, "1.0");
            Directory.CreateDirectory(active);
            Directory.CreateDirectory(old);
            File.WriteAllText(Path.Combine(active, "install.json"), "{\"architecture\":\"64bit\"}");
            File.WriteAllText(Path.Combine(active, "manifest.json"), "{}");
            File.WriteAllBytes(Path.Combine(active, "app.exe"), new byte[20 * 1024]);
            File.WriteAllBytes(Path.Combine(old, "big.bin"), new byte[500 * 1024]);
            var current = Path.Combine(appDir, "current");
            var mklink = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{current}\" \"{active}\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true });
            mklink.WaitForExit();
            Assert.AreEqual(0, mklink.ExitCode);
            try
            {
                var entry = new ApplicationUninstallerEntry { RawDisplayName = "junctioned" };

                ScoopFactory.AddInstallDirectoryInformation(entry, appDir, new AppExecutablesSearcher());

                var kb = entry.EstimatedSize.GetKbSize();
                Assert.IsTrue(kb >= 20 && kb < 100, "Size was " + kb + " KB");
            }
            finally
            {
                // Removes the junction only, not its target
                Directory.Delete(current, false);
            }
        }

        [TestMethod]
        [DataRow("app", false, "uninstall app")]
        [DataRow("app", true, "uninstall app --global")]
        public void GetUninstallArguments_DoesNotPurgePersistedData(string name, bool isGlobal, string expected)
        {
            Assert.AreEqual(expected, ScoopFactory.GetUninstallArguments(name, isGlobal));
        }

        [TestMethod]
        public void AddInstallDirectoryInformation_AddsExistingPersistDirectoryAsJunk()
        {
            var appDir = MakeApp("withdata", "{\"architecture\":\"64bit\"}", "{\"bin\":\"app.exe\"}");
            var persist = Path.Combine(_root, "persist", "withdata");
            Directory.CreateDirectory(persist);
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "withdata" };

            ScoopFactory.AddInstallDirectoryInformation(entry, appDir, new AppExecutablesSearcher());

            var junk = entry.AdditionalJunk.OfType<UninstallTools.Junk.Containers.FileSystemJunk>().Single();
            Assert.AreEqual(persist, junk.Path.FullName);
        }

        [TestMethod]
        public void AddInstallDirectoryInformation_PersistJunkIsNotPreselected()
        {
            var appDir = MakeApp("keepdata", "{\"architecture\":\"64bit\"}", "{\"bin\":\"app.exe\"}");
            Directory.CreateDirectory(Path.Combine(_root, "persist", "keepdata"));
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "keepdata" };

            ScoopFactory.AddInstallDirectoryInformation(entry, appDir, new AppExecutablesSearcher());

            var junk = entry.AdditionalJunk.Single();
            Assert.IsTrue(junk.Confidence.GetConfidence() < UninstallTools.Junk.Confidence.ConfidenceLevel.Good);
            Assert.IsTrue(junk.Confidence.GetRawConfidence() <= 0);
        }

        [TestMethod]
        public void AddInstallDirectoryInformation_AddsNoJunkWithoutPersistDirectory()
        {
            var appDir = MakeApp("nodata", "{\"architecture\":\"64bit\"}", "{\"bin\":\"app.exe\"}");
            var entry = new ApplicationUninstallerEntry { RawDisplayName = "nodata" };

            ScoopFactory.AddInstallDirectoryInformation(entry, appDir, new AppExecutablesSearcher());

            Assert.AreEqual(0, entry.AdditionalJunk.Count);
        }

        [TestMethod]
        public void ExtractJsonObject_IgnoresTrailingTextContainingBraces()
        {
            const string json = "{\r\n  \"apps\": [\r\n    { \"name\": \"a\" }\r\n  ]\r\n}";
            var output = "WARN first\r\n" + json + "\r\nWARN {bucket} is outdated }\r\n";

            var extracted = ScoopFactory.ExtractJsonObject(output);

            Assert.AreEqual(json, extracted);
        }

        [TestMethod]
        public void ExtractJsonObject_RemovesTextBeforeAndAfterTheObject()
        {
            const string json = "{\r\n  \"apps\": [\r\n    { \"name\": \"a\", \"version\": \"1\" }\r\n  ]\r\n}";
            var output = "WARN  Something changed\r\nGet-Thing: x\r\n" + json + "\r\nDone\r\n";

            var extracted = ScoopFactory.ExtractJsonObject(output);

            Assert.AreEqual(json, extracted);
            using var doc = JsonDocument.Parse(extracted);
            Assert.AreEqual(1, doc.RootElement.GetProperty("apps").GetArrayLength());
        }

        [TestMethod]
        public void ExtractJsonObject_LeavesOutputWithoutJsonUnchanged()
        {
            const string text = "app1 (v:1.0) [main]\r\napp2 (v:2.0) *global* [extras]";

            Assert.AreEqual(text, ScoopFactory.ExtractJsonObject(text));
            Assert.IsNull(ScoopFactory.ExtractJsonObject(null));
        }
    }
}
