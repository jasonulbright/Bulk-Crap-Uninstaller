using System.Linq;
using BulkCrapUninstaller.Functions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests.Functions
{
    [TestClass]
    public class AppUninstallerDirectoryMatchTests
    {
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
                Find(@"D:\Apps\App", Entry("App", @"D:\Apps\App\"), Entry("Other", @"D:\Apps\Other")));
        }

        [TestMethod]
        public void InstallLocationsBelowTheDirectory_AllMatch()
        {
            CollectionAssert.AreEquivalent(new[] { "One", "Two" },
                Find(@"D:\Apps\Vendor", Entry("One", @"D:\Apps\Vendor\One"), Entry("Two", @"D:\Apps\Vendor\Two"),
                    Entry("Other", @"D:\Apps\Other")));
        }

        [TestMethod]
        public void DirectoryWithTheSameNamePrefix_DoesNotMatch()
        {
            Assert.AreEqual(0, Find(@"D:\Apps\App", Entry("App2", @"D:\Apps\App2"), Entry("AppData", @"D:\Apps\App Data\x")).Length);
        }

        [TestMethod]
        public void SubfolderOfAnApplication_MatchesThatApplication()
        {
            CollectionAssert.AreEqual(new[] { "OBS Studio" },
                Find(@"D:\Apps\obs-studio\bin\64bit", Entry("OBS Studio", @"D:\Apps\obs-studio"), Entry("Other", @"D:\Apps\Other")));
        }

        [TestMethod]
        public void SubfolderOfNestedApplications_MatchesTheClosestOne()
        {
            CollectionAssert.AreEqual(new[] { "Plugin" },
                Find(@"D:\Apps\Host\Plugin\bin", Entry("Host", @"D:\Apps\Host"), Entry("Plugin", @"D:\Apps\Host\Plugin")));
        }

        [TestMethod]
        public void ApplicationsInTheDirectory_WinOverAContainingApplication()
        {
            CollectionAssert.AreEqual(new[] { "Plugin" },
                Find(@"D:\Apps\Host\Plugin", Entry("Host", @"D:\Apps\Host"), Entry("Plugin", @"D:\Apps\Host\Plugin")));
        }

        [TestMethod]
        public void DriveRootAsInstallLocation_NeverContainsADirectory()
        {
            Assert.AreEqual(0, Find(@"D:\Apps\App\bin", Entry("Root", @"D:\"), Entry("Bare", "D:")).Length);
        }

        [TestMethod]
        public void ProgramFilesAsInstallLocation_NeverContainsADirectory()
        {
            var programFiles = UninstallToolsGlobalConfig.GetAllProgramFiles().First();

            Assert.AreEqual(0, Find(System.IO.Path.Combine(programFiles, "Some App", "bin"), Entry("Broad", programFiles)).Length);
        }

        [TestMethod]
        public void DriveRootAsDirectory_MatchesNothing()
        {
            Assert.AreEqual(0, Find(@"D:\", Entry("App", @"D:\Apps\App")).Length);
        }

        [TestMethod]
        public void EmptyOrRelativeInstallLocation_IsIgnored()
        {
            Assert.AreEqual(0, Find(@"D:\Apps\App", Entry("Empty", ""), Entry("Null", null), Entry("Relative", "App")).Length);
        }
    }
}
