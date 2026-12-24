using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UninstallTools.Properties;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Starts winget.exe by its full path. Output is read as UTF-8, no window is shown and no input is available,
    ///     so a prompt cannot block the run.
    /// </summary>
    public sealed class WingetRunner : IWingetRunner
    {
        private static readonly TimeSpan StreamWait = TimeSpan.FromSeconds(5);

        private readonly Func<string> _pathResolver;

        public WingetRunner() : this(WingetPathResolver.Resolve)
        {
        }

        public WingetRunner(Func<string> pathResolver)
        {
            _pathResolver = pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
        }

        /// <summary>
        ///     Full path of winget.exe, or null if it is not available to the current user.
        /// </summary>
        public string GetWingetPath()
        {
            var path = _pathResolver();
            return string.IsNullOrEmpty(path) ? null : path;
        }

        public WingetRunResult Run(IReadOnlyList<string> args, TimeSpan timeout)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));

            var path = GetWingetPath();
            if (path == null)
                throw new FileNotFoundException(WingetStrings.Winget_Error_NotFound, "winget.exe");

            var startInfo = new ProcessStartInfo(path)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            foreach (var arg in args)
                startInfo.ArgumentList.Add(arg);

            using var process = Process.Start(startInfo);
            if (process == null)
                throw new IOException(WingetStrings.Winget_Error_NotFound);

            // Nothing is ever typed into winget, closing the input makes a prompt fail instead of wait
            process.StandardInput.Close();

            // Both streams are read at the same time so that a full pipe cannot stall the process
            var stdOut = process.StandardOutput.ReadToEndAsync();
            var stdErr = process.StandardError.ReadToEndAsync();

            var timedOut = !process.WaitForExit(timeout);
            if (timedOut)
            {
                try
                {
                    process.Kill(true);
                }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or AggregateException)
                {
                    // Exited between the wait and the kill, or part of the tree could not be stopped
                    Trace.WriteLine("Failed to stop winget: " + ex.Message);
                }
                process.WaitForExit(StreamWait);
            }

            // A child that outlives winget can keep the pipes open, so the read must not wait for ever
            var streamsDone = Task.WaitAll([stdOut, stdErr], StreamWait);
            return new WingetRunResult(
                timedOut ? -1 : process.ExitCode,
                stdOut.IsCompletedSuccessfully ? stdOut.Result : string.Empty,
                stdErr.IsCompletedSuccessfully ? stdErr.Result : string.Empty,
                timedOut,
                !streamsDone);
        }
    }
}
