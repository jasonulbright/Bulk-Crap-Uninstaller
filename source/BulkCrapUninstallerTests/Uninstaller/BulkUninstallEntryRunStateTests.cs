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
    ///     waits briefly and returns the scripted exit code.
    /// </summary>
    [TestClass]
    public class BulkUninstallEntryRunStateTests
    {
        private Func<ProcessStartInfo, Process> _starter;
        private readonly List<ProcessStartInfo> _started = [];
        private Func<Process> _nextProcess;
        private string _root;
        private string _uninstaller;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "uninstall-run-state", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _uninstaller = Path.Combine(_root, "setup.exe");
            File.WriteAllBytes(_uninstaller, []);

            _nextProcess = () => StartStandIn(0);
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = startInfo =>
            {
                lock (_started)
                    _started.Add(startInfo);
                return _nextProcess();
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            Directory.Delete(_root, true);
        }

        private static Process StartStandIn(int exitCode)
        {
            // Roughly a second of waiting, so that the run is observable. Only this stand-in is started.
            return Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                "/c ping -n 2 127.0.0.1 >nul & exit " + exitCode)
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        private BulkUninstallEntry NewEntry() => new(new ApplicationUninstallerEntry
        {
            RawDisplayName = "BcuRunStateFixture",
            UninstallerKind = UninstallerType.Unknown,
            UninstallString = "\"" + _uninstaller + "\""
        }, false, UninstallStatus.Waiting);

        private static BulkUninstallEntry.RunUninstallerOptions Options(bool simulate = false) =>
            new(false, false, false, simulate, null);

        private static void WaitForEnd(BulkUninstallEntry entry)
        {
            var limit = Stopwatch.StartNew();
            while (entry.IsRunning)
            {
                Assert.IsLessThan(60, limit.Elapsed.TotalSeconds, "The uninstall did not end.");
                Thread.Sleep(50);
            }
        }

        [TestMethod]
        public void SkipOfWaitingEntry_DoesNotSkipTheRunAfterReset()
        {
            var entry = NewEntry();
            entry.SkipWaiting(false);
            Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);

            entry.Reset();
            entry.RunUninstaller(Options());
            WaitForEnd(entry);

            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsTrue(entry.Finished);
            Assert.HasCount(1, _started);
        }

        [TestMethod]
        public void TerminateOfWaitingEntry_DoesNotTerminateTheRunAfterReset()
        {
            var entry = NewEntry();
            entry.SkipWaiting(true);

            entry.Reset();
            entry.RunUninstaller(Options());
            WaitForEnd(entry);

            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
        }

        [TestMethod]
        public void SkipOfRunningEntry_StillSkips()
        {
            var entry = NewEntry();
            entry.RunUninstaller(Options());
            Assert.IsTrue(entry.IsRunning);
            entry.SkipWaiting(false);
            WaitForEnd(entry);

            Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);
        }

        [TestMethod]
        public void StarterReturnsNull_IsFailed()
        {
            _nextProcess = () => null;
            var entry = NewEntry();
            entry.RunUninstaller(Options());
            WaitForEnd(entry);

            Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
            Assert.IsNotNull(entry.CurrentError);
            Assert.IsTrue(entry.Finished);
        }

        [TestMethod]
        public void UnknownStart_IsRemovedOnlyWhenTheRegisteredKeyIsGone()
        {
            Assert.IsFalse(BulkUninstallEntry.WasRemovedAfterUnknownStart(new ApplicationUninstallerEntry()));
            Assert.IsTrue(BulkUninstallEntry.WasRemovedAfterUnknownStart(new ApplicationUninstallerEntry
            {
                IsRegistered = true,
                RegistryPath = @"HKEY_CURRENT_USER\Software\BcuFixtureNoSuchKey" + Guid.NewGuid().ToString("N")
            }));
        }

        [TestMethod]
        public void SkipArrivingBetweenRuns_DoesNotEndTheNextRun()
        {
            var entry = NewEntry();
            entry.SkipWaiting(true);
            entry.Reset();
            entry.RunUninstaller(Options());
            WaitForEnd(entry);

            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
        }

        [TestMethod]
        public void Simulation_CompletesWithoutStarting()
        {
            var entry = NewEntry();
            entry.RunUninstaller(Options(true));
            WaitForEnd(entry);

            Assert.AreEqual(UninstallStatus.Completed, entry.CurrentStatus);
            Assert.IsEmpty(_started);
        }
    }
}
