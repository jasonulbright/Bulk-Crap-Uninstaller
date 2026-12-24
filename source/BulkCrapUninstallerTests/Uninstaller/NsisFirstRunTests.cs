using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No uninstaller runs in these tests. Every process start is replaced by a command prompt that only
    ///     returns the scripted exit code. The "uninstaller" is an empty file in a temporary folder.
    /// </summary>
    [TestClass]
    public class NsisFirstRunTests
    {
        private Func<ProcessStartInfo, Process> _starter;
        private readonly List<ProcessStartInfo> _started = [];
        private readonly Queue<int> _exitCodes = new();
        private string _root;
        private string _uninstaller;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "gui", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _uninstaller = Path.Combine(_root, "uninst.exe");
            File.WriteAllBytes(_uninstaller, []);

            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = startInfo =>
            {
                int exitCode;
                lock (_started)
                {
                    _started.Add(startInfo);
                    exitCode = _exitCodes.Count > 0 ? _exitCodes.Dequeue() : 0;
                }
                return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit " + exitCode)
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

            // The changed command runs a copy of the uninstaller from the temporary folder.
            // Its name is the first 8 characters of the entry name and the file name.
            File.Delete(Path.Combine(Path.GetTempPath(), "BcuNsisF_uninst.exe"));
            Directory.Delete(_root, true);
        }

        private ApplicationUninstallerEntry LoudNsisEntry() => new()
        {
            RawDisplayName = "BcuNsisFixture",
            UninstallerKind = UninstallerType.Nsis,
            UninstallString = "\"" + _uninstaller + "\""
        };

        private static BulkUninstallEntry Run(ApplicationUninstallerEntry entry)
        {
            var bulkEntry = new BulkUninstallEntry(entry, false, UninstallStatus.Waiting);
            var options = new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null);

            var limit = Stopwatch.StartNew();
            while (!bulkEntry.Finished)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The uninstall did not finish.");
                if (!bulkEntry.IsRunning && bulkEntry.CurrentStatus == UninstallStatus.Waiting)
                    bulkEntry.RunUninstaller(options);
                Thread.Sleep(50);
            }
            return bulkEntry;
        }

        [TestMethod]
        public void FirstRun_UsesTheCommandThatKeepsTheExitCode()
        {
            var result = Run(LoudNsisEntry());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            var first = _started.Single();
            Assert.AreEqual("_?=" + _root, first.Arguments);
            Assert.AreNotEqual(_uninstaller, first.FileName, true);
            StringAssert.EndsWith(first.FileName, "_uninst.exe");
        }

        [TestMethod]
        public void FailedFirstRun_IsRetriedOnceWithTheRegisteredCommand()
        {
            _exitCodes.Enqueue(1234);
            _exitCodes.Enqueue(0);

            var result = Run(LoudNsisEntry());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.HasCount(2, _started);
            Assert.AreEqual("_?=" + _root, _started[0].Arguments);
            Assert.AreEqual(_uninstaller, _started[1].FileName, true);
            Assert.AreEqual(string.Empty, _started[1].Arguments ?? string.Empty);
        }

        [TestMethod]
        public void BothRunsFail_IsFailedAfterTwoStarts()
        {
            _exitCodes.Enqueue(1234);
            _exitCodes.Enqueue(1234);

            var result = Run(LoudNsisEntry());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.HasCount(2, _started);
        }

        [TestMethod]
        public void FirstStartThrows_IsRetriedWithTheRegisteredCommand()
        {
            var fake = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = startInfo =>
            {
                if (startInfo.Arguments.StartsWith("_?=", StringComparison.Ordinal))
                {
                    lock (_started) _started.Add(startInfo);
                    throw new System.ComponentModel.Win32Exception(5);
                }
                return fake(startInfo);
            };

            var result = Run(LoudNsisEntry());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            Assert.HasCount(2, _started);
            Assert.AreEqual("_?=" + _root, _started[0].Arguments);
            Assert.AreEqual(_uninstaller, _started[1].FileName, true);
            Assert.AreEqual(string.Empty, _started[1].Arguments ?? string.Empty);
        }

        [TestMethod]
        public void CopyOfTheUninstallerFails_TheRegisteredCommandStillRuns()
        {
            // The copy fails because the file is missing. The start of the registered command is faked.
            File.Delete(_uninstaller);

            var result = Run(LoudNsisEntry());

            Assert.AreEqual(UninstallStatus.Completed, result.CurrentStatus);
            var only = _started.Single();
            Assert.AreEqual(_uninstaller, only.FileName, true);
            Assert.AreEqual(string.Empty, only.Arguments ?? string.Empty);
        }

        [TestMethod]
        public void EveryStartThrows_IsFailedAfterTheRetry()
        {
            var attempts = 0;
            UninstallManager.ProcessStarter = _ =>
            {
                attempts++;
                throw new System.ComponentModel.Win32Exception(5);
            };

            var result = Run(LoudNsisEntry());

            Assert.AreEqual(UninstallStatus.Failed, result.CurrentStatus);
            Assert.AreEqual(2, attempts);
        }

        [TestMethod]
        public void SafeMode_RunsTheRegisteredCommand()
        {
            using (var process = LoudNsisEntry().RunUninstaller(false, false, true))
                process.WaitForExit();

            Assert.AreEqual(_uninstaller, _started.Single().FileName, true);
            Assert.AreEqual(string.Empty, _started[0].Arguments ?? string.Empty);
        }
    }
}
