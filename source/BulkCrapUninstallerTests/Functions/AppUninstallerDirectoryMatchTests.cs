using System;
using System.IO;
using System.Linq;
using BulkCrapUninstaller.Functions;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class AppUninstallerDirectoryMatchTests
    {
        private string _root;

        // The folders are real and empty: a folder that does not exist counts as a system folder.
        [TestInitialize]
        public void CreateFixture()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "backlog2", "dirmatch-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void RemoveFixture()
        {
            try { Directory.Delete(_root, true); }
            catch (IOException) { }
        }

        private string Dir(string relative)
        {
            var path = Path.Combine(_root, relative);
            Directory.CreateDirectory(path);
            return path;
        }

        private static ApplicationUninstallerEntry Entry(string name, string installLocation)
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name, InstallLocation = installLocation };
        }

        private static string[] Find(string directory, params ApplicationUninstallerEntry[] entries)
        {
            return AppUninstaller.FindEntriesForDirectory(entries, directory).Select(x => x.DisplayName).ToArray();
        }

        [TestMethod]
        public void ExactInstallLocation_Matches()
        {
            CollectionAssert.AreEqual(new[] { "App" },
                Find(Dir("App"), Entry("App", Dir("App") + @"\"), Entry("Other", Dir("Other"))));
        }

        [TestMethod]
        public void InstallLocationsBelowTheDirectory_AllMatch()
        {
            CollectionAssert.AreEquivalent(new[] { "One", "Two" },
                Find(Dir("Vendor"), Entry("One", Dir(@"Vendor\One")), Entry("Two", Dir(@"Vendor\Two")), Entry("Other", Dir("Other"))));
        }

        [TestMethod]
        public void DirectoryWithTheSameNamePrefix_DoesNotMatch()
        {
            Assert.AreEqual(0, Find(Dir("App"), Entry("App2", Dir("App2")), Entry("AppData", Dir(@"App Data\x"))).Length);
        }

        [TestMethod]
        public void SubfolderOfAnApplication_MatchesThatApplication()
        {
            CollectionAssert.AreEqual(new[] { "OBS Studio" },
                Find(Dir(@"obs-studio\bin\64bit"), Entry("OBS Studio", Dir("obs-studio")), Entry("Other", Dir("Other"))));
        }

        [TestMethod]
        public void SubfolderOfNestedApplications_MatchesTheInnerOne()
        {
            CollectionAssert.AreEqual(new[] { "Plugin" },
                Find(Dir(@"Host\Plugin\bin"), Entry("Host", Dir("Host")), Entry("Plugin", Dir(@"Host\Plugin"))));
        }

        [TestMethod]
        public void ApplicationsInTheDirectory_WinOverAContainingApplication()
        {
            CollectionAssert.AreEqual(new[] { "Plugin" },
                Find(Dir(@"Host\Plugin"), Entry("Host", Dir("Host")), Entry("Plugin", Dir(@"Host\Plugin"))));
        }

        [TestMethod]
        public void VendorFolderThatHoldsOtherApplications_NeverContainsADirectory()
        {
            Assert.AreEqual(0, Find(Dir(@"Vendor\Unlisted Tool\bin"),
                Entry("Vendor Suite", Dir("Vendor")), Entry("Vendor Editor", Dir(@"Vendor\Editor"))).Length);
        }

        [TestMethod]
        public void DriveRootAsInstallLocation_NeverContainsADirectory()
        {
            var root = Path.GetPathRoot(_root);

            Assert.AreEqual(0, Find(Dir(@"App\bin"), Entry("Root", root), Entry("Bare", root.TrimEnd(Path.DirectorySeparatorChar))).Length);
        }

        [TestMethod]
        public void ProgramFilesAsInstallLocation_NeverContainsADirectory()
        {
            var programFiles = UninstallToolsGlobalConfig.GetAllProgramFiles().First();

            Assert.AreEqual(0, Find(Path.Combine(programFiles, "Some App", "bin"), Entry("Broad", programFiles)).Length);
        }

        [TestMethod]
        public void SystemFolderAsInstallLocation_NeverContainsADirectory()
        {
            var system32 = Environment.SystemDirectory;
            var windows = Path.GetDirectoryName(system32);

            Assert.AreEqual(0, Find(Path.Combine(system32, "drivers"), Entry("In System32", system32), Entry("In Windows", windows)).Length);
        }

        [TestMethod]
        public void SharedDataFolderAsInstallLocation_NeverContainsADirectory()
        {
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            foreach (var shared in new[] { programData, appData, localAppData, profile })
                Assert.AreEqual(0, Find(Path.Combine(shared, "Some Vendor", "Some App"), Entry("Broad", shared)).Length, shared);
        }

        [TestMethod]
        public void InstallLocationThatDoesNotExist_NeverContainsADirectory()
        {
            Assert.AreEqual(0, Find(Path.Combine(_root, "Gone", "bin"), Entry("Gone", Path.Combine(_root, "Gone"))).Length);
        }

        [TestMethod]
        public void DriveRootAsDirectory_MatchesNothing()
        {
            Assert.AreEqual(0, Find(Path.GetPathRoot(_root), Entry("App", Dir("App"))).Length);
        }

        [TestMethod]
        public void EmptyOrRelativeInstallLocation_IsIgnored()
        {
            Assert.AreEqual(0, Find(Dir("App2"), Entry("Empty", ""), Entry("Null", null), Entry("Relative", "App")).Length);
        }
    }
}
