using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The uninstallers are hidden copies of "cmd /c ping" that wait for a while. No real uninstaller runs.
    /// </summary>
    [TestClass]
    public class ConsoleUninstallWaitTests
    {
        private readonly List<int> _started = new();
        private Func<ProcessStartInfo, Process> _starter;

        [TestInitialize]
        public void Setup()
        {
            _starter = UninstallManager.ProcessStarter;
            UninstallManager.ProcessStarter = info =>
            {
                // The uninstall string of a fixture entry is "cmd /c ping -n <count> 127.0.0.1"
                var process = Process.Start(new ProcessStartInfo("cmd.exe", info.Arguments + " >nul")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                lock (_started)
                    _started.Add(process.Id);
                return process;
            };
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallManager.ProcessStarter = _starter;
            foreach (var id in _started)
            {
                try
                {
                    using var process = Process.GetProcessById(id);
                    process.Kill(true);
                    process.WaitForExit(5000);
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // already gone
                }
            }
        }

        private static bool IsAlive(int id)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                return !process.HasExited;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        // ping -n N waits about N-1 seconds
        private static BulkUninstallEntry Entry(string name, int pings) => new(
            new ApplicationUninstallerEntry
            {
                DisplayName = name,
                UninstallString = $"cmd /c ping -n {pings} 127.0.0.1",
                IsValid = true,
                UninstallerKind = UninstallerType.Unknown
            }, false, UninstallStatus.Waiting);

        private static BulkUninstallTask Task(params BulkUninstallEntry[] entries) =>
            UninstallManager.CreateBulkUninstallTask(entries, new BulkUninstallConfiguration(false, false, false, true, true));

        private static ManualResetEventSlim Watch(BulkUninstallTask task)
        {
            var done = new ManualResetEventSlim(false);
            task.OnStatusChanged += (_, _) =>
            {
                if (task.Finished)
                    done.Set();
            };
            return done;
        }

        private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(50);

        [TestMethod]
        public void Run_NoCancel_WaitsForEveryUninstaller()
        {
            var first = Entry("first", 2);
            var second = Entry("second", 2);
            using var task = Task(first, second);
            using var done = Watch(task);

            task.Start();
            var running = UninstallWait.Run(task, done, () => false, TimeSpan.FromSeconds(30), Poll);

            Assert.IsEmpty(running);
            Assert.AreEqual(UninstallStatus.Completed, first.CurrentStatus);
            Assert.AreEqual(UninstallStatus.Completed, second.CurrentStatus);
        }

        [TestMethod]
        public void Run_Cancel_SkipsWaitingEntries_AndLetsTheRunningOneFinish()
        {
            var running = Entry("running", 4);
            var waiting = Entry("waiting", 2);
            using var task = Task(running, waiting);
            using var done = Watch(task);

            task.Start();
            var cancel = false;
            using var started = new ManualResetEventSlim(false);
            System.Threading.Tasks.Task.Run(() =>
            {
                while (!running.IsRunning)
                    Thread.Sleep(10);
                cancel = true;
                started.Set();
            });
            var stillRunning = UninstallWait.Run(task, done, () => cancel, TimeSpan.FromSeconds(30), Poll);

            Assert.IsTrue(started.IsSet);
            Assert.IsEmpty(stillRunning);
            Assert.AreEqual(UninstallStatus.Completed, running.CurrentStatus, "the running uninstaller must be left to finish");
            Assert.AreEqual(UninstallStatus.Skipped, waiting.CurrentStatus);
            Assert.AreEqual(1, _started.Count, "the waiting uninstaller must never start");
            Assert.IsFalse(IsAlive(_started[0]));
        }

        [TestMethod]
        public void Run_Cancel_AfterTheGrace_ReportsTheRunningOneAndLeavesItRunning()
        {
            var running = Entry("slow", 40);
            var waiting = Entry("waiting", 2);
            using var task = Task(running, waiting);
            using var done = Watch(task);

            task.Start();
            while (!running.IsRunning)
                Thread.Sleep(10);
            var stopwatch = Stopwatch.StartNew();
            var stillRunning = UninstallWait.Run(task, done, () => true, TimeSpan.FromSeconds(2), Poll);
            stopwatch.Stop();

            CollectionAssert.AreEqual(new[] { running }, stillRunning.ToArray());
            Assert.IsLessThan(30000, stopwatch.ElapsedMilliseconds);
            Assert.AreEqual(UninstallStatus.Skipped, waiting.CurrentStatus);
            Assert.AreEqual(1, _started.Count);
            Assert.IsTrue(IsAlive(_started[0]), "the uninstaller process must not be stopped by the console");
            Assert.IsTrue(task.Finished, "the worker must end so that the console can exit");
        }

        [TestMethod]
        public void Run_MsiexecEntry_CanNotBeSkipped_SoItIsReportedAndTheProcessMustExit()
        {
            var savedLister = BulkUninstallEntry.MsiexecProcessLister;
            BulkUninstallEntry.MsiexecProcessLister = () => Array.Empty<Process>();
            try
            {
                var running = Entry("msi", 40);
                running.UninstallerEntry.UninstallerKind = UninstallerType.Msiexec;
                using var task = Task(running);
                using var done = Watch(task);

                task.Start();
                while (!running.IsRunning)
                    Thread.Sleep(10);
                var stillRunning = UninstallWait.Run(task, done, () => true, TimeSpan.FromSeconds(1), Poll, TimeSpan.FromSeconds(1));

                CollectionAssert.AreEqual(new[] { running }, stillRunning.ToArray());
                Assert.IsFalse(task.Finished, "an Msiexec entry ignores the skip, so its worker is still alive");
                Assert.IsTrue(IsAlive(_started[0]));

                var order = new List<string>();
                var code = UninstallWait.ExitIfStillRunning(stillRunning, ExitCodes.Cancelled, () => order.Add("flush"),
                    x => order.Add("exit " + x));

                CollectionAssert.AreEqual(new[] { "flush", "exit 1223" }, order);
                Assert.AreEqual(ExitCodes.Cancelled, code);
            }
            finally
            {
                BulkUninstallEntry.MsiexecProcessLister = savedLister;
            }
        }

        [TestMethod]
        public void ExitIfStillRunning_NothingRunning_DoesNotExit()
        {
            var called = false;

            var code = UninstallWait.ExitIfStillRunning(Array.Empty<BulkUninstallEntry>(), 1223, () => called = true, _ => called = true);

            Assert.IsFalse(called);
            Assert.AreEqual(1223, code);
        }

        [TestMethod]
        public void StillRunningNote_NamesTheWaitingTime()
        {
            StringAssert.Contains(UninstallWait.StillRunningNote(TimeSpan.FromSeconds(60)), "60 second");
        }

        [TestMethod]
        public void StopStarting_SkipsEveryWaitingEntryWhenNothingRuns()
        {
            var first = Entry("first", 2);
            var second = Entry("second", 2);
            using var task = Task(first, second);
            using var done = Watch(task);
            task.StopStarting = true;

            task.Start();

            Assert.IsTrue(done.Wait(TimeSpan.FromSeconds(30)));
            Assert.AreEqual(UninstallStatus.Skipped, first.CurrentStatus);
            Assert.AreEqual(UninstallStatus.Skipped, second.CurrentStatus);
            Assert.IsEmpty(_started);
        }
    }
}
