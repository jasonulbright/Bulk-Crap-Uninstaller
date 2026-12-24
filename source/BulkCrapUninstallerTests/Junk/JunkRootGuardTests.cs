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

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// Drive roots and the folders that hold applications are never offered. Only temporary folders and fixed values are used.
    /// </summary>
    [TestClass]
    public class JunkRootGuardTests
    {
        private static readonly ApplicationUninstallerEntry App = new() { DisplayName = "Example Application" };

        private static readonly InstallLocationTrustEnvironment Env = new()
        {
            ProgramRoots = [@"C:\Program Files", @"C:\Program Files (x86)", @"C:\Users\bob\AppData\Local\Programs"],
            ForbiddenFolders = [@"C:\ProgramData", @"C:\Users", @"C:\Users\bob", @"C:\Users\bob\Documents"],
            ForbiddenTrees = [@"C:\Windows"]
        };

        private static IEnumerable<IJunkResult> Clean(params string[] folders) =>
            JunkManager.CleanUpResults(folders.Select(x => (IJunkResult)new FileSystemJunk(new DirectoryInfo(x), App, null)).ToList(), _ => 0, Env);

        [TestMethod]
        [DataRow(@"C:\")]
        [DataRow(@"D:\")]
        [DataRow(@"C:\Program Files")]
        [DataRow(@"C:\Program Files (x86)\")]
        [DataRow(@"C:\ProgramData")]
        [DataRow(@"C:\Users")]
        [DataRow(@"C:\Users\bob")]
        [DataRow(@"C:\Users\bob\AppData")]
        [DataRow(@"C:\Users\bob\AppData\Local")]
        [DataRow(@"C:\Users\bob\AppData\Local\Programs")]
        [DataRow(@"C:\Windows")]
        [DataRow(@"\\server\share")]
        public void CleanUpResults_DoesNotOfferProtectedFolders(string folder)
        {
            Assert.AreEqual(0, Clean(folder).Count(), folder);
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\Example Application")]
        [DataRow(@"C:\ProgramData\Example Application")]
        [DataRow(@"C:\Users\bob\AppData\Local\Example Application")]
        [DataRow(@"D:\Games\Example Application")]
        [DataRow(@"D:\Example Application")]
        public void CleanUpResults_OffersFoldersOfApplications(string folder)
        {
            Assert.AreEqual(1, Clean(folder).Count(), folder);
        }

        [TestMethod]
        public void CleanUpResults_DriveRootDoesNotHideOtherResults()
        {
            Assert.AreEqual(1, Clean(@"C:\", @"D:\Games\Example Application").Count());
        }

        private string _dir;

        [TestInitialize]
        public void CreateDir()
        {
            _dir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TestCleanup]
        public void DeleteDir()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private List<IJunkResult> Scan(string installLocation, params ApplicationUninstallerEntry[] others)
        {
            var uninstaller = Path.Combine(_dir, "setup.exe");
            File.WriteAllText(uninstaller, "x");
            var entry = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Application",
                InstallLocation = installLocation,
                UninstallerFullFilename = uninstaller,
                UninstallerKind = UninstallerType.InstallShield
            };
            var scanner = new SpecificUninstallerKindScanner();
            scanner.Setup(new[] { entry }.Concat(others).ToList());
            return scanner.FindJunk(entry).ToList();
        }

        [TestMethod]
        public void InstallShieldFolder_WithoutInstallLocation_IsNotConnectedToTheApplication()
        {
            var result = Scan(string.Empty).Single();

            Assert.AreEqual(_dir, ((FileSystemJunk)result).Path.FullName);
            Assert.IsFalse(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
            Assert.IsTrue(result.Confidence.GetConfidence() < ConfidenceLevel.Good);
        }

        [TestMethod]
        public void InstallShieldFolder_OfUntrustedInstallLocation_IsNotConnectedToTheApplication()
        {
            var result = Scan(_dir).Single();

            Assert.IsTrue(result.Confidence.GetConfidence() < ConfidenceLevel.Good);
        }

        [TestMethod]
        public void InstallShieldFolder_UsedByAnotherApplication_IsPenalized()
        {
            var other = new ApplicationUninstallerEntry { DisplayName = "Other", InstallLocation = Path.Combine(_dir, "Other") };

            var result = Scan(string.Empty, other).Single();

            Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.DirectoryStillUsed));
            Assert.AreEqual(ConfidenceLevel.Bad, result.Confidence.GetConfidence());
        }

        [TestMethod]
        public void FolderBelongsToApplication_NeedsStrongTrustAndAFolderInsideTheInstallLocation()
        {
            Assert.IsTrue(SpecificUninstallerKindScanner.FolderBelongsToApplication(InstallLocationTrust.Strong, @"C:\Program Files\Contoso", @"C:\Program Files\Contoso"));
            Assert.IsTrue(SpecificUninstallerKindScanner.FolderBelongsToApplication(InstallLocationTrust.Strong, @"C:\Program Files\Contoso", @"C:\Program Files\Contoso\Setup"));
            Assert.IsFalse(SpecificUninstallerKindScanner.FolderBelongsToApplication(InstallLocationTrust.Strong, @"C:\Program Files\Contoso", @"C:\Program Files"));
            Assert.IsFalse(SpecificUninstallerKindScanner.FolderBelongsToApplication(InstallLocationTrust.Strong, @"C:\Program Files\Contoso", @"C:\Program Files\Contoso2"));
            Assert.IsFalse(SpecificUninstallerKindScanner.FolderBelongsToApplication(InstallLocationTrust.Weak, @"D:\Stuff", @"D:\Stuff"));
            Assert.IsFalse(SpecificUninstallerKindScanner.FolderBelongsToApplication(InstallLocationTrust.None, @"C:\", @"C:\"));
        }
    }
}
