using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     An uninstall service for tests, for the designer and for the sample data switch. It starts no
    ///     uninstaller, deletes nothing and reads nothing from the computer.
    /// </summary>
    public sealed class FakeUninstallService : IUninstallService
    {
        public const string StoreKind = "Windows Store App";
        public const string FolderKind = "Folder removal";
        public const string WingetKind = "Winget";

        /// <summary>Returned by <see cref="GetUnavailableReason" />. Null lets an uninstall start.</summary>
        public string? UnavailableReason { get; set; }

        /// <summary>Outcome of an application by name. An application that is not listed completes.</summary>
        public Dictionary<string, UninstallItemStatus> Outcomes { get; } = new(StringComparer.Ordinal);

        /// <summary>
        ///     When set, the run waits for it before each application. A test completes it to let the run go on,
        ///     or cancels the run while it waits.
        /// </summary>
        public TaskCompletionSource<bool>? RunGate { get; set; }

        /// <summary>When set, the leftover scan waits for it.</summary>
        public TaskCompletionSource<bool>? ScanGate { get; set; }

        /// <summary>The result of the leftover scan. Null gives sample items for the completed applications.</summary>
        public LeftoverScanResult? Leftovers { get; set; }

        /// <summary>Outcome of the removal of a leftover by path. An item that is not listed is deleted.</summary>
        public Dictionary<string, LeftoverItemResult> RemovalOutcomes { get; } = new(StringComparer.Ordinal);

        /// <summary>The programs that the check for running programs finds.</summary>
        public List<RunningProcessInfo> RunningProcesses { get; } = new();

        /// <summary>When set, the check for running programs fails with this text.</summary>
        public string? ProcessCheckError { get; set; }

        /// <summary>The count of the checks for running programs.</summary>
        public int ProcessChecks { get; private set; }

        /// <summary>Names of Store apps that the user of the program does not have. They are skipped unless the scope is all users.</summary>
        public HashSet<string> StoreAppsOfOtherUsers { get; } = new(StringComparer.Ordinal);

        /// <summary>Added to the notes of every run.</summary>
        public List<string> RunNotes { get; } = new();

        public List<UninstallPlan> Runs { get; } = new();
        public List<UninstallRunResult> LeftoverScans { get; } = new();
        public List<IReadOnlyList<LeftoverItem>> Removals { get; } = new();

        /// <summary>The programs that the check before a removal of leftovers finds.</summary>
        public List<RunningProcessInfo> LeftoverProcesses { get; } = new();

        /// <summary>The count of the checks for running programs before a removal of leftovers.</summary>
        public int LeftoverProcessChecks { get; private set; }

        /// <summary>Each list of programs that the service was asked to stop.</summary>
        public List<IReadOnlyList<RunningProcessInfo>> StopRequests { get; } = new();

        /// <summary>Outcome of the stop of a program by its process number. A program that is not listed here is stopped.</summary>
        public Dictionary<int, ProcessStopResult> StopOutcomes { get; } = new();

        /// <summary>When set, a stop waits for it.</summary>
        public TaskCompletionSource<bool>? StopGate { get; set; }

        /// <summary>Returned by <see cref="CanRestartElevated" />.</summary>
        public bool RestartPossible { get; set; }

        /// <summary>Returned by <see cref="RestartElevated" />. Null reports a start.</summary>
        public string? RestartProblem { get; set; }

        /// <summary>The count of the calls of <see cref="RestartElevated" />.</summary>
        public int RestartRequests { get; private set; }

        public string? GetUnavailableReason() => UnavailableReason;

        public Task<IReadOnlyList<RunningProcessInfo>> FindLeftoverProcessesAsync(LeftoverScanResult scan,
            IReadOnlyList<LeftoverItem> selected, CancellationToken cancellationToken)
        {
            if (scan == null) throw new ArgumentNullException(nameof(scan));
            if (selected == null) throw new ArgumentNullException(nameof(selected));
            LeftoverProcessChecks++;

            if (ProcessCheckError != null)
                return Task.FromException<IReadOnlyList<RunningProcessInfo>>(new InvalidOperationException(ProcessCheckError));
            return Task.FromResult<IReadOnlyList<RunningProcessInfo>>(LeftoverProcesses.ToList());
        }

        /// <summary>Acts the stop out: a stopped program leaves the lists of running programs. No program is touched.</summary>
        public async Task<IReadOnlyList<ProcessStopResult>> StopProcessesAsync(IReadOnlyList<RunningProcessInfo> processes,
            CancellationToken cancellationToken)
        {
            if (processes == null) throw new ArgumentNullException(nameof(processes));
            StopRequests.Add(processes.ToList());
            await WaitFor(StopGate, cancellationToken).ConfigureAwait(false);

            var results = new List<ProcessStopResult>(processes.Count);
            foreach (var process in processes)
            {
                if (!RunningProcesses.Contains(process) && !LeftoverProcesses.Contains(process))
                {
                    results.Add(new ProcessStopResult(process, ProcessStopOutcome.Refused, Strings.Stop_NotListed));
                    continue;
                }
                if (!process.CanStop)
                {
                    results.Add(new ProcessStopResult(process, ProcessStopOutcome.Refused, Strings.Stop_LoadsFileOnly));
                    continue;
                }

                var result = StopOutcomes.TryGetValue(process.Id, out var outcome)
                    ? outcome with { Process = process }
                    : new ProcessStopResult(process, ProcessStopOutcome.Stopped, string.Empty);
                if (result.Outcome is ProcessStopOutcome.Stopped or ProcessStopOutcome.AlreadyEnded)
                {
                    RunningProcesses.Remove(process);
                    LeftoverProcesses.Remove(process);
                }
                results.Add(result);
            }
            return results;
        }

        public bool CanRestartElevated() => RestartPossible;

        public ElevationRestartResult RestartElevated()
        {
            RestartRequests++;
            return new ElevationRestartResult(RestartProblem == null, RestartProblem ?? string.Empty);
        }

        public UninstallPlan CreatePlan(IReadOnlyList<ApplicationInfo> applications, UninstallOptions options)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            if (options == null) throw new ArgumentNullException(nameof(options));

            return new UninstallPlan(applications.Select(x => PlanItem(x, options)).ToList(), options);
        }

        /// <summary>When set, the check for running programs of an uninstall waits for it, as a slow process list does.</summary>
        public TaskCompletionSource<bool>? ProcessCheckGate { get; set; }

        public async Task<IReadOnlyList<RunningProcessInfo>> FindRunningProcessesAsync(UninstallPlan plan, CancellationToken cancellationToken)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            ProcessChecks++;
            if (ProcessCheckGate != null) await ProcessCheckGate.Task.ConfigureAwait(true);

            if (ProcessCheckError != null)
                throw new InvalidOperationException(ProcessCheckError);
            return RunningProcesses.ToList();
        }

        private UninstallPlanItem PlanItem(ApplicationInfo application, UninstallOptions options)
        {
            var preferQuiet = options.PreferQuiet;
            var method = application.UninstallerKind switch
            {
                StoreKind => UninstallMethod.Store,
                FolderKind => UninstallMethod.FolderDelete,
                WingetKind => UninstallMethod.Winget,
                _ => preferQuiet && application.QuietUninstallPossible ? UninstallMethod.Quiet : UninstallMethod.Loud
            };

            var state = PlanState.WillRun;
            var reason = string.Empty;
            if (!application.HasValidUninstaller)
            {
                state = PlanState.Invalid;
                reason = Strings.Reason_Invalid;
            }
            else if (application.IsProtected)
            {
                state = PlanState.Protected;
                reason = Strings.Reason_Protected;
            }
            else if (method == UninstallMethod.Store && options.StoreScope == StoreRemovalScope.CurrentUser &&
                     StoreAppsOfOtherUsers.Contains(application.Name))
            {
                state = PlanState.Skipped;
                reason = Strings.Reason_StoreNotForThisUser;
            }

            return new UninstallPlanItem { Application = application, Method = method, State = state, Reason = reason };
        }

        public async Task<UninstallRunResult> RunAsync(UninstallPlan plan, IProgress<IReadOnlyList<UninstallItemStatus>>? progress,
            CancellationToken cancellationToken)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            Runs.Add(plan);

            var statuses = plan.Items.Select(x => new UninstallItemStatus
            {
                Id = x.Application.Id,
                Name = x.Application.Name,
                Outcome = x.State switch
                {
                    PlanState.WillRun => UninstallOutcome.Waiting,
                    PlanState.Protected => UninstallOutcome.Protected,
                    PlanState.Invalid => UninstallOutcome.Invalid,
                    _ => UninstallOutcome.Skipped
                },
                Message = x.Reason
            }).ToList();
            progress?.Report(statuses.ToList());

            var cancelled = false;
            for (var i = 0; i < statuses.Count; i++)
            {
                if (statuses[i].Outcome != UninstallOutcome.Waiting) continue;

                if (!cancelled)
                {
                    await WaitFor(RunGate, cancellationToken).ConfigureAwait(false);
                    cancelled = cancellationToken.IsCancellationRequested;
                }

                if (cancelled)
                {
                    statuses[i] = statuses[i] with { Outcome = UninstallOutcome.Skipped };
                    continue;
                }

                statuses[i] = statuses[i] with { Outcome = UninstallOutcome.Running };
                progress?.Report(statuses.ToList());

                statuses[i] = Outcomes.TryGetValue(statuses[i].Name, out var outcome)
                    ? outcome with { Id = statuses[i].Id, Name = statuses[i].Name }
                    : statuses[i] with { Outcome = UninstallOutcome.Completed };
                progress?.Report(statuses.ToList());
            }

            if (cancelled) progress?.Report(statuses.ToList());

            var notes = new List<string>();
            if (plan.Options.Simulate) notes.Add(Strings.Note_Simulated);
            notes.AddRange(RunNotes);
            return new UninstallRunResult(statuses, cancelled) { Simulated = plan.Options.Simulate, Notes = notes };
        }

        public async Task<LeftoverScanResult> FindLeftoversAsync(UninstallRunResult run, IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            LeftoverScans.Add(run);

            await WaitFor(ScanGate, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            var scan = Leftovers ?? new LeftoverScanResult(run.Items
                .Where(x => x.Outcome == UninstallOutcome.Completed)
                .SelectMany(x => SampleLeftovers(x.Name))
                .ToList());
            return run.Simulated && !scan.IsPreview
                ? new LeftoverScanResult(scan.Items, scan.Notes, scan.Problem) { IsPreview = true }
                : scan;
        }

        /// <summary>The applications of each scan for an uninstall by hand.</summary>
        public List<IReadOnlyList<ApplicationInfo>> ManualScans { get; } = new();

        public async Task<LeftoverScanResult> FindItemsOfInstalledAsync(IReadOnlyList<ApplicationInfo> applications, IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            ManualScans.Add(applications.ToList());

            await WaitFor(ScanGate, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            var preview = UnavailableReason != null;
            if (Leftovers != null)
                return new LeftoverScanResult(Leftovers.Items, Leftovers.Notes, Leftovers.Problem) { IsPreview = preview || Leftovers.IsPreview };

            var notes = applications.Where(x => x.IsProtected)
                .Select(x => string.Format(System.Globalization.CultureInfo.CurrentCulture, Strings.Manual_NoteProtected, x.Name))
                .ToList();
            var items = applications.Where(x => !x.IsProtected).SelectMany(x => SampleLeftovers(x.Name)).ToList();
            return new LeftoverScanResult(items, notes) { IsPreview = preview };
        }

        public Task<LeftoverRemovalResult> RemoveLeftoversAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected,
            CancellationToken cancellationToken)
        {
            if (scan == null) throw new ArgumentNullException(nameof(scan));
            if (selected == null) throw new ArgumentNullException(nameof(selected));
            if (scan.IsPreview) throw new InvalidOperationException(Strings.Leftovers_PreviewOnly);
            Removals.Add(selected.ToList());

            var results = new List<LeftoverItemResult>(selected.Count);
            var cancelled = false;
            foreach (var item in selected)
            {
                cancelled = cancelled || cancellationToken.IsCancellationRequested;
                if (cancelled)
                    results.Add(new LeftoverItemResult(item, LeftoverOutcome.NotReached, string.Empty));
                else if (item.IsProtected || item.IsBelowRemovalFloor || !scan.Items.Contains(item))
                    results.Add(new LeftoverItemResult(item, LeftoverOutcome.Protected, item.ProtectedReason));
                else if (RemovalOutcomes.TryGetValue(item.Path, out var outcome))
                    results.Add(outcome with { Item = item });
                else
                    results.Add(new LeftoverItemResult(item, LeftoverOutcome.Deleted, string.Empty));
            }

            return Task.FromResult(new LeftoverRemovalResult(results, cancelled));
        }

        /// <summary>Completes when the gate does or when the token is cancelled. Completes at once without a gate.</summary>
        private static async Task WaitFor(TaskCompletionSource<bool>? gate, CancellationToken cancellationToken)
        {
            if (gate == null) return;

            var cancel = new TaskCompletionSource<bool>();
            using (cancellationToken.Register(() => cancel.TrySetResult(true)))
                await Task.WhenAny(gate.Task, cancel.Task).ConfigureAwait(false);
        }

        public static IReadOnlyList<LeftoverItem> SampleLeftovers(string application)
        {
            return new[]
            {
                new LeftoverItem
                {
                    Path = @"C:\Program Files\" + application, Application = application, Kind = "Program folder",
                    Confidence = LeftoverConfidence.VeryGood
                },
                new LeftoverItem
                {
                    Path = @"HKEY_CURRENT_USER\Software\" + application, Application = application, Kind = "Registry key",
                    Confidence = LeftoverConfidence.Good
                },
                new LeftoverItem
                {
                    Path = @"C:\ProgramData\" + application + @"\cache", Application = application, Kind = "Program data",
                    Confidence = LeftoverConfidence.Questionable
                },
                new LeftoverItem
                {
                    Path = @"C:\Users\Example\AppData\Roaming\Shared Tools", Application = application, Kind = "User data",
                    Confidence = LeftoverConfidence.Bad
                },
                new LeftoverItem
                {
                    Path = @"C:\Program Files\Common Files\" + application, Application = application, Kind = "Program folder",
                    Confidence = LeftoverConfidence.Good, IsProtected = true,
                    ProtectedReason = "The folder is in a shared folder of Windows."
                }
            };
        }
    }
}
