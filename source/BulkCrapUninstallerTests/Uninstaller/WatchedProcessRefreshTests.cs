using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     A silent NSIS uninstaller starts a copy of itself and ends at once. The run has to follow the copy.
    ///     The only processes started here are copies of the command prompt that wait briefly. No uninstaller runs.
    /// </summary>
    [TestClass]
    public class WatchedProcessRefreshTests
    {
        private readonly List<Process> _started = [];

        [TestCleanup]
        public void Cleanup()
        {
            foreach (var process in _started)
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill();
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // The process ended before the cleanup
                }
                process.Dispose();
            }
        }

        private Process Start(string arguments)
        {
            var process = Process.Start(new ProcessStartInfo("cmd.exe", arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            _started.Add(process);
            return process;
        }

        private Process StartEnded()
        {
            var process = Start("/c exit 0");
            process.WaitForExit();
            return process;
        }

        private Process StartWaiting() => Start("/c ping -n 60 127.0.0.1 >nul");

        [TestMethod]
        public void Refresh_ListsTheChildrenOfAProcessThatEndedAfterTheFirstListing()
        {
            var uninstaller = StartEnded();
            var copy = StartWaiting();
            var listings = 0;
            // The copy starts after the first listing and before the uninstaller is seen as ended
            IEnumerable<Process> ListChildren(Process process)
            {
                Assert.AreEqual(uninstaller.Id, process.Id);
                return listings++ == 0 ? [] : [copy];
            }

            var watched = BulkUninstallEntry.RefreshWatchedProcesses([uninstaller], [], ListChildren, uninstaller);

            Assert.HasCount(1, watched);
            Assert.AreEqual(copy.Id, watched[0].Id);
        }

        [TestMethod]
        public void Refresh_KeepsARunningProcessAndAddsItsChildren()
        {
            var uninstaller = StartWaiting();
            var child = StartWaiting();

            var watched = BulkUninstallEntry.RefreshWatchedProcesses([uninstaller], [],
                process => process.Id == uninstaller.Id ? [child] : []);

            CollectionAssert.AreEquivalent(new[] { uninstaller.Id, child.Id }, watched.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public void Refresh_DropsAnEndedProcessWithoutChildren()
        {
            var uninstaller = StartEnded();

            var watched = BulkUninstallEntry.RefreshWatchedProcesses([uninstaller], [], _ => []);

            Assert.IsEmpty(watched);
        }

        [TestMethod]
        public void Refresh_DoesNotWatchAProcessThatRanBeforeTheRun()
        {
            var uninstaller = StartEnded();
            var older = StartWaiting();

            var watched = BulkUninstallEntry.RefreshWatchedProcesses([uninstaller], [older.Id], _ => [older]);

            Assert.IsEmpty(watched);
        }

        [TestMethod]
        public void ListChildProcesses_AnEndedProcessStillListsTheCopyThatItStartedBeforeItEnded()
        {
            // The command prompt starts the waiting process and ends at once, like the stub of an NSIS uninstaller
            var stub = Start("/c start \"\" /b ping -n 60 127.0.0.1 >nul");
            stub.WaitForExit();

            var children = BulkUninstallEntry.ListChildProcesses(stub).ToList();
            try
            {
                Assert.IsTrue(children.Any(x => string.Equals(x.ProcessName, "ping", StringComparison.OrdinalIgnoreCase)),
                    "Children: " + string.Join(", ", children.Select(x => x.ProcessName)));
            }
            finally
            {
                foreach (var child in children)
                {
                    child.Kill();
                    child.Dispose();
                }
            }
        }
    }
}
