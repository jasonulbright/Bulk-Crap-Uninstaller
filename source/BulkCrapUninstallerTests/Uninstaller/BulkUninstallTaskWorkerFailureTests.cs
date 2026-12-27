using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     An exception on the worker thread of a task must end as a failed entry. An exception that leaves the
    ///     thread ends the process, here the test host. Every task only simulates, and a process start fails the test.
    /// </summary>
    [TestClass]
    public class BulkUninstallTaskWorkerFailureTests
    {
        private Func<ProcessStartInfo, Process> _starter;
        private Func<IReadOnlyCollection<Guid>> _msiProductLister;
        private int _simulationDelay;
        private int _starts;

        [TestInitialize]
        public void Setup()
        {
            _starts = 0;
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = _ =>
            {
                Interlocked.Increment(ref _starts);
                return null;
            };
            _msiProductLister = BulkUninstallEntry.MsiProductLister;
            _simulationDelay = UninstallToolsGlobalConfig.SimulationDelay;
            UninstallToolsGlobalConfig.SimulationDelay = 0;
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            BulkUninstallEntry.MsiProductLister = _msiProductLister;
            UninstallToolsGlobalConfig.SimulationDelay = _simulationDelay;
            Assert.AreEqual(0, _starts, "A process was started.");
        }

        private static BulkUninstallEntry Entry(string name, UninstallerType kind = UninstallerType.Unknown,
            string uninstallString = @"C:\BcuWorkerFailureFixture\uninstall.exe") => new(
            new ApplicationUninstallerEntry
            {
                RawDisplayName = name,
                UninstallString = uninstallString,
                UninstallerKind = kind,
                IsValid = true
            }, false, UninstallStatus.Waiting);

        private static BulkUninstallTask Simulation(params BulkUninstallEntry[] entries) =>
            new(entries, new BulkUninstallConfiguration(false, false, true, false, false));

        private static void WaitForTheWorker(BulkUninstallTask task)
        {
            var limit = Stopwatch.StartNew();
            while (task.IsWorkerAlive)
            {
                Assert.IsLessThan(30, limit.Elapsed.TotalSeconds, "The worker thread of the task did not end.");
                Thread.Sleep(20);
            }
        }

        [TestMethod]
        public void StatusHandlerThatThrows_FailsTheEntriesThatDidNotStart()
        {
            var first = Entry("first");
            var second = Entry("second");
            var task = Simulation(first, second);
            var error = new InvalidOperationException("The status handler failed.");
            // The task raises the event on its worker thread after it started an entry, and when it finishes
            task.OnStatusChanged += (_, _) => throw error;

            task.Start();
            WaitForTheWorker(task);

            Assert.IsTrue(task.Finished);
            Assert.AreEqual(UninstallStatus.Completed, first.CurrentStatus, "The entry that ran keeps its own result.");
            Assert.AreEqual(UninstallStatus.Failed, second.CurrentStatus);
            Assert.AreSame(error, second.CurrentError);
            Assert.IsTrue(second.Finished);
        }

        [TestMethod]
        public void ErrorBeforeTheFirstEntry_FailsEveryEntry()
        {
            var first = Entry("first");
            var second = Entry("second");
            var task = Simulation(first, second);
            // The worker reads every entry of the list before it starts the first one
            task.AllUninstallersList.Add(null);

            task.Start();
            WaitForTheWorker(task);

            Assert.IsTrue(task.Finished);
            foreach (var entry in new[] { first, second })
            {
                Assert.AreEqual(UninstallStatus.Failed, entry.CurrentStatus);
                Assert.IsInstanceOfType<NullReferenceException>(entry.CurrentError);
                Assert.IsTrue(entry.Finished);
            }
        }

        [TestMethod]
        public void EntryWhoseStartCheckThrows_Fails_AndTheOtherEntryStillRuns()
        {
            var error = new InvalidOperationException("The product list could not be read.");
            BulkUninstallEntry.MsiProductLister = () => throw error;
            var msi = Entry("msi", UninstallerType.Msiexec, "MsiExec.exe /X{6F6B3C4E-5A0B-4C59-9E0B-3C2B1B0E8A11}");
            var other = Entry("other");
            var task = Simulation(msi, other);

            task.Start();
            WaitForTheWorker(task);

            Assert.IsTrue(task.Finished);
            Assert.AreEqual(UninstallStatus.Failed, msi.CurrentStatus);
            Assert.AreSame(error, msi.CurrentError);
            Assert.IsTrue(msi.Finished);
            Assert.AreEqual(UninstallStatus.Completed, other.CurrentStatus);
        }

        [TestMethod]
        public void FailIfNotStarted_DoesNotChangeAnEntryThatHasAResult()
        {
            var skipped = Entry("skipped");
            skipped.SkipWaiting(false);
            var done = Entry("done");
            done.ForceFinished();
            var paused = Entry("paused");
            paused.Pause();
            var error = new InvalidOperationException("stop");

            skipped.FailIfNotStarted(error);
            done.FailIfNotStarted(error);
            paused.FailIfNotStarted(error);

            Assert.AreEqual(UninstallStatus.Skipped, skipped.CurrentStatus);
            Assert.IsNull(skipped.CurrentError);
            Assert.AreEqual(UninstallStatus.Completed, done.CurrentStatus);
            Assert.IsNull(done.CurrentError);
            Assert.AreEqual(UninstallStatus.Failed, paused.CurrentStatus, "Nothing can resume a paused entry of a task that stopped.");
            Assert.AreSame(error, paused.CurrentError);
        }
    }
}
