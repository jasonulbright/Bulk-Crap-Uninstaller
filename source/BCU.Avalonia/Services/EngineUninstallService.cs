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
using UninstallTools;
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
    ///     leftovers are offered and the same guards when they are deleted.
    /// </summary>
    public sealed class EngineUninstallService : IUninstallService
    {
        private readonly EngineSession _session;
        private readonly Func<bool> _isElevated;
        private readonly Action<BulkUninstallTask> _startTask;

        public EngineUninstallService(EngineSession session) : this(session, IsAdministrator, task => task.Start())
        {
        }

        /// <param name="isElevated">The check for administrator rights.</param>
        /// <param name="startTask">Starts the uninstall task. It is called only when an application waits to run.</param>
        internal EngineUninstallService(EngineSession session, Func<bool> isElevated, Action<BulkUninstallTask> startTask)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _isElevated = isElevated ?? throw new ArgumentNullException(nameof(isElevated));
            _startTask = startTask ?? throw new ArgumentNullException(nameof(startTask));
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

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, bool preferQuiet)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));

            var quietOnly = IsQuietOnly(preferQuiet);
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
                items.Add(new UninstallPlanItem
                {
                    Application = application,
                    Method = GetMethod(entry.UninstallerKind, WingetFallback.IsPreferredPortable(entry),
                        entry.QuietUninstallPossible, preferQuiet),
                    State = ToPlanState(status),
                    Reason = NotRunReason(status, entry, quietOnly)
                });
            }
            return new UninstallPlan(items, preferQuiet);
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
                        : reason;
                default:
                    return string.Empty;
            }
        }

        public Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (GetUnavailableReason() is { } unavailable) throw new InvalidOperationException(unavailable);

            return Task.Run(() => Run(plan, progress, cancellationToken), CancellationToken.None);
        }

        private UninstallRunResult Run(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            var quietOnly = IsQuietOnly(plan.PreferQuiet);

            // The plan gives only the applications and the quiet choice. The status of each application is
            // worked out again here, so a plan can not make a protected or invalid application run.
            var applications = new List<ApplicationInfo>();
            var entries = new List<ApplicationUninstallerEntry>();
            var missing = new List<UninstallItemStatus>();
            foreach (var item in plan.Items)
            {
                if (_session.TryGet(item.Application.Id, out var entry) && entry != null)
                {
                    applications.Add(item.Application);
                    entries.Add(entry);
                }
                else
                {
                    missing.Add(new UninstallItemStatus
                    {
                        Id = item.Application.Id, Name = item.Application.Name, Outcome = UninstallOutcome.Skipped,
                        Message = Strings.Reason_NotInList
                    });
                }
            }

            if (entries.Count == 0)
                return new EngineRunResult(missing, cancellationToken.IsCancellationRequested, Array.Empty<BulkUninstallEntry>());

            var targets = UninstallTargets.Create(entries, false, quietOnly);

            IReadOnlyList<UninstallItemStatus> Snapshot(IReadOnlyCollection<BulkUninstallEntry> stillRunning)
            {
                var statuses = new List<UninstallItemStatus>(targets.Count + missing.Count);
                for (var i = 0; i < targets.Count; i++)
                    statuses.Add(Describe(applications[i], targets[i], stillRunning.Contains(targets[i]), quietOnly));
                statuses.AddRange(missing);
                return statuses;
            }

            // No task exists when nothing waits to run, so nothing can start
            if (targets.All(x => x.CurrentStatus != UninstallStatus.Waiting))
                return new EngineRunResult(Snapshot(Array.Empty<BulkUninstallEntry>()), cancellationToken.IsCancellationRequested, targets);

            var task = UninstallManager.CreateBulkUninstallTask(targets,
                new BulkUninstallConfiguration(false, plan.PreferQuiet, false, true, true) { QuietOnly = quietOnly });

            using var done = new ManualResetEventSlim(false);
            task.OnStatusChanged += (_, _) =>
            {
                progress?.Report(Snapshot(Array.Empty<BulkUninstallEntry>()));
                if (task.Finished) done.Set();
            };

            _startTask(task);
            var stillRunning = UninstallWait.Run(task, done, () => cancellationToken.IsCancellationRequested,
                UninstallWait.DefaultGrace, TimeSpan.FromMilliseconds(200));

            return new EngineRunResult(Snapshot(stillRunning), cancellationToken.IsCancellationRequested, task.AllUninstallersList.ToList());
        }

        private static UninstallItemStatus Describe(ApplicationInfo application, BulkUninstallEntry entry, bool stillRunning, bool quietOnly)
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
            var message = entry.CurrentError?.Message;
            if (string.IsNullOrEmpty(message)) message = NotRunReason(status, entry.UninstallerEntry, quietOnly);
            if (string.IsNullOrEmpty(message)) message = entry.CompletionNote;

            return new UninstallItemStatus
            {
                Id = application.Id,
                Name = application.Name,
                Outcome = ToOutcome(status),
                Message = message ?? string.Empty,
                FailedItems = entry.FailedItems.Select(x => new FailedItemInfo(x.Path, x.ReasonText, x.Message)).ToList()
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

            // Only an application whose uninstall is verified has leftovers that are offered.
            var removed = UninstallVerifier.UninstalledEntries(run.Entries, null, out var notVerified);
            if (removed.Count == 0)
                return new LeftoverScanResult(Array.Empty<LeftoverItem>(), notVerified);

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
            return new EngineLeftoverScan(items, notVerified, stillInstalled);
        }

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken)
        {
            if (scan is not EngineLeftoverScan engineScan) throw new ArgumentException("The scan is not a scan of this service.", nameof(scan));
            if (selected == null) throw new ArgumentNullException(nameof(selected));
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
