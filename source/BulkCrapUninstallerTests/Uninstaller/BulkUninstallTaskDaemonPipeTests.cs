using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     The daemon is never started. A fake writer takes the place of the pipe to it.
    /// </summary>
    [TestClass]
    public class BulkUninstallTaskDaemonPipeTests
    {
        private static BulkUninstallTask NewTask()
        {
            var entry = new BulkUninstallEntry(new ApplicationUninstallerEntry { RawDisplayName = "Fixture" }, true, UninstallStatus.Waiting);
            return new BulkUninstallTask([entry], new BulkUninstallConfiguration(false, true, false, true, true));
        }

        private sealed class BrokenPipeWriter : TextWriter
        {
            public int Writes;
            public bool Disposed;
            public override Encoding Encoding => Encoding.UTF8;

            public override void WriteLine(string value)
            {
                Writes++;
                throw new IOException("The pipe is being closed.");
            }

            protected override void Dispose(bool disposing)
            {
                Disposed = true;
                // Closing a broken pipe can fail as well
                throw new IOException("The pipe is being closed.");
            }
        }

        private sealed class OverlapDetectingWriter : TextWriter
        {
            private int _inside;
            public int Overlaps;
            public int Lines;
            public override Encoding Encoding => Encoding.UTF8;

            public override void WriteLine(string value)
            {
                if (Interlocked.Increment(ref _inside) > 1)
                    Interlocked.Increment(ref Overlaps);
                Thread.Sleep(2);
                Interlocked.Increment(ref Lines);
                Interlocked.Decrement(ref _inside);
            }
        }

        [TestMethod]
        public void BrokenPipe_DoesNotThrowAndDropsTheDaemon()
        {
            var task = NewTask();
            var writer = new BrokenPipeWriter();
            task.AttachDaemonWriter(writer);

            task.SendProcessesToWatchToDeamon([1, 2, 3]);
            task.SendProcessesToWatchToDeamon([4]);

            Assert.AreEqual(1, writer.Writes, "The failed writer is not used again.");
            Assert.IsTrue(writer.Disposed);
        }

        [TestMethod]
        public void StopAfterTheConnectionWasDropped_StopsTheDaemonProcessAtOnce()
        {
            // A command prompt that waits stands in for the daemon
            var daemon = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c ping -n 30 127.0.0.1 >nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            try
            {
                var task = NewTask();
                task.AttachDaemonProcess(daemon);
                task.AttachDaemonWriter(new BrokenPipeWriter());
                task.SendProcessesToWatchToDeamon([1]);

                var sw = System.Diagnostics.Stopwatch.StartNew();
                task.StopAutomationDaemon();

                Assert.IsLessThan(5, sw.Elapsed.TotalSeconds);
                Assert.IsTrue(daemon.WaitForExit(5000), "The daemon process should be stopped.");
            }
            finally
            {
                if (!daemon.HasExited)
                    daemon.Kill(true);
                daemon.Dispose();
            }
        }

        [TestMethod]
        public void SendDuringStop_IsNotBlockedByTheWaitForTheDaemon()
        {
            var daemon = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c ping -n 30 127.0.0.1 >nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            try
            {
                var task = NewTask();
                task.AttachDaemonProcess(daemon);
                task.AttachDaemonWriter(new StringWriter());

                // The daemon does not exit after "stop", so the stop waits for it
                var stopping = Task.Run(task.StopAutomationDaemon);
                Thread.Sleep(500);

                var sw = System.Diagnostics.Stopwatch.StartNew();
                task.SendProcessesToWatchToDeamon([1]);

                Assert.IsLessThan(2, sw.Elapsed.TotalSeconds);
                Assert.IsFalse(stopping.IsCompleted, "The stop should still be waiting.");
                stopping.Wait();
            }
            finally
            {
                if (!daemon.HasExited)
                    daemon.Kill(true);
                daemon.Dispose();
            }
        }

        [TestMethod]
        public void ClosedWriter_DoesNotThrow()
        {
            var task = NewTask();
            var writer = new StreamWriter(new MemoryStream());
            writer.Dispose();
            task.AttachDaemonWriter(writer);

            task.SendProcessesToWatchToDeamon([1]);
        }

        [TestMethod]
        public void WithoutDaemon_DoesNothing()
        {
            NewTask().SendProcessesToWatchToDeamon([1, 2]);
        }

        [TestMethod]
        public void Writes_AreWrittenOneLineEach()
        {
            var task = NewTask();
            var buffer = new StringWriter();
            task.AttachDaemonWriter(buffer);

            task.SendProcessesToWatchToDeamon([10, 20]);

            Assert.AreEqual("10" + Environment.NewLine + "20" + Environment.NewLine, buffer.ToString());
        }

        [TestMethod]
        public void ConcurrentSends_DoNotOverlap()
        {
            var task = NewTask();
            var writer = new OverlapDetectingWriter();
            task.AttachDaemonWriter(writer);

            var senders = new List<Task>();
            for (var t = 0; t < 4; t++)
            {
                var id = t;
                senders.Add(Task.Run(() =>
                {
                    for (var i = 0; i < 20; i++)
                        task.SendProcessesToWatchToDeamon([id * 100 + i]);
                }));
            }
            Task.WaitAll([.. senders]);

            Assert.AreEqual(0, writer.Overlaps);
            Assert.AreEqual(80, writer.Lines);
        }
    }
}
