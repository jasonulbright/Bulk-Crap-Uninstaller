using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The scan runs over a temporary folder that stands in for Program Files.
    /// </summary>
    [TestClass]
    public class ProgramFilesOrphansTests
    {
        private string _root;

        [TestInitialize]
        public void CreateRoot()
        {
            _root = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void DeleteRoot()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private System.Collections.Generic.List<FileSystemJunk> Scan()
        {
            var scanner = new ProgramFilesOrphans();
            scanner.Setup(new System.Collections.Generic.List<ApplicationUninstallerEntry>());
            return scanner.FindAllJunk([new DirectoryInfo(_root)]).Cast<FileSystemJunk>().ToList();
        }

        [TestMethod]
        [DataRow("ModifiableWindowsApps")]
        [DataRow("WindowsApps")]
        [DataRow("WindowsPowerShell")]
        [DataRow("Windows Defender")]
        [DataRow("Windows Mail")]
        [DataRow("Windows Media Player")]
        [DataRow("Windows NT")]
        [DataRow("Windows Photo Viewer")]
        [DataRow("Common Files")]
        [DataRow("Internet Explorer")]
        [DataRow("Microsoft.NET")]
        [DataRow("dotnet")]
        [DataRow("Reference Assemblies")]
        [DataRow("MSBuild")]
        [DataRow("IIS")]
        [DataRow("Uninstall Information")]
        [DataRow("modifiablewindowsapps")]
        public void EmptyWindowsOwnedFolder_IsNotOffered(string name)
        {
            Directory.CreateDirectory(Path.Combine(_root, name));

            Assert.AreEqual(0, Scan().Count);
        }

        [TestMethod]
        public void WindowsOwnedFolder_WithFiles_IsNotOffered()
        {
            var folder = Directory.CreateDirectory(Path.Combine(_root, "Windows Mail"));
            File.WriteAllText(Path.Combine(folder.FullName, "readme.txt"), "x");

            Assert.AreEqual(0, Scan().Count);
        }

        [TestMethod]
        public void EmptyUnknownFolder_IsOfferedButNotVeryGood()
        {
            Directory.CreateDirectory(Path.Combine(_root, "Removed Application"));

            var junk = Scan().Single();

            Assert.IsTrue(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.IsEmptyFolder));
            Assert.IsTrue(junk.Confidence.GetConfidence() < ConfidenceLevel.VeryGood);
        }

        [TestMethod]
        public void FolderWithOnlyTextFiles_IsStillListedBelowVeryGood()
        {
            var folder = Directory.CreateDirectory(Path.Combine(_root, "Leftover Data"));
            File.WriteAllText(Path.Combine(folder.FullName, "a.txt"), "x");

            Assert.IsTrue(Scan().Single().Confidence.GetConfidence() < ConfidenceLevel.VeryGood);
        }

        [TestMethod]
        [DataRow("tool.ps1")]
        [DataRow("run.cmd")]
        [DataRow("run.bat")]
        [DataRow("tool.vbs")]
        [DataRow("tool.js")]
        [DataRow("tool.jar")]
        [DataRow("main.py")]
        [DataRow("MAIN.PY")]
        [DataRow("main.pyw")]
        [DataRow("app.pyz")]
        [DataRow("app.pyzw")]
        [DataRow("Tool.psm1")]
        [DataRow("run.sh")]
        [DataRow("tool.pl")]
        [DataRow("tool.rb")]
        [DataRow("index.php")]
        [DataRow("main.lua")]
        [DataRow("main.tcl")]
        public void FolderWithScriptAndConfig_IsProtectedAsRunnable(string scriptName)
        {
            var folder = Directory.CreateDirectory(Path.Combine(_root, "Script Tool"));
            File.WriteAllText(Path.Combine(folder.FullName, scriptName), "x");
            File.WriteAllText(Path.Combine(folder.FullName, "settings.ini"), "x");

            var junk = Scan().Single();

            Assert.IsTrue(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExecutablesArePresent));
            Assert.IsFalse(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.FilesArePresent));
            Assert.IsTrue(junk.Confidence.GetConfidence() < ConfidenceLevel.Good);
        }

        [TestMethod]
        public void FolderWithScriptInSubfolder_IsProtectedAsRunnable()
        {
            var folder = Directory.CreateDirectory(Path.Combine(_root, "Script Tool"));
            var scripts = Directory.CreateDirectory(Path.Combine(folder.FullName, "scripts"));
            File.WriteAllText(Path.Combine(scripts.FullName, "main.py"), "x");
            File.WriteAllText(Path.Combine(folder.FullName, "settings.ini"), "x");

            var junk = Scan().Single();

            Assert.IsTrue(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExecutablesArePresent));
        }

        [TestMethod]
        [DataRow("settings.ini")]
        [DataRow("data.json")]
        [DataRow("module.psd1")]
        public void FolderWithOnlyConfigFiles_IsNotMarkedAsRunnable(string fileName)
        {
            var folder = Directory.CreateDirectory(Path.Combine(_root, "Leftover Data"));
            File.WriteAllText(Path.Combine(folder.FullName, fileName), "x");

            var junk = Scan().Single();

            Assert.IsTrue(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.FilesArePresent));
            Assert.IsFalse(junk.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExecutablesArePresent));
        }
    }
}
