using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No uninstaller runs in these tests. The "uninstallers" are small files in a fixture folder and every
    ///     process start is replaced by a command prompt that only waits for a moment.
    /// </summary>
    [TestClass]
    public class NsisCopyTests
    {
        private Func<ProcessStartInfo, Process> _starter;
        private readonly List<ProcessStartInfo> _started = [];
        private Func<string> _copyRootGetter;
        private string _root;
        private string _copyRoot;

        // The copies go to a folder of this test, so that other test runs on the same PC do not change the result
        private string[] CopyFolders() =>
            Directory.GetDirectories(_copyRoot).Where(x => Regex.IsMatch(Path.GetFileName(x), "^BCU[0-9a-f]{12}$")).ToArray();

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "nsis-copy", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _copyRoot = Path.Combine(_root, "temp");
            Directory.CreateDirectory(_copyRoot);
            _copyRootGetter = UninstallManager.NsisCopyRoot;
            UninstallManager.NsisCopyRoot = () => _copyRoot;

            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = startInfo =>
            {
                lock (_started)
                    _started.Add(startInfo);
                return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c ping -n 2 127.0.0.1 >nul")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            UninstallManager.NsisCopyRoot = _copyRootGetter;
            Directory.Delete(_root, true);
        }

        private string MakeUninstaller(string folderName, string content)
        {
            var folder = Path.Combine(_root, folderName);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "uninst.exe");
            File.WriteAllText(path, content);
            return path;
        }

        private static ApplicationUninstallerEntry NsisEntry(string name, string uninstaller) => new()
        {
            RawDisplayName = name,
            UninstallerKind = UninstallerType.Nsis,
            UninstallString = "\"" + uninstaller + "\""
        };

        private static void WaitUntilGone(string folder)
        {
            var limit = Stopwatch.StartNew();
            while (Directory.Exists(folder))
            {
                Assert.IsLessThan(15, limit.Elapsed.TotalSeconds, "The copy was not deleted: " + folder);
                Thread.Sleep(50);
            }
        }

        [TestMethod]
        public void EntriesWithTheSameNamePrefixAndFileName_GetSeparateCopies()
        {
            var first = MakeUninstaller("a", "first");
            var second = MakeUninstaller("b", "second");

            using var processA = NsisEntry("SameName-A", first).RunUninstaller(false, false);
            using var processB = NsisEntry("SameName-B", second).RunUninstaller(false, false);

            var copyA = _started[0].FileName;
            var copyB = _started[1].FileName;
            Assert.AreNotEqual(copyA, copyB, true);
            Assert.AreEqual("first", File.ReadAllText(copyA));
            Assert.AreEqual("second", File.ReadAllText(copyB));
            Assert.AreEqual("_?=" + Path.GetDirectoryName(first), _started[0].Arguments);

            processA.WaitForExit();
            processB.WaitForExit();
            WaitUntilGone(Path.GetDirectoryName(copyA));
            WaitUntilGone(Path.GetDirectoryName(copyB));
        }

        [TestMethod]
        public void CopyIsDeletedAfterTheRun_AndTheRegisteredUninstallerStays()
        {
            var uninstaller = MakeUninstaller("a", "content");

            using var process = NsisEntry("Fixture", uninstaller).RunUninstaller(false, false);
            var folder = Path.GetDirectoryName(_started.Single().FileName);
            Assert.IsTrue(Directory.Exists(folder));
            StringAssert.StartsWith(Path.GetFileName(folder), "BCU");

            process.WaitForExit();
            WaitUntilGone(folder);
            Assert.IsTrue(File.Exists(uninstaller));
        }

        [TestMethod]
        public void CleanUpNsisCopy_DeletesTheCopyOfAStoppedProcess()
        {
            var uninstaller = MakeUninstaller("a", "content");
            using var process = NsisEntry("Fixture", uninstaller).RunUninstaller(false, false);
            var folder = Path.GetDirectoryName(_started.Single().FileName);
            process.Kill(true);
            process.WaitForExit();

            UninstallManager.CleanUpNsisCopy(process);

            Assert.IsFalse(Directory.Exists(folder));
        }

        [TestMethod]
        public void CleanUpNsisCopy_DeletesTheCopyAfterARunningProcessEnds()
        {
            // The process runs from its copy, so the copy cannot be deleted while it runs
            string folder = null;
            UninstallManager.ProcessStarter = startInfo =>
            {
                folder = Path.GetDirectoryName(startInfo.FileName);
                File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), startInfo.FileName, true);
                return Process.Start(new ProcessStartInfo(startInfo.FileName, "/c ping -n 6 127.0.0.1 >nul")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            };
            var uninstaller = MakeUninstaller("a", "content");
            var process = NsisEntry("Fixture", uninstaller).RunUninstaller(false, false);

            // A skipped entry disposes its process object while the process runs
            process.Dispose();
            UninstallManager.CleanUpNsisCopy(process);

            Assert.IsTrue(Directory.Exists(folder));
            WaitUntilGone(folder);
        }

        [TestMethod]
        public void TerminatedRun_LeavesNoCopy()
        {
            var uninstaller = MakeUninstaller("a", "content");
            var entry = new BulkUninstallEntry(NsisEntry("Fixture", uninstaller), false, UninstallStatus.Waiting);
            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));
            var limit = Stopwatch.StartNew();
            while (_started.Count == 0)
            {
                Assert.IsLessThan(10, limit.Elapsed.TotalSeconds, "The uninstaller did not start.");
                Thread.Sleep(20);
            }
            var folder = Path.GetDirectoryName(_started[0].FileName);

            entry.SkipWaiting(true);
            while (entry.IsRunning)
            {
                Assert.IsLessThan(30, limit.Elapsed.TotalSeconds, "The uninstall did not end.");
                Thread.Sleep(50);
            }

            Assert.IsFalse(Directory.Exists(folder));
        }

        [TestMethod]
        public void StartFails_CopyIsDeletedAtOnce()
        {
            var uninstaller = MakeUninstaller("a", "content");
            string folder = null;
            UninstallManager.ProcessStarter = startInfo =>
            {
                folder = Path.GetDirectoryName(startInfo.FileName);
                Assert.IsTrue(Directory.Exists(folder));
                throw new System.ComponentModel.Win32Exception(5);
            };

            Assert.ThrowsExactly<FormatException>(() => NsisEntry("Fixture", uninstaller).RunUninstaller(false, false));

            Assert.IsNotNull(folder);
            Assert.IsFalse(Directory.Exists(folder));
        }

        [TestMethod]
        public void StarterReturnsNull_CopyIsDeletedAtOnce()
        {
            var uninstaller = MakeUninstaller("a", "content");
            string folder = null;
            UninstallManager.ProcessStarter = startInfo =>
            {
                folder = Path.GetDirectoryName(startInfo.FileName);
                return null;
            };

            Assert.IsNull(NsisEntry("Fixture", uninstaller).RunUninstaller(false, false));

            Assert.IsFalse(Directory.Exists(folder));
        }

        [TestMethod]
        public void Simulation_MakesNoCopy()
        {
            var uninstaller = MakeUninstaller("a", "content");
            var before = CopyFolders();

            Assert.IsNull(NsisEntry("Fixture", uninstaller).RunUninstaller(false, true));

            Assert.IsEmpty(before);
            Assert.IsEmpty(CopyFolders());
            Assert.IsEmpty(_started);
        }

        [TestMethod]
        public void MissingUninstaller_LeavesNoCopyFolder()
        {
            var before = CopyFolders();
            Directory.CreateDirectory(Path.Combine(_root, "missing"));
            var missing = Path.Combine(_root, "missing", "uninst.exe");

            Assert.ThrowsExactly<FileNotFoundException>(() => NsisEntry("Fixture", missing).RunUninstaller(false, false));

            Assert.IsEmpty(before);
            Assert.IsEmpty(CopyFolders());
        }

        [TestMethod]
        public void DeleteNsisCopyFolder_OnlyDeletesCopyFoldersInTheTemporaryFolder()
        {
            var inRoot = Path.Combine(_root, "BCU0123456789ab");
            Directory.CreateDirectory(inRoot);
            var wrongName = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "nsis-copy-keep-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(wrongName);
            var own = Path.Combine(_copyRoot, "BCUfeedfacecafe");
            Directory.CreateDirectory(own);
            File.WriteAllText(Path.Combine(own, "uninst.exe"), "x");

            try
            {
                Assert.IsFalse(UninstallManager.DeleteNsisCopyFolder(inRoot));
                Assert.IsFalse(UninstallManager.DeleteNsisCopyFolder(wrongName));
                Assert.IsFalse(UninstallManager.DeleteNsisCopyFolder(Path.GetTempPath()));
                Assert.IsFalse(UninstallManager.DeleteNsisCopyFolder(_copyRoot));
                Assert.IsFalse(UninstallManager.DeleteNsisCopyFolder(_root));
                Assert.IsTrue(Directory.Exists(inRoot));
                Assert.IsTrue(Directory.Exists(wrongName));
                Assert.IsTrue(Directory.Exists(_root));

                Assert.IsTrue(UninstallManager.DeleteNsisCopyFolder(own));
                Assert.IsFalse(Directory.Exists(own));
            }
            finally
            {
                Directory.Delete(wrongName, true);
                if (Directory.Exists(own))
                    Directory.Delete(own, true);
            }
        }
    }
}
