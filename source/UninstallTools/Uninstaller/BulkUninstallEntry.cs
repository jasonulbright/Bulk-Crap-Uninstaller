/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Klocman.Extensions;
using Klocman.IO;
using Klocman.Tools;
using UninstallTools.Factory;
using UninstallTools.Junk;
using UninstallTools.Properties;
using UninstallTools.Winget;

namespace UninstallTools.Uninstaller
{
    public class BulkUninstallEntry
    {
        // The texts of the errors that the engine reports in English. The user interface shows them in its own
        // language by these constants.
        public const string NotStartedMessage = "The uninstaller did not start.";
        public const string ExitCodeFileNotFoundMessage =
            "The system cannot find the file specified. Indicates that the file can not be found in specified location.";
        public const string ExitCodePathNotFoundMessage =
            "The system cannot find the path specified. Indicates that the specified path can not be found.";
        public const string ExitCodeAccessDeniedMessage =
            "Access is denied. Indicates that user has no access right to specified resource.";
        public const string ExitCodeNotRecognizedMessage =
            "Program is not recognized as an internal or external command, operable program or batch file.";
        public const string ExitCodePerUserWindowsAppMessage =
            "0x80070032 - This app is part of Windows and cannot be uninstalled on a per-user basis.";

        private static readonly string[] NamesOfIgnoredProcesses =
            WindowsTools.GetInstalledWebBrowsers().Select(s =>
            {
                try
                {
                    return Path.GetFileNameWithoutExtension(s);
                }
                catch (ArgumentException)
                {
                    try
                    {
                        var dash = s.LastIndexOf('\\');
                        return s.Substring(dash + 1, s.LastIndexOf('.') - dash - 1);
                    }
                    catch
                    {
                        return null;
                    }
                }
            }).Where(x => !string.IsNullOrEmpty(x)).Concat(new[] { "explorer" }).Distinct().ToArray();

        /// <summary>
        ///     Lists the msiexec processes whose children are waited for. Replaceable so that tests do not depend on the machine.
        /// </summary>
        internal static Func<Process[]> MsiexecProcessLister { get; set; } = () => Process.GetProcessesByName("msiexec");

        /// <summary>
        ///     Lists the products that Windows Installer knows. Null if the list could not be read to its end.
        ///     Replaceable so that tests do not depend on the machine.
        /// </summary>
        internal static Func<IReadOnlyCollection<Guid>> MsiProductLister { get; set; } =
            () => MsiTools.TryMsiEnumProducts(out var products) ? products : null;

        /// <summary>
        ///     An entry counts as already uninstalled only if it has a product code and a complete product list
        ///     does not hold that code. An entry without a product code, for example one that names an .msi file,
        ///     is in no product list, and a failed or empty list says nothing about any product.
        /// </summary>
        internal static bool IsMsiProductKnownAbsent(Guid productCode, IReadOnlyCollection<Guid> installedProducts)
        {
            return productCode != Guid.Empty && installedProducts != null && installedProducts.Count > 0 &&
                   !installedProducts.Contains(productCode);
        }

        /// <summary>Whether the uninstall key of the entry exists. Replaceable so that tests do not read the registry.</summary>
        internal static Func<ApplicationUninstallerEntry, bool> UninstallKeyChecker { get; set; } = entry => entry.RegKeyStillExists();

        internal const string MsiStillInstalledMessage =
            "Windows Installer returned the exit code 0, but the product is still installed. " +
            "Windows Installer removes nothing when another product still needs this one, for example the bundle that installed it. " +
            "Uninstall that product first.";

        /// <summary>
        ///     The error of an MSI uninstall that returned 0 and removed nothing, or null. Windows Installer returns
        ///     0 when a dependency check of the package skips the removal, so the exit code alone does not show
        ///     that the product is gone. The product list decides. When the list cannot be read, the uninstall key does.
        /// </summary>
        /// <param name="uninstallString">The command that was run.</param>
        /// <param name="wingetRan">True when winget ran the uninstall: its exit code is not the code of msiexec.</param>
        internal static string GetMsiNotRemovedError(ApplicationUninstallerEntry entry, string uninstallString, bool wingetRan,
            IReadOnlyCollection<Guid> installedProducts)
        {
            if (wingetRan || entry == null || entry.UninstallerKind != UninstallerType.Msiexec ||
                entry.BundleProviderKey == Guid.Empty)
                return null;

            // An entry with a product code and no registered command is run with a command made from the code
            if (!string.IsNullOrEmpty(uninstallString) && !ApplicationEntryTools.PathPointsToMsiExec(uninstallString))
                return null;

            // A product list that is empty or was not read to its end says nothing about any product
            var stillInstalled = installedProducts != null && installedProducts.Count > 0
                ? installedProducts.Contains(entry.BundleProviderKey)
                : entry.IsRegistered && !string.IsNullOrEmpty(entry.RegistryPath) && UninstallKeyChecker(entry);

            return stillInstalled ? MsiStillInstalledMessage : null;
        }

        /// <param name="MainModulePath">Full path of the program file of the process, or null when it cannot be read.</param>
        internal sealed record RunningProcess(int Id, string Name, string MainModulePath);

        /// <summary>Lists the processes of this computer. Replaceable so that tests do not depend on the machine.</summary>
        internal static Func<IReadOnlyList<RunningProcess>> RunningProcessLister { get; set; } = ListRunningProcesses;

