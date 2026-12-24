using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests.Factory
{
    [TestClass]
    public class DirectoryFactoryExcludeTests
    {
        private string _tempDir;
        private string[] _excludedBefore;
        private bool _autoDetectBefore;

        [TestInitialize]
        public void CreateTempDir()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);

            _excludedBefore = UninstallToolsGlobalConfig.ExcludedScanDirectories;
            _autoDetectBefore = UninstallToolsGlobalConfig.AutoDetectCustomProgramFiles;
            UninstallToolsGlobalConfig.AutoDetectCustomProgramFiles = false;
        }

        [TestCleanup]
        public void DeleteTempDir()
        {
            UninstallToolsGlobalConfig.ExcludedScanDirectories = _excludedBefore;
            UninstallToolsGlobalConfig.AutoDetectCustomProgramFiles = _autoDetectBefore;

            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        private string CreateDir(params string[] parts)
        {
            var path = Path.Combine(new[] { _tempDir }.Concat(parts).ToArray());
            Directory.CreateDirectory(path);
            return path;
        }

        private static void CreateExecutable(string directory, string name)
        {
            File.WriteAllBytes(Path.Combine(directory, name), [0x4D, 0x5A]);
        }

        // The method is private, so it is reached by reflection. A rename fails the lookup assertion.
        private static List<string> GetDirectoriesToScan(params string[] programFilesDirectories)
        {
            var method = typeof(DirectoryFactory).GetMethod("GetDirectoriesToScan", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);

            var result = (IEnumerable<DirectoryInfo>)method.Invoke(null,
            [
                new List<ApplicationUninstallerEntry>(),
                programFilesDirectories.Select(x => new DirectoryInfo(x)).ToList(),
                new List<string>()
            ]);
            return result.Select(x => x.FullName).ToList();
        }

        [TestMethod]
        public void IsExcludedFromScan_NoExclusions_ReturnsFalse()
        {
            UninstallToolsGlobalConfig.ExcludedScanDirectories = null;
            Assert.IsFalse(UninstallToolsGlobalConfig.IsExcludedFromScan(_tempDir));

            UninstallToolsGlobalConfig.ExcludedScanDirectories = [];
            Assert.IsFalse(UninstallToolsGlobalConfig.IsExcludedFromScan(_tempDir));

            UninstallToolsGlobalConfig.ExcludedScanDirectories = ["", "  ", null];
            Assert.IsFalse(UninstallToolsGlobalConfig.IsExcludedFromScan(_tempDir));
        }

        [TestMethod]
        public void IsExcludedFromScan_MatchesFolderAndSubfoldersByWholeSegments()
        {
            var music = Path.Combine(_tempDir, "Music");
            UninstallToolsGlobalConfig.ExcludedScanDirectories = [music.ToUpperInvariant() + "\\"];

            Assert.IsTrue(UninstallToolsGlobalConfig.IsExcludedFromScan(music));
            Assert.IsTrue(UninstallToolsGlobalConfig.IsExcludedFromScan(Path.Combine(music, "Albums", "One")));
            Assert.IsFalse(UninstallToolsGlobalConfig.IsExcludedFromScan(music + "Tools"));
            Assert.IsFalse(UninstallToolsGlobalConfig.IsExcludedFromScan(_tempDir));
            Assert.IsFalse(UninstallToolsGlobalConfig.IsExcludedFromScan(null));
        }

        [TestMethod]
        public void GetDirectoriesToScan_ExcludedSubfolder_IsNotReturned()
        {
            var programs = CreateDir("Programs");
            var app = CreateDir("Programs", "App");
            var music = CreateDir("Programs", "Music");
            var musicTools = CreateDir("Programs", "MusicTools");

            CollectionAssert.AreEquivalent(new[] { app, music, musicTools }, GetDirectoriesToScan(programs));

            UninstallToolsGlobalConfig.ExcludedScanDirectories = [music];

            CollectionAssert.AreEquivalent(new[] { app, musicTools }, GetDirectoriesToScan(programs));
        }

        [TestMethod]
        public void GetDirectoriesToScan_ExcludedProgramFolder_IsNotRead()
        {
            var programs = CreateDir("Programs");
            CreateDir("Programs", "App");
            var other = CreateDir("Other");
            var otherApp = CreateDir("Other", "App");

            UninstallToolsGlobalConfig.ExcludedScanDirectories = [programs];

            CollectionAssert.AreEquivalent(new[] { otherApp }, GetDirectoriesToScan(programs, other));
        }

        [TestMethod]
        public void TryCreateFromDirectory_ExcludedSubfolder_IsNotListed()
        {
            var suite = CreateDir("Suite");
            CreateExecutable(CreateDir("Suite", "FirstTool"), "one.exe");
            var secondTool = CreateDir("Suite", "SecondTool");
            CreateExecutable(secondTool, "two.exe");

            var all = DirectoryFactory.TryCreateFromDirectory(new DirectoryInfo(suite), new List<string>()).ToList();
            Assert.HasCount(2, all);

            UninstallToolsGlobalConfig.ExcludedScanDirectories = [secondTool];

            var result = DirectoryFactory.TryCreateFromDirectory(new DirectoryInfo(suite), new List<string>()).ToList();
            Assert.HasCount(1, result);
            StringAssert.EndsWith(result[0].InstallLocation.TrimEnd('\\'), "FirstTool");
        }

        [TestMethod]
        public void TryCreateFromDirectory_RequestedFolderIsExcluded_IsStillRead()
        {
            var app = CreateDir("App");
            CreateExecutable(app, "app.exe");
            UninstallToolsGlobalConfig.ExcludedScanDirectories = [app];

            Assert.HasCount(1, DirectoryFactory.TryCreateFromDirectory(new DirectoryInfo(app), new List<string>()).ToList());
        }
    }
}
