using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.Factory
{
    [TestClass]
    public class DirectoryFactoryContainerTests
    {
        private string _tempDir;

        [TestInitialize]
        public void CreateTempDir()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "repro", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TestCleanup]
        public void DeleteTempDir()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        private string CreateApplication(string container, string folderName, string executableName)
        {
            var path = Path.Combine(container, folderName);
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, executableName), [0x4D, 0x5A]);
            return path;
        }

        private static List<string> GetInstallLocations(string directory)
        {
            return DirectoryFactory.TryCreateFromDirectory(new DirectoryInfo(directory), new List<string>())
                .Select(x => x.InstallLocation).ToList();
        }

        private static void AssertSamePaths(IEnumerable<string> expected, ICollection<string> actual)
        {
            var expectedList = expected.ToList();
            Assert.HasCount(expectedList.Count, actual, string.Join(" | ", actual));
            foreach (var path in expectedList)
                Assert.IsTrue(actual.Any(x => PathTools.PathsEqual(x, path)), path + " is missing from: " + string.Join(" | ", actual));
        }

        [TestMethod]
        public void TryCreateFromDirectory_FolderOfPortableApplications_GivesOneEntryForEachApplication()
        {
            // "WinMd5SumPortable" starts with "win", a name of a folder for binaries
            var container = Path.Combine(_tempDir, "PortableApps");
            var md5 = CreateApplication(container, "WinMd5SumPortable", "winMd5SumPortable.exe");
            var zip = CreateApplication(container, "7-ZipPortable", "7-ZipPortable.exe");
            var browser = CreateApplication(container, "FirefoxPortable", "FirefoxPortable.exe");
            Directory.CreateDirectory(Path.Combine(container, "Documents"));
            File.WriteAllText(Path.Combine(container, "Documents", "notes.txt"), "user data");

            var locations = GetInstallLocations(container);

            Assert.IsFalse(locations.Any(x => PathTools.PathsEqual(x, container)), "The folder of all applications is listed as one application.");
            AssertSamePaths(new[] { md5, zip, browser }, locations);
        }

        [TestMethod]
        public void TryCreateFromDirectory_TwoApplicationsWithBinaryLikeNames_GivesTwoEntries()
        {
            var container = Path.Combine(_tempDir, "Tools");
            var merge = CreateApplication(container, "WinMergePortable", "WinMergePortable.exe");
            var client = CreateApplication(container, "ClientForMail", "mail.exe");

            AssertSamePaths(new[] { merge, client }, GetInstallLocations(container));
        }

        [TestMethod]
        [DataRow("bin")]
        [DataRow("x64")]
        [DataRow("win32")]
        [DataRow("app-1.2.3")]
        [DataRow("bin_release")]
        [DataRow("Programs")]
        public void TryCreateFromDirectory_BinaryFolderNextToFolderWithExecutables_StaysOneApplication(string binaryFolderName)
        {
            var application = Path.Combine(_tempDir, "Contoso Editor");
            CreateApplication(application, binaryFolderName, "editor.exe");
            CreateApplication(application, "Plugins", "pluginhost.exe");

            AssertSamePaths(new[] { application }, GetInstallLocations(application));
        }

        [TestMethod]
        public void TryCreateFromDirectory_SingleFolderWithBinaryLikeName_StaysOneApplication()
        {
            var application = Path.Combine(_tempDir, "Contoso Editor");
            CreateApplication(application, "WinEditor", "editor.exe");
            Directory.CreateDirectory(Path.Combine(application, "Data"));

            AssertSamePaths(new[] { application }, GetInstallLocations(application));
        }

        [TestMethod]
        public void TryCreateFromDirectory_ExecutableNextToFoldersWithBinaryLikeNames_StaysOneApplication()
        {
            var application = Path.Combine(_tempDir, "Contoso Suite");
            Directory.CreateDirectory(application);
            File.WriteAllBytes(Path.Combine(application, "suite.exe"), [0x4D, 0x5A]);
            CreateApplication(application, "WinMergePortable", "WinMergePortable.exe");
            CreateApplication(application, "Reports", "reports.exe");

            AssertSamePaths(new[] { application }, GetInstallLocations(application));
        }

        [TestMethod]
        public void TryCreateFromDirectory_FolderOfApplicationsAtTheDeepestLevel_GivesOneEntryForEachApplication()
        {
            // Level 0 is the scanned folder, so the folder of the applications is at level 2
            var container = Path.Combine(_tempDir, "Scanned", "Vendor", "PortableApps");
            var md5 = CreateApplication(container, "WinMd5SumPortable", "winMd5SumPortable.exe");
            var merge = CreateApplication(container, "WinMergePortable", "WinMergePortable.exe");
            var zip = CreateApplication(container, "7-ZipPortable", "7-ZipPortable.exe");
            // One level below the applications is still not read
            CreateApplication(Path.Combine(zip, "Extras"), "Deep", "deep.exe");

            AssertSamePaths(new[] { md5, merge, zip }, GetInstallLocations(Path.Combine(_tempDir, "Scanned")));
        }

        [TestMethod]
        public void TryCreateFromDirectory_SingleApplicationBelowTheDeepestLevel_IsStillNotRead()
        {
            var scanned = Path.Combine(_tempDir, "Scanned");
            CreateApplication(Path.Combine(scanned, "Vendor", "Group", "Empty"), "Editor", "editor.exe");

            Assert.IsEmpty(GetInstallLocations(scanned));
        }
    }
}