        private static IReadOnlyList<RunningProcess> ListRunningProcesses()
        {
            var results = new List<RunningProcess>();
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        results.Add(new RunningProcess(process.Id, process.ProcessName, process.MainModule?.FileName));
                    }
                    catch
                    {
                        // A process that ended, or that this user may not read, is not named in the message
                    }
                }
            }
            return results;
        }

        /// <summary>
        ///     A sentence that names the programs of the application that were running before its uninstaller
        ///     started and still run, or null when there is none. A program is found by the folder of its file
        ///     (the trusted install location of the entry), never by its name. The processes are only named.
        ///     They are not stopped: they hold work of the user, and a browser of the same name can belong to
        ///     another installation.
        /// </summary>
        /// <param name="startedBefore">The ids of the processes that ran before the uninstaller started.</param>
        internal static string GetRunningApplicationNote(ApplicationUninstallerEntry entry, IEnumerable<RunningProcess> processes,
            ICollection<int> startedBefore)
        {
            if (entry == null || processes == null || startedBefore == null)
                return null;

            var filters = GetProcessFilters(entry);
            if (filters.Length == 0)
                return null;

            var running = processes
                .Where(x => x != null && startedBefore.Contains(x.Id) && !string.IsNullOrEmpty(x.MainModulePath)
                            && filters.Any(filter => ProcessPathFilter.IsPathInside(x.MainModulePath, filter)))
                .ToList();
            if (running.Count == 0)
                return null;

            var names = running.GroupBy(x => Path.GetFileName(x.MainModulePath), StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(x => x.Count()).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.Count() == 1 ? x.Key : $"{x.Key} ({x.Count()} processes)");

            return $"The application is still running from \"{entry.InstallLocation.Trim().Trim('"').TrimEnd('\\', '/')}\": {string.Join(", ", names)}. " +
                   "Close the application and run the uninstall again. BCU does not stop the processes of an application.";
        }

        /// <summary>
        ///     The error of an uninstaller that did no work for the time of the stall limit and was stopped. It names
        ///     the running programs of the application, because an uninstaller that waits for them to end looks the same.
        /// </summary>
        internal static string GetTimedOutMessage(ApplicationUninstallerEntry entry, ICollection<int> startedBefore)
        {
            string note = null;
            try
            {
                note = GetRunningApplicationNote(entry, RunningProcessLister(), startedBefore);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("Failed to list the running processes: " + ex.Message);
            }

            return note == null
                ? Localisation.UninstallError_UninstallerTimedOut
                : Localisation.UninstallError_UninstallerTimedOut + ". " + note;
        }

        private readonly object _operationLock = new();

        private readonly Dictionary<string, PerfCounterEntry> _perfCounterBuffer = new();

        private bool _canRetry = true;

        // Set after winget refused this entry. The next run uses the uninstaller that the entry registered itself.
        private bool _skipWinget;
        private string _wingetRefusal;
        private volatile SkipCurrentLevel _skipLevel = SkipCurrentLevel.None;
        private Thread _worker;

        public BulkUninstallEntry(ApplicationUninstallerEntry uninstallerEntry, bool isSilentPossible,
            UninstallStatus startingStatus)
        {
            CurrentStatus = startingStatus;
            IsSilentPossible = isSilentPossible;
            UninstallerEntry = uninstallerEntry;
        }

        public Exception CurrentError { get; private set; }

        /// <summary>
        ///     The files and folders that the delete of the application folder left behind, with the reason for
        ///     each. Empty unless an application that is removed by deleting its folder failed in this way.
        /// </summary>
        public IReadOnlyList<DeleteFailure> FailedItems { get; private set; } = Array.Empty<DeleteFailure>();

        /// <summary>
        ///     Message for a completed uninstall that needs the user to act, for example to restart the computer.
        ///     Null if there is nothing to add.
        /// </summary>
        public string CompletionNote { get; internal set; }

        public UninstallStatus CurrentStatus { get; private set; }

        public bool Finished { get; private set; }

        public int Id { get; internal set; }

        public bool IsRunning
        {
            get
            {
                lock (_operationLock)
                    return _worker != null && _worker.IsAlive;
            }
        }

        public bool IsSilentPossible { get; set; }

        public ApplicationUninstallerEntry UninstallerEntry { get; }

        private static void KillProcesses(IEnumerable<Process> processes)
        {
            foreach (var process in processes)
            {
                try
                {
                    process.Kill();
                }
                catch (InvalidOperationException)
                {
                }
                catch (Win32Exception)
                {
                }
            }
        }

        public void Reset()
        {
            //bug handle already running
            CurrentError = null;
            FailedItems = Array.Empty<DeleteFailure>();
            CompletionNote = null;
            _skipLevel = SkipCurrentLevel.None;
            _skipWinget = false;
            _wingetRefusal = null;
            CurrentStatus = UninstallStatus.Waiting;
            Finished = false;
        }

        /// <summary>
        ///     Skip only if the worker has not started this entry.
        /// </summary>
        internal bool TrySkipQueued()
        {
            lock (_operationLock)
            {
                if (Finished || IsRunning || CurrentStatus != UninstallStatus.Waiting) return false;
                CurrentStatus = UninstallStatus.Skipped;
                return true;
            }
        }

        internal void RunUninstaller(RunUninstallerOptions options)
        {
            lock (_operationLock)
            {
                if (Finished || IsRunning || CurrentStatus != UninstallStatus.Waiting)
                    return;

                if (UninstallerEntry.IsRegistered && !UninstallerEntry.RegKeyStillExists())
                {
                    CurrentStatus = UninstallStatus.Completed;
                    Finished = true;
                    return;
                }

                if ((_skipWinget || !WingetFallback.IsPreferredPortable(UninstallerEntry)) &&
                    SimpleDeleteGuard.GetRefusalReason(UninstallerEntry) is { } refusal)
                {
                    // Nothing is started. The entry shows the reason next to its status.
                    CurrentStatus = UninstallStatus.Skipped;
                    CurrentError = new NoWayToUninstallException(refusal);
                    Finished = true;
                    return;
                }

                if (UninstallerEntry.UninstallerKind == UninstallerType.Msiexec)
                {
                    var uninstallString = IsSilentPossible && UninstallerEntry.QuietUninstallPossible
                        ? UninstallerEntry.QuietUninstallString
                        : UninstallerEntry.UninstallString;

                    // Always reenumerate products in case any were uninstalled
                    if (ApplicationEntryTools.PathPointsToMsiExec(uninstallString) &&
                        IsMsiProductKnownAbsent(UninstallerEntry.BundleProviderKey, MsiProductLister()))
                    {
                        CurrentStatus = UninstallStatus.Completed;
                        Finished = true;
                        return;
                    }
                }

                CurrentStatus = UninstallStatus.Uninstalling;

                try
                {
                    // A level that arrived while the previous run was ending belongs to that run
                    _skipLevel = SkipCurrentLevel.None;
                    _worker = new Thread(UninstallThread) { Name = "RunBulkUninstall_Worker", IsBackground = false };
                    _worker.Start(options);
                }
                catch (Exception ex)
                {
                    // The caller is the worker thread of the task. The entry reports the failure, and the
                    // task goes on with the other entries
                    CurrentStatus = UninstallStatus.Failed;
                    CurrentError = ex;
                    Finished = true;
                }
            }
        }

        /// <summary>
        ///     Give an entry that waits for its run the result Failed with <paramref name="error" />. The task
        ///     calls this when it stops because of an error. An entry that runs or has a result is not changed.
        /// </summary>
        internal void FailIfNotStarted(Exception error)
        {
            lock (_operationLock)
            {
                if (Finished || IsRunning)
                    return;

                if (CurrentStatus != UninstallStatus.Waiting && CurrentStatus != UninstallStatus.Paused)
                    return;

                CurrentStatus = UninstallStatus.Failed;
                CurrentError = error;
                Finished = true;
            }
        }

        internal static bool WasRemovedAfterUnknownStart(ApplicationUninstallerEntry entry)
        {
            return entry.IsRegistered && !entry.RegKeyStillExists();
        }

        public void SkipWaiting(bool terminate)
        {
            lock (_operationLock)
            {
                if (Finished)
                    return;

                if (!IsRunning && (CurrentStatus == UninstallStatus.Waiting || CurrentStatus == UninstallStatus.Paused))
                {
                    // Nothing is running, so there is nothing for the skip level to apply to. A level left
                    // behind would end the next run of this entry as soon as it starts.
                    CurrentStatus = UninstallStatus.Skipped;
                    return;
                }

                // Do not allow skipping of Msiexec uninstallers because they will hold up the rest of Msiexec uninstallers in the task
                if (CurrentStatus == UninstallStatus.Uninstalling &&
                    UninstallerEntry.UninstallerKind == UninstallerType.Msiexec &&
                    !terminate)
                    return;

                if (IsRunning)
                    _skipLevel = terminate ? SkipCurrentLevel.Terminate : SkipCurrentLevel.Skip;
            }
        }

        /// <summary>
        /// Try to mark this entry as finished. If it is running and can't be safely skipped, mark it for termination instead.
        /// Do not use unless the entry was uninstalled externally.
        /// </summary>
        public void ForceFinished()
        {
            lock (_operationLock)
            {
                if (Finished)
                    return;

                if (IsRunning)
                {
                    // Do not allow skipping of Msiexec uninstallers because they will hold up the rest of Msiexec uninstallers in the task
                    if (CurrentStatus == UninstallStatus.Uninstalling &&
                        UninstallerEntry.UninstallerKind == UninstallerType.Msiexec)
                    {
                        SkipWaiting(true);
                        return;
                    }
                }

                CurrentStatus = UninstallStatus.Completed;
                Finished = true;
            }
        }

        public enum UninstallerActivity
        {
            /// <summary>No process could be measured.</summary>
            Unknown,
            /// <summary>Low CPU and low I/O.</summary>
            Idle,
            /// <summary>Some CPU use but no I/O. A process waiting at a prompt can look like this.</summary>
            CpuWithoutIo,
            /// <summary>Significant I/O.</summary>
            Working
        }

        /// <summary>Idle samples, about one second each, after which the uninstaller is considered stalled.</summary>
        internal const int IdleSampleLimit = 60;

        // Use 1% for CPU and 10KB for I/O. Disk I/O bytes do not count file deletes or registry work, so CPU use alone is never a kill reason.
        internal static UninstallerActivity ClassifyActivity(float cpuPercent, float ioBytesPerSecond)
        {
            if (ioBytesPerSecond > 10240)
                return UninstallerActivity.Working;

            return cpuPercent > 1 ? UninstallerActivity.CpuWithoutIo : UninstallerActivity.Idle;
        }

        /// <summary>
        /// The uninstaller is working if any of its processes is working. Otherwise CPU use without I/O outweighs idleness.
        /// </summary>
        internal static UninstallerActivity CombineActivity(IEnumerable<UninstallerActivity> processActivities)
        {
            var result = UninstallerActivity.Unknown;
            foreach (var activity in processActivities)
            {
                if (activity == UninstallerActivity.Working)
                    return activity;
                if (activity > result)
                    result = activity;
            }
            return result;
        }

        /// <summary>
        /// Counts consecutive samples without progress. Only real work resets the count. Idle samples add to it.
        /// Samples with CPU use but no I/O leave it unchanged, so a process that flickers around the idle threshold is still caught.
        /// </summary>
        internal static int NextIdleCount(int currentCount, UninstallerActivity activity)
        {
            switch (activity)
            {
                case UninstallerActivity.Working:
                    return 0;
                case UninstallerActivity.Idle:
                    return currentCount + 1;
                default:
                    return currentCount;
            }
        }

        internal static bool IsStalled(int idleSamples)
        {
            return idleSamples > IdleSampleLimit;
        }

        /// <summary>
        ///     Classifies what the uninstaller is doing. Blocks for 1000ms to gather data.
        /// </summary>
        private UninstallerActivity TestUninstallerForStalls(IEnumerable<string> childProcesses)
        {
            var childProcessNames = childProcesses as IList<string> ?? childProcesses.ToList();

            foreach (var perfCounterEntry in _perfCounterBuffer.ToList())
            {
                if (!childProcessNames.Contains(perfCounterEntry.Key))
                {
                    _perfCounterBuffer.Remove(perfCounterEntry.Key);
                    perfCounterEntry.Value.Dispose();
                }
            }

            foreach (var childProcessName in childProcessNames)
            {
                PerformanceCounter[] perfCounters = null;
                try
                {
                    perfCounters = new[]
                    {
                        new PerformanceCounter("Process", "% Processor Time", childProcessName, true),
                        new PerformanceCounter("Process", "IO Data Bytes/sec", childProcessName, true)
                    };
                    // Important to NextSample now, they will collect data when we sleep
                    _perfCounterBuffer.Add(childProcessName, new PerfCounterEntry(
                        perfCounters, new[] { perfCounters[0].NextSample(), perfCounters[1].NextSample() }));
                }
                catch
                {
                    // Ignore errors caused by counters derping
                    if (perfCounters != null && perfCounters.Length == 2)
                    {
                        perfCounters[0].Dispose();
                        perfCounters[1].Dispose();
                    }
                }
            }

            // Let the counters gather some data
            Thread.Sleep(1100);

            var activities = new List<UninstallerActivity>();

            foreach (var perfCounterEntry in _perfCounterBuffer.ToList())
            {
                try
                {
                    var new0 = perfCounterEntry.Value.Counter[0].NextSample();
                    var new1 = perfCounterEntry.Value.Counter[1].NextSample();
                    var c0 = CounterSample.Calculate(perfCounterEntry.Value.Sample[0], new0);
                    var c1 = CounterSample.Calculate(perfCounterEntry.Value.Sample[1], new1);
                    perfCounterEntry.Value.Sample[0] = new0;
                    perfCounterEntry.Value.Sample[1] = new1;

                    Debug.WriteLine("CPU " + c0 + "%, IO " + c1 + "B");

                    var activity = ClassifyActivity(c0, c1);
                    activities.Add(activity);

                    if (activity == UninstallerActivity.Working)
                        break;
                }
                catch
                {
                    perfCounterEntry.Value.Dispose();
                    _perfCounterBuffer.Remove(perfCounterEntry.Key);
                }
            }

            return CombineActivity(activities);
        }

        /// <summary>
        ///     Winget exit codes that only ask for a restart are not failures.
        /// </summary>
        /// <returns>Note to show with the completed uninstall, for example that a restart is required. Null if none.</returns>
        /// <exception cref="IOException">winget reported a failure.</exception>
        internal static string ThrowIfWingetFailed(int exitCode)
        {
            if (!WingetExitCodes.IsSuccess(exitCode))
                throw new IOException(WingetExitCodes.GetMessageWithCode(exitCode));

            return WingetExitCodes.Classify(exitCode) == WingetExitCode.RebootRequiredToFinish
                ? WingetExitCodes.GetMessageWithCode(exitCode)
                : null;
        }

        /// <summary>
        ///     3010 ERROR_SUCCESS_REBOOT_REQUIRED and 1641 ERROR_SUCCESS_REBOOT_INITIATED are used by MSI, Inno Setup,
        ///     Chocolatey and others to report a finished uninstall that needs a restart.
        /// </summary>
        /// <returns>Note to show with the completed uninstall. Null if the exit code is not one of these.</returns>
        internal static string GetRestartNote(int exitCode)
        {
            return exitCode == 3010 || exitCode == 1641
                ? WingetStrings.Winget_Error_RebootRequired + " (" + exitCode + ")"
                : null;
        }

        /// <summary>
        ///     0xC000013A, the process ended because of CTRL+C, CTRL+Break or a closed console window.
        /// </summary>
        private const int TerminatedByUser = -1073741510;

        /// <summary>Exit code of the folder delete helper when one or more items are left.</summary>
        internal const int SimpleDeleteFailedCode = 161;

        /// <summary>
        /// True when a non-zero exit code is the success code of the entry's own uninstaller: 19 from the installer
        /// of Chromium. False when winget ran the uninstall, because the code is then the code of winget, and for
        /// a code that has a general meaning (restart needed, stopped by the user).
        /// </summary>
        internal static bool IsSuccessCodeOfOwnUninstaller(ApplicationUninstallerEntry entry, int exitCode, bool wingetRan)
        {
            if (wingetRan || entry == null || exitCode == TerminatedByUser || GetRestartNote(exitCode) != null)
                return false;

            return exitCode == Factory.InfoAdders.PredefinedAppQuietUninstallStringGenerator.ChromiumUninstallSuccessful
                   && Factory.InfoAdders.PredefinedAppQuietUninstallStringGenerator.IsChromiumUninstallCommand(entry.UninstallString);
        }

        // The status text holds this many items. FailedItems holds all of them.
        internal const int ShownFailedItems = 5;

        /// <summary>The items that the folder delete helper reported for this application. The report is used once.</summary>
        private IReadOnlyList<DeleteFailure> TakeSimpleDeleteFailures()
        {
            var reportPath = DeleteFailureReport.GetReportPath(UninstallerEntry.InstallLocation);
            var failures = DeleteFailureReport.Read(reportPath);
            DeleteFailureReport.Clear(reportPath);
            return failures;
        }

        internal void UninstallThread(object parameters)
        {
            if (parameters is not RunUninstallerOptions options)
            {
                // Nothing can run without options, and the finished state keeps the task from waiting for this entry
                CurrentStatus = UninstallStatus.Failed;
                CurrentError = new ArgumentException("The uninstall options are missing.", nameof(parameters));
                Finished = true;
                return;
            }

            // A list of an earlier run does not describe this run
            FailedItems = Array.Empty<DeleteFailure>();

            Exception error = null;
            var retry = false;
            var useOwnUninstaller = false;
            var startAgain = false;
            var started = false;
            Process runProcess = null;
            try
            {
                var processSnapshot = Process.GetProcesses().Select(x => x.Id).ToArray();

                // Only the retry runs the command unchanged (safe mode). The first run uses the changed command.
                using (var uninstaller = UninstallManager.RunUninstaller(UninstallerEntry, options.PreferQuiet,
                           options.Simulate, !_canRetry, !_skipWinget, out var usedWinget, true, options.QuietOnly))
                {
                    if (uninstaller == null)
                    {
                        // Null is expected during simulation. A command that the shell handed to a running
                        // process also gives no process, so the registry decides whether the uninstall happened.
                        if (options.Simulate || WasRemovedAfterUnknownStart(UninstallerEntry)) return;
                        throw new IOException(NotStartedMessage);
                    }
                    started = true;
                    runProcess = uninstaller;

                    if (options.PreferQuiet && UninstallerEntry.QuietUninstallPossible)
                    {
                        try
                        {
                            uninstaller.PriorityClass = ProcessPriorityClass.BelowNormal;
                        }
                        catch
                        {
                            // Don't care if setting this fails
                        }
                    }

                    var checkCounters = options.PreferQuiet && options.AutoKillStuckQuiet &&
                                        UninstallerEntry.QuietUninstallPossible;

                    var watchedProcesses = new List<Process> { uninstaller };
                    // Children of msiexec processes that BCU did not start. They are waited for but never stopped,
                    // because the Windows Installer service also works for installs that BCU knows nothing about.
                    var waitOnlyProcesses = new List<Process>();
                    int[] previousWatchedProcessIds = { };

                    var idleCounter = 0;

                    while (true)
                    {
                        if (_skipLevel == SkipCurrentLevel.Skip)
                            break;

                        if (UninstallerEntry.UninstallerKind == UninstallerType.Msiexec)
                        {
                            foreach (var msiexecProcess in MsiexecProcessLister())
                                waitOnlyProcesses.AddRange(msiexecProcess.GetChildProcesses());
                        }

                        watchedProcesses = ProcessRefresher(watchedProcesses, processSnapshot, ListChildProcesses, uninstaller);
                        waitOnlyProcesses = CleanupDeadProcesses(waitOnlyProcesses, processSnapshot).ToList();
                        waitOnlyProcesses.RemoveAll(x => watchedProcesses.Any(w => w.Id == x.Id));

                        // Check if we are done, or if there are some proceses left that we missed.
                        // We are done when the entry process and all of its spawns exit.
                        if (watchedProcesses.Count == 0 && waitOnlyProcesses.Count == 0)
                        {
                            if (string.IsNullOrEmpty(UninstallerEntry.InstallLocation))
                                break;

                            FindAndAddProcessesToWatch(watchedProcesses, processSnapshot);

                            if (watchedProcesses.Count == 0)
                                break;
                        }

                        // Only try to automate first try. If it fails, don't try to automate 
                        // the rerun in case user or app itself can resolve the issue.
                        if (IsSilentPossible && UninstallToolsGlobalConfig.UseQuietUninstallDaemon && _canRetry)
                        {
                            // There is no point in trying to automatize command line interface programs, or our own helpers
                            if (!UninstallerEntry.QuietUninstallerIsCLI() && !UninstallerEntry.QuietUninstallString
                                .Contains(UninstallToolsGlobalConfig.AppLocation, StringComparison.OrdinalIgnoreCase))
                            {
                                var processIds = SafeGetProcessIds(watchedProcesses).ToArray();

                                options.Owner.SendProcessesToWatchToDeamon(processIds.Except(previousWatchedProcessIds));

                                previousWatchedProcessIds = processIds;
                            }
                        }

                        // Check for deadlocks during silent uninstall. Prevents the task from getting stuck 
                        // idefinitely on stuck uninstallers and unrelated processes spawned by uninstallers.
                        if (checkCounters)
                        {
                            var processNames = SafeGetProcessNames(watchedProcesses);

                            var activity = TestUninstallerForStalls(processNames);
                            idleCounter = NextIdleCount(idleCounter, activity);

                            // Kill the uninstaller (and children) if they were idle/stalled for too long
                            if (IsStalled(idleCounter))
                            {
                                // Only the uninstaller and what it started are stopped, never the application
                                KillProcesses(watchedProcesses);
                                throw new IOException(GetTimedOutMessage(UninstallerEntry, processSnapshot));
                            }
                        }
                        else Thread.Sleep(1000);

                        // Kill the uninstaller (and children) if user told us to or if it was idle for too long
                        if (_skipLevel == SkipCurrentLevel.Terminate)
                        {
                            // Only the processes that this run started or saw are stopped. Other msiexec
                            // processes can belong to installs that BCU knows nothing about.
                            KillProcesses(watchedProcesses);
                            break;
                        }
                    }

                    if (_skipLevel == SkipCurrentLevel.None)
                    {
                        var exitVar = uninstaller.ExitCode;
                        if (exitVar == 0)
                        {
                            var commandThatRan = options.PreferQuiet && UninstallerEntry.QuietUninstallPossible
                                ? UninstallerEntry.QuietUninstallString
                                : UninstallerEntry.UninstallString;
                            if (!usedWinget && ClickOnceRemoval.IsMaintenanceCommand(commandThatRan) &&
                                !ClickOnceRemoval.Verify(UninstallerEntry, new UninstallVerifier().RegKeyExists, Thread.Sleep))
                                throw new IOException("ClickOnce returned exit code 0, but removal could not be verified. " +
                                                      "The uninstall registration remains or could not be read.");

                            if (UninstallerEntry.UninstallerKind == UninstallerType.Msiexec &&
                                GetMsiNotRemovedError(UninstallerEntry, commandThatRan, usedWinget, MsiProductLister()) is { } notRemoved)
                                throw new IOException(notRemoved);

                            // The stub of a silent NSIS uninstaller starts a copy and ends with 0, so the code says nothing
                            if (options.PreferQuiet && UninstallerEntry.QuietUninstallPossible &&
                                GetNsisNotRemovedError(UninstallerEntry, commandThatRan, NsisRemovalChecker, NsisCopyRunning,
                                    Thread.Sleep, NsisVerifyGraceMilliseconds, NsisVerifyLimitMilliseconds,
                                    () => _skipLevel != SkipCurrentLevel.None) is { } nsisNotRemoved)
                                throw new IOException(nsisNotRemoved);
                        }
                        else
                        {
                            // The exit code of winget comes first. The rules for the kind of the entry describe
                            // the entry's own uninstaller, which did not run here.
                            var wingetRan = usedWinget || (UninstallerEntry.UninstallerKind == UninstallerType.Winget && !_skipWinget);
                            if (exitVar != TerminatedByUser && wingetRan)
                            {
                                if (WingetExitCodes.IsSuccess(exitVar))
                                {
                                    CompletionNote = ThrowIfWingetFailed(exitVar);
                                }
                                else if (!WingetFallback.CanUseOwnUninstallerAfter(exitVar))
                                {
                                    ThrowIfWingetFailed(exitVar);
                                }
                                else if (options.PreferQuiet && options.QuietOnly &&
                                         !WingetFallback.HasOwnQuietUninstallCommand(UninstallerEntry) &&
                                         WingetFallback.GetOwnUninstallCommand(UninstallerEntry, false) != null)
                                {
                                    // Only the non-quiet uninstaller of the entry is left, and this run does not start it
                                    throw new IOException(WingetExitCodes.GetMessageWithCode(exitVar) + " " +
                                                          UninstallManager.NoQuietUninstallerMessage);
                                }
                                else if (WingetFallback.GetOwnUninstallCommand(UninstallerEntry, options.PreferQuiet) != null)
                                {
                                    // winget started nothing, so the entry is not uninstalled yet
                                    _wingetRefusal = WingetExitCodes.GetMessageWithCode(exitVar);
                                    useOwnUninstaller = true;
                                }
                                else
                                {
                                    throw new IOException(WingetFallback.DescribeFailureWithoutFallback(UninstallerEntry, exitVar));
                                }
                            }
                            else if (GetRestartNote(exitVar) is { } restartNote)
                            {
                                // The uninstall worked, Windows only needs a restart to finish it
                                CompletionNote = restartNote;
                            }
                            else if (UninstallerEntry.UninstallerKind == UninstallerType.Msiexec &&
                                exitVar == 1602)
                            {
                                // 1602 ERROR_INSTALL_USEREXIT - The user has cancelled the installation.
                                _skipLevel = SkipCurrentLevel.Skip;
                            }
                            else if (UninstallerEntry.UninstallerKind == UninstallerType.Nsis &&
                                     (exitVar == 1 || exitVar == 2) &&
                                     options.PreferQuiet && UninstallerEntry.QuietUninstallPossible)
                            {
                                // A quiet run has no cancel button, so these codes are failures of the run
                                if (options.RetryFailedQuiet)
                                    retry = true;
                                throw new IOException(Localisation.UninstallError_UninstallerReturnedCode + exitVar);
                            }
                            else if (UninstallerEntry.UninstallerKind == UninstallerType.Nsis &&
                                     (exitVar == 1 || exitVar == 2))
                            {
                                // 1 - Installation aborted by user (cancel button)
                                // 2 - Installation aborted by script (often after user clicks cancel)
                                _skipLevel = SkipCurrentLevel.Skip;
                            }
                            else if (UninstallerEntry.UninstallerKind == UninstallerType.SimpleDelete &&
                                     exitVar == SimpleDeleteFailedCode &&
                                     TakeSimpleDeleteFailures() is { Count: > 0 } notDeleted)
                            {
                                // The helper deleted what it could. The error names the items that are left.
                                FailedItems = notDeleted;
                                foreach (var item in notDeleted)
                                    Trace.WriteLine($"Not deleted ({item.Reason}): {item.Path} - {item.Message}");

                                if (options.RetryFailedQuiet)
                                    retry = true;
                                throw new IOException(DeleteFailure.Summarise(notDeleted, ShownFailedItems, true));
                            }
                            else if (UninstallerEntry.UninstallerKind == UninstallerType.SimpleDelete &&
                                     exitVar == 1)
                            {
                                // 1 - Installation aborted by user (cancel button)
                                _skipLevel = SkipCurrentLevel.Skip;
                            }
                            else if (IsSuccessCodeOfOwnUninstaller(UninstallerEntry, exitVar, wingetRan))
                            {
                                // The installer of Chromium returns 19 (UNINSTALL_SUCCESSFUL) after a good uninstall
                            }
                            else if (UninstallerEntry.UninstallerKind == UninstallerType.EpicGames &&
                                     EpicGamesRemoval.TryDescribe(exitVar, out var epicError))
                            {
                                // The helper refused or stopped on purpose, and a second run gives the same result
                                throw new IOException(epicError);
                            }
                            else if (UninstallerEntry.UninstallerKind == UninstallerType.StoreApp &&
                                     StoreAppErrors.TryDescribe(exitVar, out var storeAppError))
                            {
                                // Retrying does not help, Windows or the helper refused on purpose
                                throw new IOException(storeAppError);
                            }
                            else if (exitVar == TerminatedByUser)
                            {
                                /* 3221225786 / 0xC000013A / -1073741510 
                                    The application terminated as a result of a CTRL+C. 
                                    Indicates that the application has been terminated either by user's 
                                    keyboard input CTRL+C or CTRL+Break or closing command prompt window. */
                                _skipLevel = SkipCurrentLevel.Terminate;
                            }
                            else
                            {
                                switch (exitVar)
                                {
                                    case 2:
                                        throw new Exception(ExitCodeFileNotFoundMessage);
                                    case 3:
                                        throw new Exception(ExitCodePathNotFoundMessage);
                                    case 5:
                                        throw new Exception(ExitCodeAccessDeniedMessage);
                                    case 9009:
                                        throw new Exception(ExitCodeNotRecognizedMessage);
                                    case -2147024846:
                                        throw new Exception(ExitCodePerUserWindowsAppMessage);

                                    default:
                                        if (options.RetryFailedQuiet || (UninstallerEntry.UninstallerKind == UninstallerType.Nsis && !options.PreferQuiet))
                                            retry = true;
                                        throw new IOException(Localisation.UninstallError_UninstallerReturnedCode + exitVar);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex;
                Trace.WriteLine(@$"Exception when uninstalling {UninstallerEntry.DisplayName}: {ex}");

                // The changed NSIS command needs a copy of the uninstaller and can fail to start for that
                // reason alone. The registered command has not run yet, so it gets its turn.
                if (!started && ex is not NoWayToUninstallException &&
                    UninstallerEntry.UninstallerKind == UninstallerType.Nsis &&
                    !(options.PreferQuiet && UninstallerEntry.QuietUninstallPossible))
                    retry = true;
            }
            finally
            {
                // The process can end after being stopped, with nobody left to receive its exit event
                UninstallManager.CleanUpNsisCopy(runProcess);

                try
                {
                    _perfCounterBuffer.ForEach(x => x.Value.Dispose());
                }
                catch
                {
                    // Ignore any errors to make sure rest of this code runs
                }
                _perfCounterBuffer.Clear();

                // Take care of the aftermath
                if (_skipLevel != SkipCurrentLevel.None)
                {
                    _skipLevel = SkipCurrentLevel.None;

                    CurrentStatus = UninstallStatus.Skipped;
                    CurrentError = new OperationCanceledException(Localisation.ManagerError_Skipped);
                }
                else if (error != null)
                {
                    //Localisation.ManagerError_PrematureWorkerStop is unused
                    CurrentStatus = UninstallStatus.Failed;
                    CurrentError = error;
                }
                else if (useOwnUninstaller)
                {
                    // Not finished: the task starts this entry again, then without winget.
                    // An entry that was finished from outside meanwhile stays finished.
                    if (Finished)
                    {
                        CurrentStatus = UninstallStatus.Completed;
                    }
                    else
                    {
                        _skipWinget = true;
                        startAgain = true;
                        CurrentStatus = UninstallStatus.Waiting;
                    }
                }
                else
                {
                    if (_wingetRefusal != null && CompletionNote == null)
                        CompletionNote = string.Format(WingetStrings.Winget_Fallback_UsedOwnUninstaller, _wingetRefusal);

                    CurrentStatus = UninstallStatus.Completed;
                    // An error of an earlier run does not apply to the run that worked
                    CurrentError = null;
                }

                if (retry && _canRetry && !Finished)
                {
                    CurrentStatus = UninstallStatus.Waiting;
                    _canRetry = false;
                }
                else if (!startAgain)
                {
                    Finished = true;
                }
            }
        }

        private static IEnumerable<string> SafeGetProcessNames(IEnumerable<Process> processes)
        {
            return processes.Select(x =>
            {
                try
                {
                    return x.ProcessName;
                }
                catch
                {
                    // Ignore errors caused by processes that exited
                    return null;
                }
            }).Where(x => !string.IsNullOrEmpty(x));
        }

        private static IEnumerable<int> SafeGetProcessIds(IEnumerable<Process> processes)
        {
            return processes.Select(x =>
            {
                try
                {
                    x.Refresh();
                    if (x.MainWindowHandle == IntPtr.Zero)
                        return -1;

                    Debug.WriteLine("Process ID " + x.Id + " is running: " + !Process.GetProcessById(x.Id).HasExited);
                    return x.Id;
                }
                catch
                {
                    // Ignore errors caused by processes that exited
                    return -1;
                }
            }).Where(x => x >= 0);
        }

        /// <summary>
        ///     Folders whose processes belong to this entry. Empty if the install location can not be trusted
        ///     to be the folder of this application, for example a shared or system folder.
        /// </summary>
        internal static string[] GetProcessFilters(ApplicationUninstallerEntry entry)
        {
            // A location that BCU derived does not show which processes belong to this entry
            if (string.IsNullOrEmpty(entry.InstallLocation) || entry.InstallLocationDerived || !entry.IsInstallLocationValid() ||
                entry.GetInstallLocationTrust() == InstallLocationTrust.None)
                return [];

            return ProcessPathFilter.Prepare([entry.InstallLocation]);
        }

        internal static bool BelongsToFolders(string mainModulePath, Func<string> getCommandLine, string[] filters)
        {
            foreach (var filter in filters)
            {
                if (ProcessPathFilter.IsPathInside(mainModulePath, filter))
                    return true;
            }

            var commandLine = getCommandLine();
            return filters.Any(filter => ProcessPathFilter.CommandLineReferencesFolder(commandLine, filter));
        }

        internal void FindAndAddProcessesToWatch(ICollection<Process> watchedProcesses, int[] runningProcessIds)
        {
            var filters = GetProcessFilters(UninstallerEntry);
            if (filters.Length == 0)
                return;

            var candidates = Process.GetProcesses().Where(x => !runningProcessIds.Contains(x.Id));
            foreach (var process in candidates)
            {
                try
                {
                    if (BelongsToFolders(process.MainModule!.FileName!, process.GetCommandLine, filters))
                        watchedProcesses.Add(process);
                }
                catch
                {
                    // Ignore permission and access errors
                }
            }
        }

        /// <summary>
        /// The processes that a watched process started. A process that has ended is asked for the children that
        /// it started before it ended. A process id that Windows gave to another process later has no such children.
        /// </summary>
        internal static IEnumerable<Process> ListChildProcesses(Process process)
        {
            try
            {
                if (!HasExited(process))
                    return process.GetChildProcesses().ToList();

                var started = process.StartTime;
                var ended = process.ExitTime;
                var kept = new List<Process>();
                foreach (var child in process.GetChildProcesses())
                {
                    if (StartedBetween(child, started, ended))
                        kept.Add(child);
                    else
                        child.Dispose();
                }
                return kept;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or System.Management.ManagementException)
            {
                // The run goes on without the children. The check of the result after the run still decides.
                Trace.WriteLine(ex);
                return [];
            }
        }

        private static bool StartedBetween(Process child, DateTime started, DateTime ended)
        {
            try
            {
                return child.StartTime >= started && child.StartTime <= ended;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                return false;
            }
        }

        /// <summary>Replaceable so that a test can tell that the run follows the children of the processes.</summary>
        internal static Func<List<Process>, int[], Func<Process, IEnumerable<Process>>, Process, List<Process>> ProcessRefresher { get; set; } =
            RefreshWatchedProcesses;

        /// <summary>Whether the uninstall key of the entry is gone, or null when it is. Replaceable for tests.</summary>
        internal static Func<ApplicationUninstallerEntry, string> NsisRemovalChecker { get; set; } = entry =>
        {
            var verifier = new UninstallVerifier();
            // The key decides when there is one: an uninstaller can leave its own files in the folder
            if (!string.IsNullOrEmpty(entry.RegistryPath))
                return verifier.RegKeyExists(entry) ? "its uninstall key still exists" : null;
            return UninstallVerifier.VerifyUninstalled(entry, verifier);
        };

        /// <summary>Whether a copy of an NSIS uninstaller runs in the temporary folder. Replaceable for tests.</summary>
        internal static Func<bool> NsisCopyRunning { get; set; } = IsNsisCopyRunning;

        internal static int NsisVerifyGraceMilliseconds { get; set; } = 3000;
        internal static int NsisVerifyLimitMilliseconds { get; set; } = 120000;

        /// <summary>
        ///     True when the file is the copy of an NSIS uninstaller: it is in a folder "~nsu*.tmp". The segment is
        ///     matched, not the whole temporary path, because that path can be in the short form (8.3) while the
        ///     path of a process is in the long form.
        /// </summary>
        internal static bool IsNsisCopyPath(string file)
        {
            if (string.IsNullOrEmpty(file))
                return false;
            var parts = file.Split('\\', '/');
            for (var i = 0; i < parts.Length - 1; i++)
            {
                if (parts[i].StartsWith("~nsu", StringComparison.OrdinalIgnoreCase) &&
                    parts[i].EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsNsisCopyRunning()
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    if (IsNsisCopyPath(process.MainModule?.FileName))
                        return true;
                }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
                {
                    // The process ended, or it is not for this run to read
                }
                finally
                {
                    process.Dispose();
                }
            }
            return false;
        }

        /// <summary>
        ///     The error of a silent NSIS uninstaller that ran in place and returned 0 while the application is still
        ///     installed, or null. The stub copies itself to the temporary folder and ends at once, so its code says
        ///     nothing. The check waits for the copy while it runs, and for a short time after the run, then decides.
        /// </summary>
        /// <param name="check">Gives the reason why the application is still installed, or null when it is gone.</param>
        /// <param name="copyRunning">Whether a copy of an NSIS uninstaller still runs.</param>
        /// <param name="sleep">Waits for the given number of milliseconds.</param>
        /// <param name="stop">True when the user skipped or ended the entry. The wait ends and the result is open.</param>
        internal static string GetNsisNotRemovedError(ApplicationUninstallerEntry entry, string commandThatRan,
            Func<ApplicationUninstallerEntry, string> check, Func<bool> copyRunning, Action<int> sleep, int graceMilliseconds,
            int limitMilliseconds, Func<bool> stop = null)
        {
            // A run from a copy waits for the work, so its code is the result
            if (entry.UninstallerKind != UninstallerType.Nsis || string.IsNullOrEmpty(commandThatRan) ||
                commandThatRan.Contains("_?=", StringComparison.Ordinal))
                return null;
            // Without a key or a folder nothing shows whether the application is gone
            if (string.IsNullOrEmpty(entry.RegistryPath) && string.IsNullOrWhiteSpace(entry.InstallLocation))
                return null;

            var waited = 0;
            while (true)
            {
                var problem = check(entry);
                // Nothing shows either way (no key, and no file or folder as proof): the result is open, not a failure
                if (problem == null || problem == UninstallVerifier.NoProofMessage)
                    return null;
                if (stop != null && stop())
                    return null;
                if (waited >= limitMilliseconds || (waited >= graceMilliseconds && !copyRunning()))
                    return "The NSIS uninstaller returned the exit code 0, but the application is still installed: " + problem + ".";
                sleep(1000);
                waited += 1000;
            }
        }

        private static bool HasExited(Process process)
        {
            try
            {
                return process.HasExited;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// Add the children of the watched processes and remove the processes that ended. A silent NSIS uninstaller
        /// starts a copy of itself and ends at once. The copy can start after the children were listed and before the
        /// process is seen as ended, so the children of a process that ended are listed once more.
        /// </summary>
        internal static List<Process> RefreshWatchedProcesses(List<Process> watched, int[] runningProcessIds,
            Func<Process, IEnumerable<Process>> listChildren, Process root = null)
        {
            var seen = new List<Process>(watched);
            foreach (var watchedProcess in watched.ToList())
            {
                var children = listChildren(watchedProcess).ToList();
                watched.AddRange(children);
                seen.AddRange(children);
            }

            var alive = CleanupDeadProcesses(watched, runningProcessIds).ToList();

            foreach (var ended in watched.DistinctBy(x => x.Id).Where(p => alive.All(a => a.Id != p.Id) && HasExited(p)))
            {
                var late = listChildren(ended).ToList();
                seen.AddRange(late);
                alive.AddRange(CleanupDeadProcesses(late, runningProcessIds));
            }

            var result = alive.DistinctBy(x => x.Id).ToList();
            // The objects that are not kept are not used again. The process that the run started stays usable.
            foreach (var dropped in seen.Where(p => !ReferenceEquals(p, root) && !result.Any(r => ReferenceEquals(r, p))).Distinct())
                dropped.Dispose();
            return result;
        }

        /// <summary>
        /// Remove duplicate, dead, and blacklisted processes
        /// </summary>
        private static IEnumerable<Process> CleanupDeadProcesses(IEnumerable<Process> watchedProcesses, int[] runningProcessIds)
        {
            return watchedProcesses.DistinctBy(x => x.Id).Where(p =>
            {
                try
                {
                    if (p.HasExited)
                        return false;

                    var pName = p.ProcessName;
                    if (NamesOfIgnoredProcesses.Any(n =>
                        pName.Equals(n, StringComparison.InvariantCultureIgnoreCase)))
                        return false;
                }
                catch (Win32Exception)
                {
                    return false;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }

                return !runningProcessIds.Contains(p.Id);
            });
        }

        private sealed class PerfCounterEntry : IDisposable
        {
            public PerfCounterEntry(PerformanceCounter[] counter, CounterSample[] sample)
            {
                Counter = counter;
                Sample = sample;
            }

            public PerformanceCounter[] Counter { get; }

            public CounterSample[] Sample { get; }

            public void Dispose()
            {
                foreach (var performanceCounter in Counter)
                {
                    performanceCounter?.Dispose();
                }
            }
        }

        internal sealed class RunUninstallerOptions
        {
            public RunUninstallerOptions(bool autoKillStuckQuiet, bool retryFailedQuiet, bool preferQuiet, bool simulate, BulkUninstallTask owner)
            {
                AutoKillStuckQuiet = autoKillStuckQuiet;
                RetryFailedQuiet = retryFailedQuiet;
                PreferQuiet = preferQuiet;
                Simulate = simulate;
                Owner = owner;
            }

            public bool AutoKillStuckQuiet { get; }

            public bool PreferQuiet { get; }

            public bool RetryFailedQuiet { get; }

            public bool Simulate { get; }

            /// <summary>With <see cref="PreferQuiet" />: never start the non-quiet uninstaller of the entry.</summary>
            public bool QuietOnly { get; init; }

            public BulkUninstallTask Owner { get; }
        }

        internal enum SkipCurrentLevel
        {
            None = 0,
            Terminate,
            Skip
        }

        public void Pause()
        {
            lock (_operationLock)
            {
                if (CurrentStatus == UninstallStatus.Waiting)
                    CurrentStatus = UninstallStatus.Paused;
            }
        }

        public void Resume()
        {
            lock (_operationLock)
            {
                if (CurrentStatus == UninstallStatus.Paused)
                    CurrentStatus = UninstallStatus.Waiting;
            }
        }
    }
}