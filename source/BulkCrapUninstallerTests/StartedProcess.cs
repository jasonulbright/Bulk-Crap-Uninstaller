using System;
using System.ComponentModel;
using System.Diagnostics;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     A process that a test started, named by its id and its start time. Windows gives the id of a process
    ///     that ended to a new process, so the id alone can name a process that the test did not start.
    /// </summary>
    internal readonly record struct StartedProcess(int Id, DateTime StartTime)
    {
        /// <summary>Call this while the object from Process.Start is still open.</summary>
        public static StartedProcess From(Process process) => new(process.Id, process.StartTime);

        /// <summary>The process, or null when it ended. A process that only has the same id is not returned.</summary>
        public Process Open()
        {
            Process process = null;
            try
            {
                process = Process.GetProcessById(Id);
                if (process.StartTime == StartTime && !process.HasExited)
                    return process;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
            {
                // The process ended, or the id belongs to a process that this user may not read
            }

            process?.Dispose();
            return null;
        }

        public bool IsAlive()
        {
            using var process = Open();
            return process != null;
        }

        /// <summary>Stop the process and the processes that it started. Does nothing when the process ended.</summary>
        public void KillTree()
        {
            using var process = Open();
            if (process != null)
                KillTree(process);
        }

        /// <summary>
        ///     Stop a process that the test holds open, and the processes that it started. A process that ended,
        ///     or a child that could not be stopped, does not fail the test that cleans up.
        /// </summary>
        public static void KillTree(Process process)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(true);
                process.WaitForExit(5000);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or AggregateException or NotSupportedException)
            {
                // InvalidOperationException: the process ended. AggregateException: a part of the tree stayed
                Trace.WriteLine("Could not stop a process of a test: " + ex.Message);
            }
        }
    }
}
