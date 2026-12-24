/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Diagnostics;
using System.IO;
using Klocman.Tools;
using UninstallTools.Uninstaller;

namespace UninstallTools.Junk.Containers
{
    public class RunProcessJunk : JunkResultBase
    {
        public ProcessStartCommand ProcessToStart { get; }

        /// <summary>
        ///     Starts the process. Tests replace it so that no window opens.
        /// </summary>
        internal static Func<ProcessStartInfo, Process> ProcessStarter { get; set; } = Process.Start;

        private readonly string _junkName;

        public RunProcessJunk(ApplicationUninstallerEntry application, IJunkCreator source, ProcessStartCommand processToStart, string junkName) : base(application, source)
        {
            _junkName = junkName;
            ProcessToStart = processToStart;
        }

        public override void Backup(string backupDirectory)
        {

        }

        /// <exception cref="IOException">The process ended with an exit code that is not a success.</exception>
        public override void Delete()
        {
            try
            {
                var info = ProcessToStart.ToProcessStartInfo();
                info.WindowStyle = ProcessWindowStyle.Minimized;
                info.UseShellExecute = true;
                using var process = ProcessStarter(info);
                if (process == null)
                    return;

                process.WaitForExit();
                var exitCode = process.ExitCode;
                // 3010 and 1641 only ask for a restart
                if (exitCode != 0 && BulkUninstallEntry.GetRestartNote(exitCode) == null)
                    throw new IOException($"The command exited with code {exitCode}: {ProcessToStart}");
            }
            catch (SystemException ex)
            {
                Trace.WriteLine($"Failed to delete junk {GetDisplayName()} - {ex}");
                throw;
            }
        }

        public override string GetDisplayName()
        {
            return $"{_junkName} ({ProcessToStart})";
        }

        public override void Open()
        {
            try
            {
                WindowsTools.OpenExplorerFocusedOnObject(ProcessToStart.FileName);
            }
            catch (SystemException ex)
            {
                UninstallToolsGlobalConfig.ReportError(ex);
            }
        }
    }
}