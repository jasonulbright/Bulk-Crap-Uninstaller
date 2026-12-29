using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU_console;
using StoreApps;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Uninstaller;
using UninstallTools.Winget;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Uninstalls with the UninstallTools engine, on the code path of the console program: the same starting
    ///     status of each application, the same task, the same wait and cancel rule, the same verification before
    ///     leftovers are offered and the same guards when they are deleted. A simulation is the dry run of the
    ///     console: the same task with the simulation switch of the engine.
    /// </summary>
    public sealed class EngineUninstallService : IUninstallService
    {
        private readonly EngineSession _session;
        private readonly Func<bool> _isElevated;
        private readonly Action<BulkUninstallTask> _startTask;
        private readonly EngineSeams _seams;
        private readonly Dictionary<int, RunningProcessInfo> _listedProcesses = new();

        public EngineUninstallService(EngineSession session) : this(session, IsAdministrator, task => task.Start())
        {
        }

        /// <param name="isElevated">The check for administrator rights.</param>
        /// <param name="startTask">Starts the uninstall task. It is called only when an application waits to run.</param>
        /// <param name="seams">Restore points, commands and the process list. Null for the ones of the system.</param>
        internal EngineUninstallService(EngineSession session, Func<bool> isElevated, Action<BulkUninstallTask> startTask,
            EngineSeams? seams = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _isElevated = isElevated ?? throw new ArgumentNullException(nameof(isElevated));
            _startTask = startTask ?? throw new ArgumentNullException(nameof(startTask));
            _seams = seams ?? new EngineSeams();
        }

        private static bool IsAdministrator()
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public string? GetUnavailableReason() => _isElevated() ? null : Strings.Uninstall_NeedsAdministrator;

        /// <summary>
        ///     A person attends a run of the window, so the run is never quiet-only: an application without a quiet
        ///     uninstaller runs its own uninstaller with dialogs.
        /// </summary>
        private static bool IsQuietOnly(bool preferQuiet) => UninstallTargets.IsQuietOnly(preferQuiet, false, false);

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            if (options == null) throw new ArgumentNullException(nameof(options));

            var preferQuiet = options.PreferQuiet;
            var quietOnly = IsQuietOnly(preferQuiet);
            var storeCheck = new StoreScopeCheck(_session.Installed, options.StoreScope, _seams.CurrentUserSid);
            var items = new List<UninstallPlanItem>(applications.Count);
            foreach (var application in applications)
            {
                if (!_session.TryGet(application.Id, out var entry) || entry == null)
                {
                    items.Add(new UninstallPlanItem
                    {
                        Application = application, Method = UninstallMethod.Loud, State = PlanState.Skipped,
                        Reason = Strings.Reason_NotInList
                    });
                    continue;
                }

                var status = UninstallTargets.InitialStatus(entry, false, quietOnly);
                var storeBlock = status == UninstallStatus.Waiting ? storeCheck.BlockReason(entry) : null;
                items.Add(new UninstallPlanItem
                {
                    Application = application,
                    Method = GetMethod(entry.UninstallerKind, WingetFallback.IsPreferredPortable(entry),
                        entry.QuietUninstallPossible, preferQuiet),
                    State = storeBlock != null ? PlanState.Skipped : ToPlanState(status),
                    Reason = storeBlock ?? NotRunReason(status, entry, quietOnly)
                });
            }
            if (options.Preferences.IntelligentSort)
            {
                var known = new List<(UninstallPlanItem Item, BulkUninstallEntry Target)>();
                var missing = new List<UninstallPlanItem>();
                foreach (var item in items)
                {
                    if (_session.TryGet(item.Application.Id, out var entry) && entry != null)
                        known.Add((item, new BulkUninstallEntry(entry, entry.QuietUninstallPossible, UninstallStatus.Waiting)));
                    else missing.Add(item);
                }
                items = BulkUninstallTask.SortIntelligently(known, x => x.Target)
                    .Select(x => x.Item).Concat(missing).ToList();
            }
            return new UninstallPlan(items, options);
        }

        /// <summary>
        ///     The removal planner of the engine for the Store apps of one run. The helper that removes a package
        ///     plans again with the complete package list of that moment and refuses what it must.
        /// </summary>
        internal sealed class StoreScopeCheck
        {
            private readonly Lazy<IReadOnlyCollection<PackageRecord>> _packages;
            private readonly Lazy<string?> _userSid;

            public StoreScopeCheck(IEnumerable<ApplicationUninstallerEntry> installed, StoreRemovalScope scope, Func<string?> currentUserSid)
            {
                Scope = scope == StoreRemovalScope.AllUsers ? RemovalScope.AllUsers : RemovalScope.CurrentUser;
                _packages = new Lazy<IReadOnlyCollection<PackageRecord>>(() =>
                    installed.Select(x => x.StorePackage).Where(x => x != null).ToList());
                _userSid = new Lazy<string?>(currentUserSid);
            }

            public RemovalScope Scope { get; }

            /// <summary>What the planner says about the removal of the app with the scope. None for an entry that is no Store app.</summary>
            public BlockReason Plan(ApplicationUninstallerEntry entry)
            {
                if (entry.UninstallerKind != UninstallerType.StoreApp || entry.StorePackage == null) return StoreApps.BlockReason.None;
                return RemovalPlanner.Plan(entry.StorePackage.FullName, Scope, _packages.Value, _userSid.Value).Reason;
            }

            /// <summary>Why the Store app is not removed with the scope, in the words of the window. Null when it is removed.</summary>
            public string? BlockReason(ApplicationUninstallerEntry entry)
            {
                switch (Plan(entry))
                {
                    case StoreApps.BlockReason.None: return null;
                    case StoreApps.BlockReason.NotInstalledForUser: return Strings.Reason_StoreNotForThisUser;
                    case StoreApps.BlockReason.OtherUsersNotListed: return Strings.Reason_StoreOtherUsersNotListed;
                    default: return Strings.Reason_StoreBlocked;
                }
            }
        }

        public Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            return Task.Run(() => FindRunningProcesses(plan, cancellationToken), cancellationToken);
        }

        private IReadOnlyList<RunningProcessInfo> FindRunningProcesses(UninstallPlan plan, CancellationToken cancellationToken)
        {
            var folders = new List<string?>();
            foreach (var item in plan.Items)
            {
                if (item.State != PlanState.WillRun || !_session.TryGet(item.Application.Id, out var entry) || entry == null) continue;
                folders.Add(entry.InstallLocation);
                folders.Add(entry.UninstallerLocation);
            }

            return FindProcessesIn(folders, cancellationToken);
        }

        private IReadOnlyList<RunningProcessInfo> FindProcessesIn(IEnumerable<string?> folders, CancellationToken cancellationToken)
        {
            var processes = _seams.ListProcesses().Select(x =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return x;
            });
            var found = RunningProcessCheck.Match(folders, processes, Environment.ProcessId, Environment.SystemDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.Windows));

            // Only a program of the last check can be stopped
            lock (_listedProcesses)
            {
                _listedProcesses.Clear();
                foreach (var process in found) _listedProcesses[process.Id] = process;
            }
            return found;
        }

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken)
        {
            if (scan is not EngineLeftoverScan) throw new ArgumentException("The scan is not a scan of this service.", nameof(scan));
            if (selected == null) throw new ArgumentNullException(nameof(selected));

            // The rule of the Windows Forms window: the files and folders that are to be deleted are the filters
            var paths = selected.OfType<EngineLeftoverItem>()
                .Where(x => scan.Items.Contains(x))
                .Select(x => x.Junk)
                .OfType<FileSystemJunk>()
                .Select(x => (string?)x.Path?.FullName)
                .ToList();
            return Task.Run(() => FindProcessesIn(paths, cancellationToken), cancellationToken);
        }

        public Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken)
        {
            if (processes == null) throw new ArgumentNullException(nameof(processes));

            return Task.Run(() => StopProcesses(processes, cancellationToken), CancellationToken.None);
        }

        private IReadOnlyList<ProcessStopResult> StopProcesses(IReadOnlyList<RunningProcessInfo> processes, CancellationToken cancellationToken)
        {
            // A program is stopped to prepare an uninstall or a removal, and neither runs without the rights
            var unavailable = GetUnavailableReason();
            var results = new List<ProcessStopResult>(processes.Count);
            foreach (var process in processes)
            {
                if (unavailable != null)
                    results.Add(new ProcessStopResult(process, ProcessStopOutcome.Refused, unavailable));
                else if (cancellationToken.IsCancellationRequested)
                    results.Add(new ProcessStopResult(process, ProcessStopOutcome.Refused, Strings.Stop_Cancelled));
                else if (!IsListed(process))
                    results.Add(new ProcessStopResult(process, ProcessStopOutcome.Refused, Strings.Stop_NotListed));
                else if (!process.CanStop)
                    results.Add(new ProcessStopResult(process, ProcessStopOutcome.Refused, Strings.Stop_LoadsFileOnly));
                else
                    results.Add(Stop(process));
            }
            return results;
        }

        private bool IsListed(RunningProcessInfo process)
        {
            lock (_listedProcesses)
                return process != null && _listedProcesses.TryGetValue(process.Id, out var listed) && listed == process;
        }

        private ProcessStopResult Stop(RunningProcessInfo process)
        {
            try
            {
                return _seams.StopProcess(process);
            }
            catch (Exception ex)
            {
                return new ProcessStopResult(process, ProcessStopOutcome.Failed, ex.Message);
            }
        }

        public bool CanRestartElevated() => !_isElevated() && _seams.OwnProgramPath() != null;

        public ElevationRestartResult RestartElevated()
        {
            if (_isElevated()) return new ElevationRestartResult(false, Strings.Restart_AlreadyElevated);

            var path = _seams.OwnProgramPath();
            if (path == null) return new ElevationRestartResult(false, Strings.Restart_NoProgramFile);

            string? problem;
            try
            {
                problem = _seams.StartElevated(path);
            }
            catch (Exception ex)
            {
                problem = ex.Message;
            }
            return new ElevationRestartResult(problem == null, problem ?? string.Empty);
        }

        internal static UninstallMethod GetMethod(UninstallerType kind, bool wingetPortable, bool quietPossible, bool preferQuiet)
        {
            if (kind == UninstallerType.StoreApp) return UninstallMethod.Store;
            // winget removes a portable package before its folder is looked at
            if (kind == UninstallerType.Winget || wingetPortable) return UninstallMethod.Winget;
            if (kind == UninstallerType.SimpleDelete) return UninstallMethod.FolderDelete;
            return preferQuiet && quietPossible ? UninstallMethod.Quiet : UninstallMethod.Loud;
        }

        internal static PlanState ToPlanState(UninstallStatus status)
        {
            switch (status)
            {
                case UninstallStatus.Waiting: return PlanState.WillRun;
                case UninstallStatus.Protected: return PlanState.Protected;
                case UninstallStatus.Invalid: return PlanState.Invalid;
                default: return PlanState.Skipped;
            }
        }

        internal static UninstallOutcome ToOutcome(UninstallStatus status)
        {
            switch (status)
            {
                case UninstallStatus.Uninstalling: return UninstallOutcome.Running;
                case UninstallStatus.Completed: return UninstallOutcome.Completed;
                case UninstallStatus.Failed: return UninstallOutcome.Failed;
                case UninstallStatus.Skipped: return UninstallOutcome.Skipped;
                case UninstallStatus.Protected: return UninstallOutcome.Protected;
                case UninstallStatus.Invalid: return UninstallOutcome.Invalid;
                default: return UninstallOutcome.Waiting;
            }
        }

        internal static LeftoverConfidence ToConfidence(ConfidenceLevel level)
        {
            switch (level)
            {
                case ConfidenceLevel.VeryGood: return LeftoverConfidence.VeryGood;
                case ConfidenceLevel.Good: return LeftoverConfidence.Good;
                case ConfidenceLevel.Questionable: return LeftoverConfidence.Questionable;
                case ConfidenceLevel.Bad: return LeftoverConfidence.Bad;
                default: return LeftoverConfidence.Unknown;
            }
        }

        internal static LeftoverOutcome ToLeftoverOutcome(string junkStatus)
        {
            switch (junkStatus)
            {
                case JunkStatus.Deleted: return LeftoverOutcome.Deleted;
                case JunkStatus.Protected: return LeftoverOutcome.Protected;
                case JunkStatus.Skipped: return LeftoverOutcome.AlreadyRemoved;
                // Any other status means that the item is still there
                default: return LeftoverOutcome.Failed;
            }
        }

        /// <summary>Why an application with the status is not run, in the words of the window. Empty for one that runs.</summary>
        private static string NotRunReason(UninstallStatus status, ApplicationUninstallerEntry entry, bool quietOnly)
        {
            switch (status)
            {
                case UninstallStatus.Invalid:
                    return Strings.Reason_Invalid;
                case UninstallStatus.Protected:
                    return UninstallTargets.OwnProcessReason(entry) != null ? Strings.Reason_OwnProgram : Strings.Reason_Protected;
                case UninstallStatus.Skipped:
                    var reason = UninstallTargets.NotRunReason(status, entry, quietOnly);
                    // The text of the engine for this case names switches of the console
                    return reason == null || reason == UninstallManager.NoQuietUninstallerMessage
                        ? Strings.Reason_NoQuietUninstaller
                        : EngineText.Localize(reason);
                default:
                    return string.Empty;
            }
        }

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            // A simulation changes nothing, so it needs no administrator rights. The dry run of the console is the same.
            if (!plan.Options.Simulate && GetUnavailableReason() is { } unavailable) throw new InvalidOperationException(unavailable);

            return Task.Run(() => Run(plan, progress, cancellationToken), CancellationToken.None);
        }

        private UninstallRunResult Run(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            var options = plan.Options;
            var simulate = options.Simulate;
            var quietOnly = IsQuietOnly(options.PreferQuiet);
            var storeCheck = new StoreScopeCheck(_session.Installed, options.StoreScope, _seams.CurrentUserSid);
            var notes = new List<string>();
            if (simulate) notes.Add(Strings.Note_Simulated);

            // The plan gives only the applications and the options. The status of each application is
            // worked out again here, so a plan can not make a protected or invalid application run.
            var applications = new List<ApplicationInfo>();
            var entries = new List<ApplicationUninstallerEntry>();
            var notRun = new List<UninstallItemStatus>();
            foreach (var item in plan.Items)
            {
                if (!_session.TryGet(item.Application.Id, out var entry) || entry == null)
                {
                    notRun.Add(Skipped(item.Application, Strings.Reason_NotInList));
                    continue;
                }

                if (UninstallTargets.InitialStatus(entry, false, quietOnly) == UninstallStatus.Waiting)
                {
                    if (storeCheck.BlockReason(entry) is { } storeBlock)
                    {
                        notRun.Add(Skipped(item.Application, storeBlock));
                        continue;
                    }

                    // The command of a Store app carries the scope. It is set for every run, so that the
                    // choice of an earlier run does not stay.
                    StoreAppFactory.SetRemovalScope(entry, storeCheck.Scope, options.StoreDeprovision);
                }

                applications.Add(item.Application);
                entries.Add(entry);
            }

            UninstallRunResult Result(IReadOnlyList<UninstallItemStatus> statuses, IReadOnlyList<BulkUninstallEntry> runEntries)
            {
                return new EngineRunResult(statuses, cancellationToken.IsCancellationRequested, runEntries)
                {
                    Simulated = simulate, Notes = notes
                };
            }

            if (entries.Count == 0)
                return Result(notRun, Array.Empty<BulkUninstallEntry>());

            var targets = UninstallTargets.Create(entries, false, quietOnly);
            var none = Array.Empty<BulkUninstallEntry>();
            BulkUninstallTask? active = null;

            // With a reason, an application that still waits is reported as skipped: nothing was started for it.
            IReadOnlyList<UninstallItemStatus> Snapshot(IReadOnlyCollection<BulkUninstallEntry> stillRunning, string? notStartedReason = null)
            {
                var statuses = new List<UninstallItemStatus>(targets.Count + notRun.Count);
                for (var i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    var status = notStartedReason != null && targets[i].CurrentStatus == UninstallStatus.Waiting
                        ? Skipped(applications[i], notStartedReason)
                        : Describe(applications[i], targets[i], stillRunning.Contains(targets[i]), quietOnly);
                    if (active is { Finished: false } queue && status.Outcome == UninstallOutcome.Waiting)
                    {
                        status = status with
                        {
                            SkipQueued = () =>
                            {
                                if (!cancellationToken.IsCancellationRequested && queue.TrySkipQueued(target))
                                    progress?.Report(Snapshot(none));
                            },
                            RunNext = () =>
                            {
                                if (!cancellationToken.IsCancellationRequested) queue.TryRunNext(target);
                            }
                        };
                    }
                    statuses.Add(status);
                }
                statuses.AddRange(notRun);
                return statuses;
            }


            // No task exists when nothing waits to run, so nothing can start
            var waiting = targets.Count(x => x.CurrentStatus == UninstallStatus.Waiting);
            if (waiting == 0)
                return Result(Snapshot(none), targets);

            if (simulate)
            {
                if (options.CreateRestorePoint) notes.Add(Strings.Note_RestorePointSimulated);
                notes.AddRange(options.PreCommands.Select(x => string.Format(CultureInfo.CurrentCulture, Strings.Note_CommandSimulated, x)));
                notes.AddRange(options.PostCommands.Select(x => string.Format(CultureInfo.CurrentCulture, Strings.Note_CommandSimulated, x)));
            }

            long? restorePoint = null;
            try
            {
                if (!simulate && options.CreateRestorePoint)
                {
                    // The user asked for a way back. Without it nothing is uninstalled.
                    if (!TryBeginRestorePoint(waiting, out restorePoint, out var problem))
                    {
                        notes.Add(problem);
                        return Result(Snapshot(none, Strings.Reason_NoRestorePoint), targets);
                    }
                    notes.Add(Strings.Note_RestorePointCreated);
                }

                if (!simulate && !RunCommands(options.PreCommands, notes, cancellationToken))
                    return Result(Snapshot(none, Strings.Reason_CancelledBeforeStart), targets);

                var settings = options.Preferences.Sanitized();
                var task = UninstallManager.CreateBulkUninstallTask(targets,
                    new BulkUninstallConfiguration(false, options.PreferQuiet, simulate, settings.StopStuck, settings.RetryQuiet)
                    {
                        QuietOnly = quietOnly
                    });
                task.ConcurrentUninstallerCount = settings.Concurrent ? settings.Maximum : 1;
                task.OneLoudLimit = settings.OneLoud;
                active = task;

                using var done = new ManualResetEventSlim(false);
                task.OnStatusChanged += (_, _) =>
                {
                    progress?.Report(Snapshot(none));
                    if (task.Finished) done.Set();
                };

                progress?.Report(Snapshot(none));
                _startTask(task);
                var stillRunning = UninstallWait.Run(task, done, () => cancellationToken.IsCancellationRequested,
                    UninstallWait.DefaultGrace, TimeSpan.FromMilliseconds(200));

                active = null;
                if (!simulate && options.PostCommands.Count > 0)
                {
                    // A command after the uninstall expects that the uninstallers ended
                    if (cancellationToken.IsCancellationRequested || stillRunning.Count > 0)
                        notes.Add(Strings.Note_PostCommandsSkipped);
                    else
                        RunCommands(options.PostCommands, notes, cancellationToken);
                }

                return Result(Snapshot(stillRunning), task.AllUninstallersList.ToList());
            }
            finally
            {
                if (restorePoint.HasValue) EndRestorePoint(restorePoint.Value, notes);
            }
        }

        private static UninstallItemStatus Skipped(ApplicationInfo application, string reason)
        {
            return new UninstallItemStatus
            {
                Id = application.Id, Name = application.Name, Outcome = UninstallOutcome.Skipped, Message = reason
            };
        }

        public Task<string> CreateRestorePointAsync() => Task.Run(() =>
        {
            if (GetUnavailableReason() is { } unavailable) return unavailable;
            if (!TryBeginRestorePoint(0, out var id, out var problem)) return problem;
            var notes = new List<string>();
            EndRestorePoint(id!.Value, notes);
            return notes.FirstOrDefault() ?? Strings.Note_RestorePointCreated;
        });

        private bool TryBeginRestorePoint(int count, out long? id, out string problem)
        {
            id = null;
            problem = string.Empty;
            try
            {
                if (!_seams.RestorePoints.IsAvailable())
                {
                    problem = Strings.Note_RestorePointNotAvailable;
                    return false;
                }

                var description = count == 0 ? "Bulk Crap Uninstaller"
                    : string.Format(CultureInfo.CurrentCulture, Strings.RestorePoint_Description, count);
                if (!_seams.RestorePoints.TryBegin(description, out var started))
                {
                    problem = Strings.Note_RestorePointFailed;
                    return false;
                }

                id = started;
                return true;
            }
            catch (Exception ex)
            {
                problem = Strings.Note_RestorePointFailed + " " + ex.Message;
                return false;
            }
        }

        private void EndRestorePoint(long id, List<string> notes)
        {
            try
            {
                _seams.RestorePoints.End(id);
            }
            catch (Exception ex)
            {
                notes.Add(string.Format(CultureInfo.CurrentCulture, Strings.Note_RestorePointEndFailed, ex.Message));
            }
        }

        /// <summary>
        ///     Runs the commands in their order. A command that fails gets a note and the next one runs, as in
        ///     the Windows Forms window.
        /// </summary>
        /// <returns>False when a cancel came before the last command ended.</returns>
        private bool RunCommands(IReadOnlyList<string> commands, List<string> notes, CancellationToken cancellationToken)
        {
            foreach (var command in commands)
            {
                if (string.IsNullOrWhiteSpace(command)) continue;
                if (cancellationToken.IsCancellationRequested) return false;

                string? problem;
                try
                {
                    problem = _seams.RunCommand(command, cancellationToken);
                }
                catch (Exception ex)
                {
                    problem = ex.Message;
                }

                notes.Add(problem == null
                    ? string.Format(CultureInfo.CurrentCulture, Strings.Note_CommandRan, command)
                    : string.Format(CultureInfo.CurrentCulture, Strings.Note_CommandFailed, command, problem));
            }
            return !cancellationToken.IsCancellationRequested;
        }

        internal static UninstallItemStatus Describe(ApplicationInfo application, BulkUninstallEntry entry, bool stillRunning, bool quietOnly)
        {
            if (stillRunning)
            {
                return new UninstallItemStatus
                {
                    Id = application.Id, Name = application.Name, Outcome = UninstallOutcome.StillRunning,
                    Message = Strings.Result_StillRunningNote
                };
            }

            var status = entry.CurrentStatus;
            // The engine writes some texts in English only: the known cases show in the language of the window
            var message = EngineText.Localize(entry.CurrentError?.Message);
            if (string.IsNullOrEmpty(message)) message = NotRunReason(status, entry.UninstallerEntry, quietOnly);
            if (string.IsNullOrEmpty(message)) message = EngineText.Localize(entry.CompletionNote);

            return new UninstallItemStatus
            {
                Id = application.Id,
                Name = application.Name,
                Outcome = ToOutcome(status),
                Message = message ?? string.Empty,
                FailedItems = entry.FailedItems.Select(x => new FailedItemInfo(x.Path, EngineText.DeleteReason(x.Reason), x.Message)).ToList()
            };
        }

        public Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (run is not EngineRunResult engineRun) throw new ArgumentException("The result is not a result of this service.", nameof(run));

            return Task.Run(() => FindLeftovers(engineRun, progress, cancellationToken), cancellationToken);
        }

        private LeftoverScanResult FindLeftovers(EngineRunResult run, IProgress<string>? progress, CancellationToken cancellationToken)
        {
            // An application that the scan missed looks uninstalled, and its files look like leftovers.
            var incomplete = JunkExecutor.IncompleteScanProblem(_session.Failures);
            if (incomplete != null)
            {
                return new LeftoverScanResult(Array.Empty<LeftoverItem>(), null,
                    string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_IncompleteScan,
                        string.Join("; ", _session.Failures.Select(x => x.Source + ": " + x.Error?.Message))));
            }

            // Only an application whose uninstall is verified has leftovers that are offered. A simulation
            // changes nothing, so there is nothing to verify: the preview lists the completed ones, as the
            // dry run of the console does.
            IList<ApplicationUninstallerEntry> removed;
            List<string> notVerified;
            if (run.Simulated)
            {
                removed = run.Entries.Where(x => x.CurrentStatus == UninstallStatus.Completed).Select(x => x.UninstallerEntry).ToList();
                notVerified = new List<string>();
            }
            else
            {
                removed = UninstallVerifier.UninstalledEntries(run.Entries, null, out notVerified);
            }
            if (removed.Count == 0)
                return new LeftoverScanResult(Array.Empty<LeftoverItem>(), notVerified) { IsPreview = run.Simulated };

            var installed = _session.Installed.ToList();
            var found = JunkManager.FindJunk(removed, installed, report =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var inner = report.Inner?.Message;
                progress?.Report(string.IsNullOrEmpty(inner) ? report.Message ?? string.Empty : report.Message + " - " + inner);
            }).ToList();
            cancellationToken.ThrowIfCancellationRequested();

            // The applications that were just uninstalled are the only ones whose files may go
            var stillInstalled = installed.Where(x => !removed.Contains(x)).ToList();
            return new EngineLeftoverScan(DescribeItems(found, stillInstalled), notVerified, stillInstalled) { IsPreview = run.Simulated };
        }

        /// <summary>The found items with the answer of the guards for each: an item in a folder of an installed application is protected.</summary>
        private static List<LeftoverItem> DescribeItems(List<IJunkResult> found, List<ApplicationUninstallerEntry> stillInstalled)
        {
            var reports = JunkExecutor.Scan(found, ConfidenceLevel.Unknown, stillInstalled);
            if (reports.Count != found.Count)
                throw new InvalidOperationException("The leftover scan did not describe every item.");

            var items = new List<LeftoverItem>(found.Count);
            for (var i = 0; i < found.Count; i++)
            {
                var junk = found[i];
                var isProtected = reports[i].Status == JunkStatus.Protected;
                items.Add(new EngineLeftoverItem(junk)
                {
                    Path = reports[i].Item ?? string.Empty,
                    Application = reports[i].Application ?? string.Empty,
                    Kind = junk.Source?.CategoryName ?? reports[i].Type ?? string.Empty,
                    Confidence = ToConfidence(junk.Confidence.GetConfidence()),
                    IsProtected = isProtected,
                    ProtectedReason = isProtected ? reports[i].Error ?? string.Empty : string.Empty
                });
            }
            return items;
        }

        public Task<LeftoverScanResult> FindItemsOfInstalledAsync(IReadOnlyList<ApplicationInfo> applications, IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));

            return Task.Run(() => FindItemsOfInstalled(applications, progress, cancellationToken), cancellationToken);
        }

        /// <summary>
        ///     The scan of the "uninstall manually" command of the Windows Forms window: the items of the
        ///     applications, with the folders of every other installed application kept out.
        /// </summary>
        private LeftoverScanResult FindItemsOfInstalled(IReadOnlyList<ApplicationInfo> applications, IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            // An application that the scan missed is not protected by the guards, and its files look free.
            var incomplete = JunkExecutor.IncompleteScanProblem(_session.Failures);
            if (incomplete != null)
            {
                return new LeftoverScanResult(Array.Empty<LeftoverItem>(), null,
                    string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_IncompleteScan,
                        string.Join("; ", _session.Failures.Select(x => x.Source + ": " + x.Error?.Message))));
            }

            var installed = _session.Installed.ToList();
            var notes = new List<string>();
            var selected = new List<ApplicationUninstallerEntry>();
            foreach (var application in applications)
            {
                // Only an application of the last scan is searched: the guards know the other applications of that scan
                if (application == null || !_session.TryGet(application.Id, out var entry) || entry == null || !installed.Contains(entry))
                    notes.Add(string.Format(CultureInfo.CurrentCulture, Strings.Manual_NoteNotInScan, application?.Name));
                else if (entry.IsProtected)
                    notes.Add(string.Format(CultureInfo.CurrentCulture, Strings.Manual_NoteProtected, entry.DisplayName));
                else if (!selected.Contains(entry))
                    selected.Add(entry);
            }

            // Without the rights for a removal the items are only shown
            var preview = GetUnavailableReason() != null;
            if (selected.Count == 0) return new LeftoverScanResult(Array.Empty<LeftoverItem>(), notes) { IsPreview = preview };

            var found = JunkManager.FindJunk(selected, ApplicationLookup.GetEntriesThatProtectFolders(installed, selected), report =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var inner = report.Inner?.Message;
                progress?.Report(string.IsNullOrEmpty(inner) ? report.Message ?? string.Empty : report.Message + " - " + inner);
            }).ToList();
            cancellationToken.ThrowIfCancellationRequested();

            var stillInstalled = installed.Where(x => !selected.Contains(x)).ToList();
            return new EngineLeftoverScan(DescribeItems(found, stillInstalled), notes, stillInstalled) { IsPreview = preview };
        }

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken)
        {
            if (scan is not EngineLeftoverScan engineScan) throw new ArgumentException("The scan is not a scan of this service.", nameof(scan));
            if (selected == null) throw new ArgumentNullException(nameof(selected));
            // The applications of a preview are still installed
            if (scan.IsPreview) throw new InvalidOperationException(Strings.Leftovers_PreviewOnly);
            if (GetUnavailableReason() is { } unavailable) throw new InvalidOperationException(unavailable);

            return Task.Run(() => RemoveLeftovers(engineScan, selected, cancellationToken), CancellationToken.None);
        }

        private static LeftoverRemovalResult RemoveLeftovers(EngineLeftoverScan scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken)
        {
            var results = new List<LeftoverItemResult>(selected.Count);

            // Only an unprotected item of this scan, at or above the removal floor, goes to the engine. The
            // engine checks each item again.
            var accepted = new List<EngineLeftoverItem>();
            foreach (var item in selected)
            {
                if (item is not EngineLeftoverItem engineItem || item.IsProtected || !scan.Items.Contains(item))
                    results.Add(new LeftoverItemResult(item, LeftoverOutcome.Protected, item.ProtectedReason));
                else if (item.IsBelowRemovalFloor || engineItem.Junk.Confidence.GetConfidence() < MinimumRemovalLevel)
                    results.Add(new LeftoverItemResult(item, LeftoverOutcome.Protected, Strings.Leftovers_TooUncertain));
                else
                    accepted.Add(engineItem);
            }

            if (accepted.Count == 0)
                return new LeftoverRemovalResult(results, cancellationToken.IsCancellationRequested, null);

            // Commands run before files and keys are deleted, and a service is unregistered before its file goes
            accepted = accepted.OrderByDescending(x => x.Junk is RunProcessJunk).ThenByDescending(x => x.Junk is StartupJunkNode).ToList();

            var options = new JunkRunOptions
            {
                MinimumLevel = MinimumRemovalLevel,
                DryRun = false,
                Backup = true,
                BackupDirectory = BackupDirectory(DateTime.Now),
                Installed = scan.StillInstalled
            };
            var reports = JunkExecutor.Run(accepted.Select(x => x.Junk), options, () => cancellationToken.IsCancellationRequested,
                out var cancelled);

            for (var i = 0; i < accepted.Count; i++)
            {
                results.Add(i < reports.Count
                    ? new LeftoverItemResult(accepted[i], ToLeftoverOutcome(reports[i].Status), reports[i].Error ?? string.Empty)
                    : new LeftoverItemResult(accepted[i], LeftoverOutcome.NotReached, string.Empty));
            }

            var backedUp = reports.Any(x => x.Status == JunkStatus.Deleted) && Directory.Exists(options.BackupDirectory);
            return new LeftoverRemovalResult(results, cancelled, backedUp ? options.BackupDirectory : null);
        }

        /// <summary>The engine level of <see cref="LeftoverItem.RemovalFloor" />. Bad and Unknown items are never deleted.</summary>
        internal const ConfidenceLevel MinimumRemovalLevel = ConfidenceLevel.Questionable;

        /// <summary>One time stamped folder for each removal, for the backups of the registry items.</summary>
        internal static string BackupDirectory(DateTime now)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BCU", "leftover-backup", now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
        }

        internal sealed class EngineRunResult : UninstallRunResult
        {
            public EngineRunResult(IReadOnlyList<UninstallItemStatus> items, bool cancelled, IReadOnlyList<BulkUninstallEntry> entries)
                : base(items, cancelled)
            {
                Entries = entries;
            }

            public IReadOnlyList<BulkUninstallEntry> Entries { get; }
        }

        internal sealed class EngineLeftoverItem : LeftoverItem
        {
            public EngineLeftoverItem(IJunkResult junk)
            {
                Junk = junk;
            }

            public IJunkResult Junk { get; }
        }

        internal sealed class EngineLeftoverScan : LeftoverScanResult
        {
            public EngineLeftoverScan(IReadOnlyList<LeftoverItem> items, IReadOnlyList<string> notes,
                IReadOnlyCollection<ApplicationUninstallerEntry> stillInstalled) : base(items, notes)
            {
                StillInstalled = stillInstalled;
            }

            public IReadOnlyCollection<ApplicationUninstallerEntry> StillInstalled { get; }
        }
    }
}
