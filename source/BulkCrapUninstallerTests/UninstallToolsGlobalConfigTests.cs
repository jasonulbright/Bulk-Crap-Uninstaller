using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class UninstallToolsGlobalConfigTests
    {
        private string _tempDir;

        [TestInitialize]
        public void CreateTempDir()
        {
            var systemRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (Path.GetTempPath().StartsWith(systemRoot, StringComparison.OrdinalIgnoreCase))
                Assert.Inconclusive("The temp folder is inside the Windows directory.");

            _tempDir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TestCleanup]
        public void DeleteTempDir()
        {
            if (!Directory.Exists(_tempDir)) return;

            foreach (var dir in new DirectoryInfo(_tempDir).GetDirectories("*", SearchOption.AllDirectories))
                dir.Attributes = FileAttributes.Directory;
            Directory.Delete(_tempDir, true);
        }

        [TestMethod]
        public void IsSystemDirectory_WindowsDirectoryAndChildren_ReturnsTrue()
        {
            var windows = Environment.GetEnvironmentVariable("SystemRoot");

            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(windows));
            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(Path.Combine(windows, "System32")));
            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(Path.Combine(windows, "System32").ToLowerInvariant()));
        }

        [TestMethod]
        [DataRow("Microsoft")]
        [DataRow("microsoft")]
        [DataRow("Common Files")]
        [DataRow("WindowsApps")]
        [DataRow("Installer")]
        public void IsSystemDirectory_BlacklistedName_ReturnsTrue(string name)
        {
            var path = Path.Combine(_tempDir, name);
            Directory.CreateDirectory(path);

            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(path));
        }

        [TestMethod]
        public void IsSystemDirectory_DirectoryWithSystemAttribute_ReturnsTrue()
        {
            var path = Path.Combine(_tempDir, "Flagged");
            Directory.CreateDirectory(path);
            File.SetAttributes(path, FileAttributes.Directory | FileAttributes.System);

            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(path));
        }

        [TestMethod]
        public void IsSystemDirectory_MissingOrdinaryDirectoryOrFile_ReturnsFalse()
        {
            var missing = Path.Combine(_tempDir, "Removed Application");
            Assert.IsFalse(Directory.Exists(missing));

            Assert.IsFalse(UninstallToolsGlobalConfig.IsSystemDirectory(missing));
            Assert.IsFalse(UninstallToolsGlobalConfig.IsSystemDirectory(new DirectoryInfo(missing)));
            Assert.IsFalse(UninstallToolsGlobalConfig.IsSystemDirectory(Path.Combine(missing, "bin", "server.dll")));
        }

        [TestMethod]
        public void IsSystemDirectory_MissingDirectoryInKnownSystemLocation_ReturnsTrue()
        {
            var windows = Environment.GetEnvironmentVariable("SystemRoot");

            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(Path.Combine(windows, "BcuTestMissing", "Sub")));
            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(Path.Combine(_tempDir, "Gone", "Common Files")));
            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(Path.Combine(_tempDir, "Gone", "windowsapps")));
            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(@"Q:\"));
        }

        [TestMethod]
        public void IsSystemDirectory_ExistingFileWithSystemAttribute_ReturnsTrue()
        {
            // The COM scanner passes the path of a server file
            var file = Path.Combine(_tempDir, "server.dll");
            File.WriteAllBytes(file, [0]);
            Assert.IsFalse(UninstallToolsGlobalConfig.IsSystemDirectory(file));

            File.SetAttributes(file, FileAttributes.System);
            try
            {
                Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(file));
            }
            finally
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
        }

        [TestMethod]
        public void IsSystemDirectory_OrdinaryUserDirectory_ReturnsFalse()
        {
            var path = Path.Combine(_tempDir, "Example Application");
            Directory.CreateDirectory(path);

            Assert.IsFalse(UninstallToolsGlobalConfig.IsSystemDirectory(path));
        }

        [TestMethod]
        public void IsSystemDirectory_DriveRoot_ReturnsTrue()
        {
            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(Path.GetPathRoot(_tempDir)));
        }

        [TestMethod]
        [DataRow("C:")]
        [DataRow(@"C:\")]
        [DataRow(@"c:/")]
        public void IsSystemDirectory_RawDriveRootString_ReturnsTrue(string root)
        {
            Assert.IsTrue(UninstallToolsGlobalConfig.IsSystemDirectory(root));
        }

        [TestMethod]
        public void IsSystemDirectory_NullOrEmpty_ReturnsFalse()
        {
            Assert.IsFalse(UninstallToolsGlobalConfig.IsSystemDirectory((string)null));
            Assert.IsFalse(UninstallToolsGlobalConfig.IsSystemDirectory(string.Empty));
        }
    }
}
