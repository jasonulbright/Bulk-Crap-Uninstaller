using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Factory.InfoAdders;

namespace BulkCrapUninstallerTests.Factory
{
    [TestClass]
    public class AppExecutablesSearcherLinkTests
    {
        private string _tempDir;

        [TestInitialize]
        public void CreateTempDir()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "BcuTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TestCleanup]
        public void DeleteTempDir()
        {
            if (!Directory.Exists(_tempDir)) return;

            // Remove links first so that the recursive delete cannot follow them
            var links = Directory.EnumerateDirectories(_tempDir, "*", SearchOption.AllDirectories)
                .Select(x => new DirectoryInfo(x)).Where(AppExecutablesSearcher.IsLink).ToList();
            foreach (var dir in links)
                dir.Delete();
            Directory.Delete(_tempDir, true);
        }

        private static void CreateJunction(string link, string target)
        {
            var startInfo = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            using var process = Process.Start(startInfo);
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.IsTrue(Directory.Exists(link), "The junction could not be created.");
        }

        [TestMethod]
        public void ScanDirectory_JunctionToApplicationFolder_IsNotListedAsSubdirectory()
        {
            var real = Path.Combine(_tempDir, "RealApplication");
            Directory.CreateDirectory(real);
            File.WriteAllText(Path.Combine(real, "app.exe"), "x");
            var holder = Path.Combine(_tempDir, "Holder");
            Directory.CreateDirectory(holder);
            CreateJunction(Path.Combine(holder, "LinkedApplication"), real);

            var result = AppExecutablesSearcher.ScanDirectory(new DirectoryInfo(holder));

            Assert.IsEmpty(result.OtherSubdirs);
            Assert.IsEmpty(result.BinSubdirs);
        }

        [TestMethod]
        public void ScanDirectory_JunctionNamedLikeBinaryFolder_IsNotScanned()
        {
            var real = Path.Combine(_tempDir, "RealApplication");
            Directory.CreateDirectory(real);
            File.WriteAllText(Path.Combine(real, "app.exe"), "x");
            var holder = Path.Combine(_tempDir, "Holder");
            Directory.CreateDirectory(holder);
            CreateJunction(Path.Combine(holder, "bin"), real);

            var result = AppExecutablesSearcher.ScanDirectory(new DirectoryInfo(holder));

            Assert.IsEmpty(result.ExecutableFiles);
            Assert.IsEmpty(result.BinSubdirs);
        }

        [TestMethod]
        public void ScanDirectory_SymbolicLinkToExecutable_IsNotListed()
        {
            var real = Path.Combine(_tempDir, "RealApplication");
            Directory.CreateDirectory(real);
            var exe = Path.Combine(real, "app.exe");
            File.WriteAllText(exe, "x");
            var holder = Path.Combine(_tempDir, "Holder");
            Directory.CreateDirectory(holder);
            try
            {
                File.CreateSymbolicLink(Path.Combine(holder, "alias.exe"), exe);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                Assert.Inconclusive("Symbolic links cannot be created in this session.");
            }

            var result = AppExecutablesSearcher.ScanDirectory(new DirectoryInfo(holder));

            Assert.IsEmpty(result.ExecutableFiles);
        }

        [TestMethod]
        public void ScanDirectory_OrdinaryFoldersAndExecutables_AreListed()
        {
            var holder = Path.Combine(_tempDir, "Holder");
            Directory.CreateDirectory(Path.Combine(holder, "Subfolder"));
            File.WriteAllText(Path.Combine(holder, "app.exe"), "x");

            var result = AppExecutablesSearcher.ScanDirectory(new DirectoryInfo(holder));

            Assert.HasCount(1, result.ExecutableFiles);
            Assert.HasCount(1, result.OtherSubdirs);
        }
    }
}
