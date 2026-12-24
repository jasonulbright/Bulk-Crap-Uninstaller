using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     No uninstaller runs in these tests. Every process start is replaced by a command prompt that runs
    ///     the scripted command line for that start.
    /// </summary>
    [TestClass]
    public class BulkUninstallEntryStateTests
    {
        private Func<ProcessStartInfo, Process> _starter;
        private readonly List<string> _commands = [];
        private int _starts;
        private string _root;
        private string _uninstaller;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "uninstall-state", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _uninstaller = Path.Combine(_root, "setup.exe");
            File.WriteAllBytes(_uninstaller, []);

            _starts = 0;
            _commands.Clear();
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = _ =>
            {
                var index = Interlocked.Increment(ref _starts) - 1;
                var command = _commands[Math.Min(index, _commands.Count - 1)];
                return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c " + command)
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
            Directory.Delete(_root, true);
        }

        private BulkUninstallEntry NewEntry(UninstallerType kind)
        {
            return new BulkUninstallEntry(new ApplicationUninstallerEntry
            {
                RawDisplayName = "BcuStateFixture",
                UninstallerKind = kind,
                // An argument stops the NSIS command from being changed to run from a copy
                UninstallString = "\"" + _uninstaller + "\" /S",
                QuietUninstallString = "\"" + _uninstaller + "\" /S"
            }, false, UninstallStatus.Waiting);
        }

        private static void WaitFor(Func<bool> condition, string message)
        {
            var limit = Stopwatch.StartNew();
            while (!condition())
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, message);
                Thread.Sleep(50);
            }
        }

        private static void RunToEnd(BulkUninstallEntry entry, BulkUninstallEntry.RunUninstallerOptions options)
        {
            WaitFor(() =>
            {
                if (!entry.IsRunning && entry.CurrentStatus == UninstallStatus.Waiting)
                    entry.RunUninstaller(options);
                return entry.Finished;
            }, "The uninstall did not finish.");
        }

        [TestMethod]
        public void GoodRetry_ClearsTheErrorOfTheFirstRun()
        {
            _commands.Add("exit 1627");
            _commands.Add("exit 0");
            var entry = NewEntry(UninstallerType.Nsis);

            RunToEnd(entry, new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));

            Assert.AreEqual(2, _starts);
            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsNull(entry.CurrentError);
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        public void QuietNsisAbortCode_IsAFailureThatIsRetried(int exitCode)
        {
            _commands.Add("exit " + exitCode);
            var entry = NewEntry(UninstallerType.Nsis);

            RunToEnd(entry, new BulkUninstallEntry.RunUninstallerOptions(false, true, true, false, null));

            Assert.AreEqual(2, _starts);
            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.IsNotNull(entry.CurrentError);
        }

        [TestMethod]
        public void LoudNsisAbortCode_IsStillSkipped()
        {
            _commands.Add("exit 1");
            var entry = NewEntry(UninstallerType.Nsis);

            RunToEnd(entry, new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));

            Assert.AreEqual(1, _starts);
            Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);
        }

        [TestMethod]
        public void ForceFinishedWhileRunning_IsNotQueuedAgain()
        {
            // A loud NSIS failure is retried, which would put the entry back to Waiting
            _commands.Add("ping -n 3 127.0.0.1 >nul & exit 1627");
            var entry = NewEntry(UninstallerType.Nsis);
            entry.RunUninstaller(new BulkUninstallEntry.RunUninstallerOptions(false, false, false, false, null));
            WaitFor(() => _starts == 1, "The uninstaller did not start.");

            entry.ForceFinished();
            WaitFor(() => !entry.IsRunning, "The worker did not end.");

            Assert.IsTrue(entry.Finished);
            Assert.AreNotEqual(UninstallStatus.Waiting, entry.CurrentStatus);
            Assert.AreEqual(1, _starts);
        }
    }
}
