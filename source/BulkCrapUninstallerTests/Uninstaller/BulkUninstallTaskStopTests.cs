using System;
using System.Diagnostics;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     The task only simulates. No uninstaller is started, the only entry is paused and never runs.
    /// </summary>
    [TestClass]
    public class BulkUninstallTaskStopTests
    {
        private static BulkUninstallEntry PausedEntry()
        {
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry { RawDisplayName = "Fixture" }, true, UninstallStatus.Waiting);
            entry.Pause();
            Assert.AreEqual(UninstallStatus.Paused, entry.CurrentStatus);
            return entry;
        }

        private static BulkUninstallTask NewTask(BulkUninstallEntry entry) =>
            new([entry], new BulkUninstallConfiguration(false, false, true, false, false));

        private static void AssertFinishes(BulkUninstallTask task)
        {
            var limit = Stopwatch.StartNew();
            while (!task.Finished)
            {
                Assert.IsLessThan(10, limit.Elapsed.TotalSeconds, "The task kept running with a paused entry.");
                Thread.Sleep(20);
            }
        }

        [TestMethod]
        public void StopStarting_EndsTheTaskWithAPausedEntry()
        {
            var entry = PausedEntry();
            var task = NewTask(entry);
            task.StopStarting = true;
            task.Start();

            AssertFinishes(task);
            Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);
        }

        [TestMethod]
        public void Abort_EndsTheTaskWithAPausedEntry()
        {
            var entry = PausedEntry();
            var task = NewTask(entry);
            task.Start();
            Thread.Sleep(300);
            Assert.IsFalse(task.Finished);

            task.Aborted = true;

            AssertFinishes(task);
            Assert.AreEqual(UninstallStatus.Skipped, entry.CurrentStatus);
        }

        [TestMethod]
        public void Dispose_StopsTheWorkerWithAPausedEntry()
        {
            var entry = PausedEntry();
            var task = NewTask(entry);
            task.Start();
            Thread.Sleep(300);
            Assert.IsFalse(task.Finished);

            task.Dispose();

            Assert.IsTrue(task.StopStarting);
            AssertFinishes(task);
        }
    }
}
