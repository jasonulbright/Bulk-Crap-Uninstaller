using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;

namespace BulkCrapUninstallerTests.Factory
{
    [TestClass]
    public class DirectoryFactoryLinkTests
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

            RemoveLinks(new DirectoryInfo(_tempDir));
            Directory.Delete(_tempDir, true);
        }

        // Does not descend into links, so nothing outside of the temp folder is touched
        private static void RemoveLinks(DirectoryInfo directory)
        {
            foreach (var sub in directory.GetDirectories())
            {
                if (AppExecutablesSearcher.IsLink(sub))
                    sub.Delete();
                else
                    RemoveLinks(sub);
            }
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
        public void RemoveRedundantLinks_JunctionToUnscannedFolder_IsKept()
        {
            var scanned = Path.Combine(_tempDir, "ProgramFiles");
            var elsewhere = Path.Combine(_tempDir, "Elsewhere", "Foo");
            Directory.CreateDirectory(scanned);
            Directory.CreateDirectory(elsewhere);
            var link = Path.Combine(scanned, "Foo");
            CreateJunction(link, elsewhere);

            var result = DirectoryFactory.RemoveRedundantLinks([new DirectoryInfo(link)], [scanned]);

            Assert.HasCount(1, result);
        }

        [TestMethod]
        public void RemoveRedundantLinks_JunctionToAlreadyScannedFolder_IsRemoved()
        {
            var scanned = Path.Combine(_tempDir, "ProgramFiles");
            var real = Path.Combine(scanned, "Real");
            Directory.CreateDirectory(real);
            var link = Path.Combine(scanned, "Alias");
            CreateJunction(link, real);

            var result = DirectoryFactory.RemoveRedundantLinks([new DirectoryInfo(real), new DirectoryInfo(link)], [scanned, real]);

            Assert.HasCount(1, result);
            Assert.AreEqual(real, result[0].FullName);
        }

        [TestMethod]
        public void RemoveRedundantLinks_JunctionToProtectedFolder_IsRemoved()
        {
            var scanned = Path.Combine(_tempDir, "ProgramFiles");
            Directory.CreateDirectory(scanned);
            var protectedTarget = Path.Combine(_tempDir, "Protected");
            Directory.CreateDirectory(protectedTarget);
            File.SetAttributes(protectedTarget, FileAttributes.Directory | FileAttributes.System);
            var link = Path.Combine(scanned, "System");
            CreateJunction(link, protectedTarget);

            Assert.IsEmpty(DirectoryFactory.RemoveRedundantLinks([new DirectoryInfo(link)], [scanned]));
        }

        [TestMethod]
        public void RemoveRedundantLinks_TwoJunctionsToSameUnscannedFolder_KeepsOnlyFirst()
        {
            var scanned = Path.Combine(_tempDir, "ProgramFiles");
            var elsewhere = Path.Combine(_tempDir, "Elsewhere", "App");
            Directory.CreateDirectory(scanned);
            Directory.CreateDirectory(elsewhere);
            var link1 = Path.Combine(scanned, "OutLink1");
            var link2 = Path.Combine(scanned, "OutLink2");
            CreateJunction(link1, elsewhere);
            CreateJunction(link2, elsewhere);

            var result = DirectoryFactory.RemoveRedundantLinks([new DirectoryInfo(link1), new DirectoryInfo(link2)], [scanned]);

            Assert.HasCount(1, result);
            Assert.AreEqual(link1, result[0].FullName);
        }

        [TestMethod]
        public void RemoveRedundantLinks_OrdinaryDirectory_IsKept()
        {
            var scanned = Path.Combine(_tempDir, "ProgramFiles");
            var dir = Path.Combine(scanned, "Plain");
            Directory.CreateDirectory(dir);

            Assert.HasCount(1, DirectoryFactory.RemoveRedundantLinks([new DirectoryInfo(dir)], [scanned]));
        }
    }
}
