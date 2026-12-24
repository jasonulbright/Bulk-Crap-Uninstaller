using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UninstallTools.Uninstaller;

namespace BCU_console
{
    /// <summary>Waits for an uninstall task and applies the Ctrl+C policy to it.</summary>
    internal static class UninstallWait
    {
        /// <summary>How long a running uninstaller may keep going after Ctrl+C before the console stops waiting for it.</summary>
        public static readonly TimeSpan DefaultGrace = TimeSpan.FromSeconds(60);

        /// <summary>
        ///     Wait until the task finishes. When a cancel is requested the waiting entries are skipped and the
        ///     running ones get <paramref name="grace" /> to finish. A running uninstaller is never stopped: when the
        ///     time is up the task is abandoned, and the entries that still run are returned so that they can be reported.
        /// </summary>
        /// <param name="done">Set when the task is finished.</param>
        /// <returns>The entries that were still running when the console stopped waiting. Empty if all finished.</returns>
        public static IReadOnlyList<BulkUninstallEntry> Run(BulkUninstallTask task, ManualResetEventSlim done,
            Func<bool> cancelRequested, TimeSpan grace, TimeSpan poll)
        {
            while (!done.Wait(poll))
            {
                if (cancelRequested())
                    break;
            }
            if (done.IsSet)
                return Array.Empty<BulkUninstallEntry>();

            task.StopStarting = true;
            if (done.Wait(grace))
                return Array.Empty<BulkUninstallEntry>();

            var stillRunning = task.AllUninstallersList.Where(x => x.IsRunning).ToList();

            // Abandon the task so that its worker ends. The processes of the uninstallers go on without it
            task.Aborted = true;
            done.Wait(TimeSpan.FromSeconds(10));
            return stillRunning;
        }

        public static string StillRunningNote(TimeSpan grace) =>
            $"Still running when the console stopped waiting after {grace.TotalSeconds:0} second(s). It was not stopped and may still finish or fail on its own.";
    }
}
