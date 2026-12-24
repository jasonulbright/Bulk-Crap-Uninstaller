using System;
using System.Diagnostics;
using System.IO;
using Klocman.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class DirectorySizeToolsTests
    {
        private string _root;

        [TestInitialize]
        public void CreateFixtureRoot()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "net10-build", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void DeleteFixtureRoot()
        {
            if (_root != null && Directory.Exists(_root))
            {
                // Remove junctions first so that the recursive delete never follows them.
                foreach (var junction in Directory.GetDirectories(_root, "*", SearchOption.AllDirectories))
                {
                    if ((File.GetAttributes(junction) & FileAttributes.ReparsePoint) != 0)
                        Directory.Delete(junction);
                }
                Directory.Delete(_root, true);
            }
        }

        private static void WriteBytes(string path, int count)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, new byte[count]);
        }

        [TestMethod]
        public void EmptyDirectory_IsZero()
        {
            Assert.AreEqual(0L, DirectorySizeTools.GetDirectorySizeInBytes(_root));
        }

        [TestMethod]
        public void NestedFiles_AreSummed()
        {
            WriteBytes(Path.Combine(_root, "a.bin"), 1000);
            WriteBytes(Path.Combine(_root, "sub", "b.bin"), 2500);
            WriteBytes(Path.Combine(_root, "sub", "deeper", "c.bin"), 4096);
            Directory.CreateDirectory(Path.Combine(_root, "empty"));

            Assert.AreEqual(7596L, DirectorySizeTools.GetDirectorySizeInBytes(_root));
        }

        [TestMethod]
        public void HiddenAndSystemFiles_AreCounted()
        {
            var hidden = Path.Combine(_root, "hidden.bin");
            var system = Path.Combine(_root, "system.bin");
            WriteBytes(hidden, 300);
            WriteBytes(system, 700);
            File.SetAttributes(hidden, FileAttributes.Hidden);
            File.SetAttributes(system, FileAttributes.System | FileAttributes.Hidden);

            Assert.AreEqual(1000L, DirectorySizeTools.GetDirectorySizeInBytes(_root));
        }

        [TestMethod]
        public void MissingDirectory_Throws()
        {
            Assert.ThrowsExactly<DirectoryNotFoundException>(
                () => DirectorySizeTools.GetDirectorySizeInBytes(Path.Combine(_root, "missing")));
        }

        [TestMethod]
        public void DirectoryJunction_IsNotFollowed()
        {
            var target = Path.Combine(_root, "target");
            var scanned = Path.Combine(_root, "scanned");
            WriteBytes(Path.Combine(target, "big.bin"), 5000);
            WriteBytes(Path.Combine(scanned, "own.bin"), 100);

            var link = Path.Combine(scanned, "link");
            var start = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            using (var process = Process.Start(start))
            {
                process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                    Assert.Inconclusive("Could not create a directory junction in the temp folder.");
            }

            Assert.AreEqual(100L, DirectorySizeTools.GetDirectorySizeInBytes(scanned));
        }
    }
}
