using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using Klocman.Extensions;
using Klocman.IO;
using Klocman.Tools;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>Makes a system restore point around an uninstall run.</summary>
    internal interface IRestorePoints
    {
        /// <summary>True when the system can make restore points.</summary>
        bool IsAvailable();

        /// <summary>Starts a restore point. False when the system refused it.</summary>
        bool TryBegin(string description, out long id);

        /// <summary>Completes the restore point that <see cref="TryBegin" /> started.</summary>
        void End(long id);
    }

    /// <summary>The restore point code of the engine, as the Windows Forms window uses it.</summary>
    internal sealed class SystemRestorePoints : IRestorePoints
    {
        /// <summary>
        ///     Minutes since the last restore point below which Windows makes no new one. The value of the
        ///     Windows Forms window.
        /// </summary>
        internal const int CreationFrequencyMinutes = 3;

        public bool IsAvailable() => SysRestore.SysRestoreAvailable();

        public bool TryBegin(string description, out long id)
        {
            return IsSuccess(SysRestore.StartRestore(description, out id, CreationFrequencyMinutes));
        }

        /// <summary>
        ///     Only the status 0 is a restore point. A positive status is an error code of Windows, for example
        ///     1058 when the service is disabled. A negative status is a failure of the call.
        /// </summary>
        internal static bool IsSuccess(int status) => status == 0;

        public void End(long id) => SysRestore.EndRestore(id);
    }

    /// <summary>One running program. <see cref="ModulePaths" /> is read only when the main file does not match.</summary>
    internal sealed record ProcessSnapshot(int Id, string Name, string? MainPath, Func<IEnumerable<string?>> ModulePaths)
    {
        /// <summary>When the program started, or null when Windows does not tell.</summary>
        public DateTime? StartTime { get; init; }
    }

    /// <summary>
    ///     Finds the programs that run from the folders of applications. It only reads the list of processes.
    ///     It stops no program.
    /// </summary>
    internal static class RunningProcessCheck
    {
        /// <summary>
        ///     The running programs that this process can read. A snapshot is valid only until the next one is
        ///     taken from the sequence.
        /// </summary>
        public static IEnumerable<ProcessSnapshot> ListProcesses()
        {
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    var snapshot = Describe(process);
                    if (snapshot != null) yield return snapshot;
                }
            }
        }

        private static ProcessSnapshot? Describe(Process process)
        {
            try
            {
                if (process.HasExited) return null;
                return new ProcessSnapshot(process.Id, process.ProcessName, process.MainModule?.FileName, () => Modules(process))
                {
                    StartTime = StartTime(process)
                };
            }
            catch (Exception ex) when (IsUnreadable(ex))
            {
                // A process of the system or of another user gives no file name
                return null;
            }
        }

        private static DateTime? StartTime(Process process)
        {
            try
            {
                return process.StartTime;
            }
            catch (Exception ex) when (IsUnreadable(ex))
            {
                return null;
            }
        }

        private static IEnumerable<string?> Modules(Process process)
        {
            try
            {
                return process.Modules.Cast<ProcessModule>().Select(x => x.FileName).ToList();
            }
            catch (Exception ex) when (IsUnreadable(ex))
            {
                return Array.Empty<string?>();
            }
        }

        private static bool IsUnreadable(Exception ex)
        {
            return ex is Win32Exception or InvalidOperationException or NotSupportedException;
        }

        /// <summary>
        ///     The programs whose main file or one of whose modules is in one of the folders. The rules are the
        ///     ones of the Windows Forms window: a drive root and a well-known folder are no filter, this
        ///     process and the programs in the system folder are not listed.
        /// </summary>
        /// <param name="windowsFolder">A program in this folder is listed and is marked as never stopped.</param>
        public static IReadOnlyList<RunningProcessInfo> Match(IEnumerable<string?> folders, IEnumerable<ProcessSnapshot> processes,
            int ownProcessId, string systemFolder, string? windowsFolder = null)
        {
            var filters = ProcessPathFilter.Prepare(folders.Where(x => !string.IsNullOrEmpty(x)).Select(x => x!));
            var found = new List<RunningProcessInfo>();
            if (filters.Length == 0) return found;

            foreach (var process in processes)
            {
                if (process.Id == ownProcessId) continue;

                var main = process.MainPath;
                if (string.IsNullOrEmpty(main)) continue;
                if (!string.IsNullOrEmpty(systemFolder) && ProcessPathFilter.IsPathInside(main, TrimSeparators(systemFolder))) continue;

                var mainInside = IsInside(main, filters);
                if (!mainInside && !process.ModulePaths().Any(x => IsInside(x, filters))) continue;

                // A program that only loaded a file from the folder can be a part of Windows, for example the
                // file manager with a shell extension. It is shown and never stopped.
                var startTime = process.StartTime;
                found.Add(new RunningProcessInfo(process.Id, process.Name, main)
                {
                    StartTime = startTime,
                    IsModuleOnly = !mainInside,
                    CanStop = mainInside && startTime.HasValue && !IsInWindowsFolder(main, windowsFolder)
                });
            }
            return found;
        }

        internal static bool IsInWindowsFolder(string path, string? windowsFolder)
        {
            return !string.IsNullOrEmpty(windowsFolder) && ProcessPathFilter.IsPathInside(path, TrimSeparators(windowsFolder));
        }

        private static string TrimSeparators(string folder)
        {
            return folder.TrimEnd('\\', '/');
        }

        private static bool IsInside(string? path, string[] filters)
        {
            if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path)) return false;
            return filters.Any(x => ProcessPathFilter.IsPathInside(path, x));
        }
    }

    /// <summary>
    ///     Stops one program that the check for running programs listed. The stop itself is the one of the
    ///     Windows Forms window: <see cref="ProcessExtensions.Kill(Process, bool)" /> without the child processes.
    /// </summary>
    internal static class ProcessStopper
    {
        /// <summary>How long a stopped program gets to end before it is reported as still running.</summary>
        internal static readonly TimeSpan ExitWait = TimeSpan.FromSeconds(5);

        /// <summary>The Steam helper needs the Steam client to remove a Steam application.</summary>
        internal const string SteamProcessName = "steam";

        public static ProcessStopResult Stop(RunningProcessInfo info)
        {
            return Stop(info, Environment.ProcessId, Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                process => process.Kill(false), ExitWait);
        }

        /// <summary>
        ///     Opens the program by its process number and stops it only when it is still the listed program:
        ///     the same file and the same start time. Windows gives the number of a program that ended to a new
        ///     program, so the number alone does not name a program.
        /// </summary>
        /// <param name="kill">Stops the process. A test passes its own.</param>
        /// <param name="windowsFolder">No program in this folder is stopped. It holds System32 and SysWOW64.</param>
        internal static ProcessStopResult Stop(RunningProcessInfo info, int ownProcessId, string windowsFolder,
            Action<Process> kill, TimeSpan exitWait)
        {
            if (info == null) throw new ArgumentNullException(nameof(info));

            ProcessStopResult Result(ProcessStopOutcome outcome, string message = "") => new(info, outcome, message);

            if (info.Id == ownProcessId) return Result(ProcessStopOutcome.Refused, Strings.Stop_OwnProgram);
            if (string.IsNullOrEmpty(info.Path) || !Path.IsPathFullyQualified(info.Path))
                return Result(ProcessStopOutcome.Refused, Strings.Stop_NotListed);
            if (RunningProcessCheck.IsInWindowsFolder(info.Path, windowsFolder))
                return Result(ProcessStopOutcome.Refused, Strings.Stop_SystemProgram);
            if (info.IsModuleOnly || !info.CanStop)
                return Result(ProcessStopOutcome.Refused, Strings.Stop_LoadsFileOnly);
            // Without the start time the process number alone names the program, and Windows uses a number again
            if (!info.StartTime.HasValue)
                return Result(ProcessStopOutcome.Refused, Strings.Stop_NoStartTime);
            if (string.Equals(info.Name, SteamProcessName, StringComparison.OrdinalIgnoreCase))
                return Result(ProcessStopOutcome.Refused, Strings.Stop_Steam);

            Process process;
            try
            {
                process = Process.GetProcessById(info.Id);
            }
            catch (ArgumentException)
            {
                return Result(ProcessStopOutcome.AlreadyEnded);
            }

            using (process)
            {
                try
                {
                    if (process.HasExited) return Result(ProcessStopOutcome.AlreadyEnded);

                    if (!string.Equals(process.MainModule?.FileName, info.Path, StringComparison.OrdinalIgnoreCase) ||
                        process.StartTime != info.StartTime.Value)
                        return Result(ProcessStopOutcome.Refused, Strings.Stop_OtherProgram);

                    kill(process);
                    return process.WaitForExit((int)exitWait.TotalMilliseconds)
                        ? Result(ProcessStopOutcome.Stopped)
                        : Result(ProcessStopOutcome.Failed, Strings.Stop_StillRuns);
                }
                catch (InvalidOperationException)
                {
                    // The program ended between two of the steps above
                    return Result(ProcessStopOutcome.AlreadyEnded);
                }
                catch (Exception ex) when (ex is Win32Exception or NotSupportedException)
                {
                    return Result(ProcessStopOutcome.Failed, ex.Message);
                }
            }
        }
    }

    /// <summary>Starts this program again with administrator rights.</summary>
    internal static class ElevatedStarter
    {
        /// <summary>The error of Windows when the user answers "No" at the prompt for administrator rights.</summary>
        internal const int ErrorCancelled = 1223;

        /// <summary>
        ///     The file of this program, or null when the process is a host that runs the program, for example
        ///     dotnet.exe. A start of the host alone does not start the program.
        /// </summary>
        public static string? OwnProgramPath()
        {
            return OwnProgramPath(Environment.ProcessPath, Assembly.GetEntryAssembly()?.GetName().Name);
        }

        internal static string? OwnProgramPath(string? processPath, string? entryAssemblyName)
        {
            if (string.IsNullOrEmpty(processPath) || string.IsNullOrEmpty(entryAssemblyName)) return null;
            if (!Path.IsPathFullyQualified(processPath)) return null;
            return string.Equals(Path.GetFileNameWithoutExtension(processPath), entryAssemblyName, StringComparison.OrdinalIgnoreCase)
                ? processPath
                : null;
        }

        /// <returns>Null when the program started. The reason when it did not.</returns>
        public static string? Start(string programPath)
        {
            try
            {
                using var process = Process.Start(CreateStartInfo(programPath));
                return null;
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                return Strings.Restart_Cancelled;
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
            {
                return ex.Message;
            }
        }

        /// <summary>
        ///     The start data: the full path of the program file with the verb that asks Windows for
        ///     administrator rights. The only argument is the language switch, and only when the window was started with it.
        /// </summary>
        /// <exception cref="IOException">The path is not a full path of a file that exists.</exception>
        internal static ProcessStartInfo CreateStartInfo(string programPath)
        {
            if (string.IsNullOrEmpty(programPath) || !Path.IsPathFullyQualified(programPath) || !File.Exists(programPath))
                throw new IOException(Strings.Restart_NoProgramFile);

            return new ProcessStartInfo(programPath)
            {
                UseShellExecute = true,
                Verb = "runas",
                // The name was checked by UiLanguage.Find, so it holds no space or quote
                Arguments = UiLanguage.ExplicitName is { } name ? UiLanguage.CultureSwitch + "=" + name : string.Empty,
                WorkingDirectory = Path.GetDirectoryName(programPath) ?? string.Empty
            };
        }
    }

    /// <summary>Runs one command of the user before or after an uninstall.</summary>
    internal static class ExternalCommandRunner
    {
        /// <summary>
        ///     Starts the command and waits until it ends. The program of the command is found with the rules of
        ///     <see cref="ExternalCommands.ResolveFile" />: a full path, or a name in the system folders and the
        ///     full paths of PATH. A cancel ends the wait. The command is not stopped.
        /// </summary>
        /// <returns>Null when the command ran. The reason when it did not start or the wait was cancelled.</returns>
        public static string? Run(string commandLine, CancellationToken cancellationToken)
        {
            try
            {
                using var process = Process.Start(CreateStartInfo(commandLine));
                if (process == null) return Strings.Commands_NotStarted;

                while (!process.WaitForExit(200))
                {
                    if (cancellationToken.IsCancellationRequested) return Strings.Commands_LeftRunning;
                }
                return null;
            }
            catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException or FormatException
                                           or ArgumentException or UnauthorizedAccessException)
            {
                return ex.Message;
            }
        }

        /// <summary>
        ///     The start data of a command. The shell is not used: only a program file starts, and a document is
        ///     never opened by its file association.
        /// </summary>
        /// <exception cref="IOException">The program of the command was not found.</exception>
        internal static ProcessStartInfo CreateStartInfo(string commandLine)
        {
            var command = ProcessTools.SeparateArgsFromCommand(commandLine);
            var file = ExternalCommands.ResolveFile(command.FileName) ?? throw new IOException(Strings.Commands_FileNotFound);
            return new ProcessStartInfo(file, command.Arguments ?? string.Empty) { UseShellExecute = false };
        }
    }

    /// <summary>
    ///     The parts of the uninstall service that reach the system outside the uninstall task. A test replaces
    ///     them, so that it makes no restore point, starts no command, reads no process list, stops no program
    ///     and starts no program.
    /// </summary>
    internal sealed class EngineSeams
    {
        public IRestorePoints RestorePoints { get; init; } = new SystemRestorePoints();

        /// <summary>Runs one command line. Returns null, or the reason that it did not run.</summary>
        public Func<string, CancellationToken, string?> RunCommand { get; init; } = ExternalCommandRunner.Run;

        public Func<IEnumerable<ProcessSnapshot>> ListProcesses { get; init; } = RunningProcessCheck.ListProcesses;

        /// <summary>Stops one listed program.</summary>
        public Func<RunningProcessInfo, ProcessStopResult> StopProcess { get; init; } = ProcessStopper.Stop;

        /// <summary>The file that starts this program again, or null when there is none.</summary>
        public Func<string?> OwnProgramPath { get; init; } = ElevatedStarter.OwnProgramPath;

        /// <summary>Starts the program file with administrator rights. Returns null, or the reason that it did not start.</summary>
        public Func<string, string?> StartElevated { get; init; } = ElevatedStarter.Start;

        /// <summary>The security identifier of the user that runs the program, or null when it is not known.</summary>
        public Func<string?> CurrentUserSid { get; init; } = () =>
        {
            using var identity = WindowsIdentity.GetCurrent();
            return identity.User?.Value;
        };
    }
}
