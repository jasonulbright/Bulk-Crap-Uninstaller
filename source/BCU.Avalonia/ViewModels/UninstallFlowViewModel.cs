using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    public enum FlowStep
    {
        Closed = 0,
        Confirm,
        Running,
        Results,
        LeftoverScan,
        Leftovers,
        LeftoverRemoval,
        LeftoverResults
    }

    /// <summary>
    ///     Reports on the thread that created it. Without a synchronization context it reports on the calling
    ///     thread, so that a test sees each report at once.
    /// </summary>
    internal sealed class UiProgress<T> : IProgress<T>
    {
        private readonly SynchronizationContext? _context = SynchronizationContext.Current;
        private readonly Action<T> _handler;

        public UiProgress(Action<T> handler)
        {
            _handler = handler;
        }

        public void Report(T value)
        {
            if (_context == null || ReferenceEquals(_context, SynchronizationContext.Current)) _handler(value);
            else _context.Post(_ => _handler(value), null);
        }
    }

    /// <summary>
    ///     The uninstall of the selected applications, step by step: confirmation, progress, results, leftovers.
    ///     It reaches the engine only through <see cref="IUninstallService" />.
    /// </summary>
    public sealed class UninstallFlowViewModel : ObservableObject
    {
        /// <summary>The lowest confidence that is selected when the leftovers are shown.</summary>
        public const LeftoverConfidence DefaultSelectionLevel = LeftoverConfidence.Good;

        private static readonly LeftoverConfidence[] GroupOrder =
        {
            LeftoverConfidence.VeryGood, LeftoverConfidence.Good, LeftoverConfidence.Questionable,
            LeftoverConfidence.Bad, LeftoverConfidence.Unknown
        };

        private readonly IUninstallService? _service;
        private readonly RelayCommand _startCommand;
        private readonly RelayCommand _cancelCommand;
        private readonly RelayCommand _closeCommand;
        private readonly RelayCommand _findLeftoversCommand;
        private readonly RelayCommand _removeLeftoversCommand;
        private readonly RelayCommand _selectVeryGoodCommand;
        private readonly RelayCommand _selectGoodCommand;
        private readonly RelayCommand _selectNoneCommand;

        private FlowStep _step;
        private IReadOnlyList<ApplicationInfo> _applications = Array.Empty<ApplicationInfo>();
        private UninstallPlan? _plan;
        private UninstallRunResult? _runResult;
        private LeftoverScanResult? _scanResult;
        private CancellationTokenSource? _cancellation;
        private bool _machineChanged;
        private bool _updatingChecks;
        private bool _lowConfidenceConfirmed;
        private int _lowConfidenceCount;

        private bool _preferQuiet;
        private bool _isCancelRequested;
        private IReadOnlyList<PlanRowViewModel> _planRows = Array.Empty<PlanRowViewModel>();
        private IReadOnlyList<StatusRowViewModel> _statusRows = Array.Empty<StatusRowViewModel>();
        private IReadOnlyList<LeftoverGroupViewModel> _leftoverGroups = Array.Empty<LeftoverGroupViewModel>();
        private IReadOnlyList<LeftoverItemViewModel> _leftoverItems = Array.Empty<LeftoverItemViewModel>();
        private IReadOnlyList<LeftoverResultRowViewModel> _leftoverResults = Array.Empty<LeftoverResultRowViewModel>();
        private IReadOnlyList<string> _leftoverNotes = Array.Empty<string>();
        private string _progressText = string.Empty;
        private string _message = string.Empty;
        private string _backupText = string.Empty;

        public UninstallFlowViewModel(IUninstallService? service)
        {
            _service = service;

            _startCommand = new RelayCommand(() => _ = StartAsync(), () => Step == FlowStep.Confirm && RunnableCount > 0);
            _cancelCommand = new RelayCommand(Cancel, () => CanCancel);
            _closeCommand = new RelayCommand(Close, () => CanClose);
            _findLeftoversCommand = new RelayCommand(() => _ = FindLeftoversAsync(), () => CanFindLeftovers);
            _removeLeftoversCommand = new RelayCommand(() => _ = RemoveLeftoversAsync(),
                () => Step == FlowStep.Leftovers && CanRemoveLeftovers);
            _selectVeryGoodCommand = new RelayCommand(() => SelectLeftovers(LeftoverConfidence.VeryGood), () => Step == FlowStep.Leftovers);
            _selectGoodCommand = new RelayCommand(() => SelectLeftovers(LeftoverConfidence.Good), () => Step == FlowStep.Leftovers);
            _selectNoneCommand = new RelayCommand(() => SelectLeftovers(null), () => Step == FlowStep.Leftovers);
        }

        /// <summary>Raised when the flow closes. The argument is true when an uninstall or a removal ran.</summary>
        public event Action<bool>? Closed;

        /// <summary>Raised when a step starts or ends, so that the owner can update its commands.</summary>
        public event Action? StateChanged;

        public bool IsAvailable => _service != null;

        public ICommand StartCommand => _startCommand;

        /// <summary>
        ///     Confirmation and leftovers: closes without an action. Progress: asks the run to stop. Leftover
        ///     scan and removal: stops the scan or the removal.
        /// </summary>
        public ICommand CancelCommand => _cancelCommand;

        public ICommand CloseCommand => _closeCommand;
        public ICommand FindLeftoversCommand => _findLeftoversCommand;
        public ICommand RemoveLeftoversCommand => _removeLeftoversCommand;
        public ICommand SelectVeryGoodCommand => _selectVeryGoodCommand;
        public ICommand SelectGoodCommand => _selectGoodCommand;
        public ICommand SelectNoneCommand => _selectNoneCommand;

        public FlowStep Step
        {
            get => _step;
            private set
            {
                if (!SetProperty(ref _step, value)) return;
                foreach (var name in StepProperties) OnPropertyChanged(name);
                RaiseCommands();
                StateChanged?.Invoke();
            }
        }

        private static readonly string[] StepProperties =
        {
            nameof(IsOpen), nameof(IsBusy), nameof(IsConfirm), nameof(IsRunning), nameof(IsResults), nameof(IsLeftoverScan),
            nameof(IsLeftovers), nameof(IsLeftoverRemoval), nameof(IsLeftoverResults), nameof(Title), nameof(CanCancel),
            nameof(CanClose), nameof(CanFindLeftovers), nameof(ShowsStatusRows), nameof(ShowsProgress), nameof(CancelText)
        };

        public bool IsOpen => _step != FlowStep.Closed;

        /// <summary>True while an uninstall or a removal changes the computer. The window does not close then.</summary>
        public bool IsBusy => _step == FlowStep.Running || _step == FlowStep.LeftoverRemoval;

        public bool IsConfirm => _step == FlowStep.Confirm;
        public bool IsRunning => _step == FlowStep.Running;
        public bool IsResults => _step == FlowStep.Results;
        public bool IsLeftoverScan => _step == FlowStep.LeftoverScan;
        public bool IsLeftovers => _step == FlowStep.Leftovers;
        public bool IsLeftoverRemoval => _step == FlowStep.LeftoverRemoval;
        public bool IsLeftoverResults => _step == FlowStep.LeftoverResults;

        /// <summary>The progress view and the results show the same rows.</summary>
        public bool ShowsStatusRows => IsRunning || IsResults;

        public bool ShowsProgress => IsRunning || IsLeftoverScan || IsLeftoverRemoval;

        public string Title
        {
            get
            {
                switch (_step)
                {
                    case FlowStep.Running: return Strings.Flow_RunningTitle;
                    case FlowStep.Results: return Strings.Flow_ResultsTitle;
                    case FlowStep.LeftoverScan: return Strings.Flow_LeftoverScanTitle;
                    case FlowStep.Leftovers: return Strings.Flow_LeftoversTitle;
                    case FlowStep.LeftoverRemoval: return Strings.Flow_LeftoverRemovalTitle;
                    case FlowStep.LeftoverResults: return Strings.Flow_LeftoverResultsTitle;
                    default: return Strings.Flow_ConfirmTitle;
                }
            }
        }

        public bool CanCancel
        {
            get
            {
                switch (_step)
                {
                    case FlowStep.Confirm:
                    case FlowStep.Leftovers:
                        return true;
                    case FlowStep.Running:
                    case FlowStep.LeftoverScan:
                    case FlowStep.LeftoverRemoval:
                        return !_isCancelRequested;
                    default:
                        return false;
                }
            }
        }

        public string CancelText
        {
            get
            {
                switch (_step)
                {
                    case FlowStep.Running: return Strings.Run_Cancel;
                    case FlowStep.Leftovers: return Strings.Leftovers_KeepAll;
                    default: return Strings.Flow_Cancel;
                }
            }
        }

        public bool CanClose => _step == FlowStep.Results || _step == FlowStep.LeftoverResults;

        /// <summary>Leftovers are offered only after an uninstall that completed.</summary>
        public bool CanFindLeftovers => _step == FlowStep.Results && _runResult != null &&
                                        _runResult.Items.Any(x => x.Outcome == UninstallOutcome.Completed);

        // ---- Confirmation ----

        /// <summary>Use the quiet uninstaller of an application when it has one. A change builds the list again.</summary>
        public bool PreferQuiet
        {
            get => _preferQuiet;
            set
            {
                if (!SetProperty(ref _preferQuiet, value)) return;
                if (_step == FlowStep.Confirm) BuildPlan();
            }
        }

        public IReadOnlyList<PlanRowViewModel> PlanRows
        {
            get => _planRows;
            private set
            {
                if (!SetProperty(ref _planRows, value)) return;
                OnPropertyChanged(nameof(RunnableCount));
                OnPropertyChanged(nameof(SkippedCount));
                OnPropertyChanged(nameof(ConfirmSummary));
                OnPropertyChanged(nameof(StartText));
                OnPropertyChanged(nameof(HasNothingToRun));
                _startCommand.RaiseCanExecuteChanged();
            }
        }

        public int RunnableCount => _planRows.Count(x => x.WillRun);
        public int SkippedCount => _planRows.Count - RunnableCount;

        public string ConfirmSummary => string.Format(CultureInfo.CurrentCulture, Strings.Confirm_Summary, RunnableCount, SkippedCount);
        public string StartText => string.Format(CultureInfo.CurrentCulture, Strings.Confirm_Start, RunnableCount);
        public bool HasNothingToRun => RunnableCount == 0;

        // ---- Progress and results ----

        public IReadOnlyList<StatusRowViewModel> StatusRows
        {
            get => _statusRows;
            private set => SetProperty(ref _statusRows, value);
        }

        /// <summary>True after a cancel was requested and until the step ends.</summary>
        public bool IsCancelRequested
        {
            get => _isCancelRequested;
            private set
            {
                if (!SetProperty(ref _isCancelRequested, value)) return;
                OnPropertyChanged(nameof(CanCancel));
                _cancelCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>One line about the step that runs, or the summary of the step that ended.</summary>
        public string ProgressText
        {
            get => _progressText;
            private set => SetProperty(ref _progressText, value);
        }

        /// <summary>A note or an error for the current step. Empty when there is none.</summary>
        public string Message
        {
            get => _message;
            private set
            {
                if (SetProperty(ref _message, value)) OnPropertyChanged(nameof(HasMessage));
            }
        }

        public bool HasMessage => !string.IsNullOrEmpty(_message);

        // ---- Leftovers ----

        public IReadOnlyList<LeftoverGroupViewModel> LeftoverGroups
        {
            get => _leftoverGroups;
            private set
            {
                if (SetProperty(ref _leftoverGroups, value)) OnPropertyChanged(nameof(HasNoLeftovers));
            }
        }

        /// <summary>Every leftover item, in the order of the groups.</summary>
        public IReadOnlyList<LeftoverItemViewModel> LeftoverItems => _leftoverItems;

        public bool HasNoLeftovers => _leftoverGroups.Count == 0;

        public IReadOnlyList<string> LeftoverNotes
        {
            get => _leftoverNotes;
            private set
            {
                if (SetProperty(ref _leftoverNotes, value)) OnPropertyChanged(nameof(HasLeftoverNotes));
            }
        }

        public bool HasLeftoverNotes => _leftoverNotes.Count > 0;

        public int SelectedLeftoverCount => _leftoverItems.Count(x => x.IsChecked);

        public string LeftoverSelectionText => string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_Selection,
            SelectedLeftoverCount, _leftoverItems.Count);

        /// <summary>The count of the checked items whose confidence is below Good.</summary>
        public int LowConfidenceSelectedCount => _leftoverItems.Count(x => x.NeedsConfirmation);

        public bool NeedsLowConfidenceConfirmation => LowConfidenceSelectedCount > 0;

        public string LowConfidenceConfirmText => string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_ConfirmLow,
            LowConfidenceSelectedCount);

        /// <summary>
        ///     The user confirmed the checked items whose confidence is below Good. A change of the count of these
        ///     items clears it.
        /// </summary>
        public bool LowConfidenceConfirmed
        {
            get => _lowConfidenceConfirmed;
            set
            {
                if (value && !NeedsLowConfidenceConfirmation) value = false;
                if (SetProperty(ref _lowConfidenceConfirmed, value)) _removeLeftoversCommand.RaiseCanExecuteChanged();
            }
        }

        public bool CanRemoveLeftovers =>
            SelectedLeftoverCount > 0 && (!NeedsLowConfidenceConfirmation || _lowConfidenceConfirmed);

        public string RemoveLeftoversText => string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_Delete, SelectedLeftoverCount);

        public IReadOnlyList<LeftoverResultRowViewModel> LeftoverResults
        {
            get => _leftoverResults;
            private set => SetProperty(ref _leftoverResults, value);
        }

        public string BackupText
        {
            get => _backupText;
            private set
            {
                if (SetProperty(ref _backupText, value)) OnPropertyChanged(nameof(HasBackupText));
            }
        }

        public bool HasBackupText => !string.IsNullOrEmpty(_backupText);

        // ---- Steps ----

        /// <summary>Shows the confirmation for the applications. Nothing runs before <see cref="StartAsync" />.</summary>
        public void Open(IReadOnlyList<ApplicationInfo> applications, bool preferQuiet)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            if (_service == null) throw new InvalidOperationException("No uninstall service.");
            if (IsOpen) throw new InvalidOperationException("The uninstall flow is already open.");
            if (applications.Count == 0) throw new ArgumentException("No application is selected.", nameof(applications));

            Reset();
            _applications = applications.ToList();
            _preferQuiet = preferQuiet;
            OnPropertyChanged(nameof(PreferQuiet));
            BuildPlan();
            Step = FlowStep.Confirm;
        }

        private void BuildPlan()
        {
            _plan = _service!.CreatePlan(_applications, _preferQuiet);
            PlanRows = _plan.Items.Select(x => new PlanRowViewModel(x)).ToList();
        }

        public async Task StartAsync()
        {
            if (_step != FlowStep.Confirm || _plan == null || RunnableCount == 0) return;

            var plan = _plan;
            var cancellation = BeginStep();
            StatusRows = plan.Items.Select(x => new StatusRowViewModel(InitialStatus(x))).ToList();
            ProgressText = RunProgress();
            Message = string.Empty;
            // The list of applications is read again after the flow, also when the run fails half way.
            _machineChanged = true;
            Step = FlowStep.Running;

            try
            {
                var progress = new UiProgress<IReadOnlyList<UninstallItemStatus>>(statuses =>
                {
                    if (_step != FlowStep.Running || !ReferenceEquals(_cancellation, cancellation)) return;
                    ApplyStatuses(statuses);
                    ProgressText = RunProgress();
                });
                var result = await _service!.RunAsync(plan, progress, cancellation.Token);

                _runResult = result;
                ApplyStatuses(result.Items);
                ProgressText = ResultsSummary(result);
                Message = result.Cancelled ? Strings.Results_Cancelled : string.Empty;
            }
            catch (Exception ex)
            {
                _runResult = null;
                ProgressText = string.Empty;
                Message = string.Format(CultureInfo.CurrentCulture, Strings.Run_Failed, ex.Message);
            }
            finally
            {
                EndStep(cancellation);
            }

            Step = FlowStep.Results;
        }

        public async Task FindLeftoversAsync()
        {
            if (!CanFindLeftovers) return;

            var run = _runResult!;
            var cancellation = BeginStep();
            ProgressText = Strings.Leftovers_Scanning;
            Message = string.Empty;
            Step = FlowStep.LeftoverScan;

            LeftoverScanResult? scan = null;
            string failure;
            try
            {
                var progress = new UiProgress<string>(text =>
                {
                    if (_step == FlowStep.LeftoverScan && ReferenceEquals(_cancellation, cancellation) && !string.IsNullOrEmpty(text))
                        ProgressText = text;
                });
                scan = await _service!.FindLeftoversAsync(run, progress, cancellation.Token);
                failure = string.Empty;
            }
            catch (OperationCanceledException)
            {
                failure = Strings.Leftovers_ScanCancelled;
            }
            catch (Exception ex)
            {
                failure = string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_ScanFailed, ex.Message);
            }
            finally
            {
                EndStep(cancellation);
            }

            if (scan == null)
            {
                // The results of the uninstall are shown again, with the reason that no leftovers are listed.
                ProgressText = ResultsSummary(run);
                Message = failure;
                Step = FlowStep.Results;
                return;
            }

            ShowLeftovers(scan);
        }

        private void ShowLeftovers(LeftoverScanResult scan)
        {
            _scanResult = scan;

            // A scan with a problem offers nothing, whatever items it carries.
            var items = scan.Problem == null ? scan.Items : Array.Empty<LeftoverItem>();
            var rows = new List<LeftoverItemViewModel>(items.Count);
            var groups = new List<LeftoverGroupViewModel>();
            foreach (var confidence in GroupOrder)
            {
                var groupRows = items.Where(x => x.Confidence == confidence)
                    .OrderBy(x => x.Application, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(x => x.Path, StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => new LeftoverItemViewModel(x, OnLeftoverCheckedChanged))
                    .ToList();
                if (groupRows.Count == 0) continue;
                groups.Add(new LeftoverGroupViewModel(confidence, groupRows));
                rows.AddRange(groupRows);
            }

            _leftoverItems = rows;
            OnPropertyChanged(nameof(LeftoverItems));
            LeftoverGroups = groups;
            LeftoverNotes = scan.Notes;
            Message = scan.Problem ?? string.Empty;
            ProgressText = string.Empty;
            SelectLeftovers(DefaultSelectionLevel);
            Step = FlowStep.Leftovers;
        }

        /// <summary>
        ///     Checks the items at or above the level and clears every other item. Null clears all. A level below
        ///     <see cref="LeftoverConfidence.Good" /> is not accepted: an item of a lower confidence is only
        ///     selected one at a time.
        /// </summary>
        public void SelectLeftovers(LeftoverConfidence? minimum)
        {
            if (minimum.HasValue && minimum.Value < LeftoverConfidence.Good)
                throw new ArgumentOutOfRangeException(nameof(minimum));

            _updatingChecks = true;
            try
            {
                foreach (var item in _leftoverItems)
                    item.IsChecked = minimum.HasValue && item.CanSelect && item.Confidence >= minimum.Value;
            }
            finally
            {
                _updatingChecks = false;
            }
            UpdateLeftoverSelection();
        }

        private void OnLeftoverCheckedChanged()
        {
            if (!_updatingChecks) UpdateLeftoverSelection();
        }

        private void UpdateLeftoverSelection()
        {
            var lowCount = LowConfidenceSelectedCount;
            if (lowCount != _lowConfidenceCount)
            {
                _lowConfidenceCount = lowCount;
                _lowConfidenceConfirmed = false;
                OnPropertyChanged(nameof(LowConfidenceConfirmed));
                OnPropertyChanged(nameof(LowConfidenceSelectedCount));
                OnPropertyChanged(nameof(NeedsLowConfidenceConfirmation));
                OnPropertyChanged(nameof(LowConfidenceConfirmText));
            }
            OnPropertyChanged(nameof(SelectedLeftoverCount));
            OnPropertyChanged(nameof(LeftoverSelectionText));
            OnPropertyChanged(nameof(RemoveLeftoversText));
            _removeLeftoversCommand.RaiseCanExecuteChanged();
        }

        public async Task RemoveLeftoversAsync()
        {
            if (_step != FlowStep.Leftovers || _scanResult == null) return;

            var scan = _scanResult;
            var selected = _leftoverItems.Where(x => x.IsChecked && x.CanSelect).Select(x => x.Item).ToList();
            if (selected.Count == 0 || !CanRemoveLeftovers) return;

            var cancellation = BeginStep();
            ProgressText = string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_Removing, selected.Count);
            Message = string.Empty;
            _machineChanged = true;
            Step = FlowStep.LeftoverRemoval;

            try
            {
                var result = await _service!.RemoveLeftoversAsync(scan, selected, cancellation.Token);
                LeftoverResults = result.Items.Select(x => new LeftoverResultRowViewModel(x)).ToList();
                ProgressText = string.Format(CultureInfo.CurrentCulture, Strings.LeftoverResults_Summary,
                    Count(result, LeftoverOutcome.Deleted), Count(result, LeftoverOutcome.Failed),
                    Count(result, LeftoverOutcome.Protected), Count(result, LeftoverOutcome.AlreadyRemoved),
                    Count(result, LeftoverOutcome.NotReached));
                Message = result.Cancelled ? Strings.LeftoverResults_Cancelled : string.Empty;
                BackupText = string.IsNullOrEmpty(result.BackupDirectory)
                    ? string.Empty
                    : string.Format(CultureInfo.CurrentCulture, Strings.LeftoverResults_Backup, result.BackupDirectory);
            }
            catch (Exception ex)
            {
                LeftoverResults = Array.Empty<LeftoverResultRowViewModel>();
                ProgressText = string.Empty;
                Message = string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_RemovalFailed, ex.Message);
            }
            finally
            {
                EndStep(cancellation);
            }

            Step = FlowStep.LeftoverResults;
        }

        private static int Count(LeftoverRemovalResult result, LeftoverOutcome outcome)
        {
            return result.Items.Count(x => x.Outcome == outcome);
        }

        /// <summary>See <see cref="CancelCommand" />.</summary>
        public void Cancel()
        {
            switch (_step)
            {
                case FlowStep.Confirm:
                case FlowStep.Leftovers:
                    Close();
                    break;
                case FlowStep.Running:
                    if (IsCancelRequested) break;
                    Message = Strings.Run_CancelRequested;
                    IsCancelRequested = true;
                    _cancellation?.Cancel();
                    break;
                case FlowStep.LeftoverScan:
                case FlowStep.LeftoverRemoval:
                    if (IsCancelRequested) break;
                    IsCancelRequested = true;
                    _cancellation?.Cancel();
                    break;
            }
        }

        /// <summary>Closes the flow. It does nothing while an uninstall, a scan or a removal runs.</summary>
        public void Close()
        {
            if (_step == FlowStep.Closed || ShowsProgress) return;

            var changed = _machineChanged;
            Reset();
            Step = FlowStep.Closed;
            Closed?.Invoke(changed);
        }

        private CancellationTokenSource BeginStep()
        {
            var cancellation = new CancellationTokenSource();
            _cancellation = cancellation;
            IsCancelRequested = false;
            return cancellation;
        }

        private void EndStep(CancellationTokenSource cancellation)
        {
            if (ReferenceEquals(_cancellation, cancellation)) _cancellation = null;
            cancellation.Dispose();
            IsCancelRequested = false;
        }

        private void Reset()
        {
            _applications = Array.Empty<ApplicationInfo>();
            _plan = null;
            _runResult = null;
            _scanResult = null;
            _machineChanged = false;
            _leftoverItems = Array.Empty<LeftoverItemViewModel>();
            OnPropertyChanged(nameof(LeftoverItems));
            PlanRows = Array.Empty<PlanRowViewModel>();
            StatusRows = Array.Empty<StatusRowViewModel>();
            LeftoverGroups = Array.Empty<LeftoverGroupViewModel>();
            LeftoverResults = Array.Empty<LeftoverResultRowViewModel>();
            LeftoverNotes = Array.Empty<string>();
            ProgressText = string.Empty;
            Message = string.Empty;
            BackupText = string.Empty;
            UpdateLeftoverSelection();
        }

        private static UninstallItemStatus InitialStatus(UninstallPlanItem item)
        {
            return new UninstallItemStatus
            {
                Id = item.Application.Id,
                Name = item.Application.Name,
                Outcome = item.State switch
                {
                    PlanState.WillRun => UninstallOutcome.Waiting,
                    PlanState.Protected => UninstallOutcome.Protected,
                    PlanState.Invalid => UninstallOutcome.Invalid,
                    _ => UninstallOutcome.Skipped
                },
                Message = item.Reason
            };
        }

        /// <summary>
        ///     Updates each row with the status of the same application: the same id, or the same name for a
        ///     status that has no id. The rows keep their order, whatever the order of the statuses is. A row with
        ///     no status keeps its state. A status with no row is added at the end.
        /// </summary>
        private void ApplyStatuses(IReadOnlyList<UninstallItemStatus> statuses)
        {
            var free = _statusRows.ToList();
            var added = new List<StatusRowViewModel>();
            foreach (var status in statuses)
            {
                var hasId = !string.IsNullOrEmpty(status.Id);
                var row = free.FirstOrDefault(x => hasId
                    ? string.Equals(x.Id, status.Id, StringComparison.Ordinal)
                    : string.Equals(x.Name, status.Name, StringComparison.Ordinal));
                if (row == null)
                {
                    added.Add(new StatusRowViewModel(status));
                    continue;
                }

                // A row takes one status, so two applications with the same name do not share a row
                free.Remove(row);
                row.Update(status);
            }

            if (added.Count > 0) StatusRows = _statusRows.Concat(added).ToList();
        }

        private string RunProgress()
        {
            var finished = _statusRows.Count(x => x.Outcome != UninstallOutcome.Waiting && x.Outcome != UninstallOutcome.Running);
            return string.Format(CultureInfo.CurrentCulture, Strings.Run_Progress, finished, _statusRows.Count);
        }

        public static string ResultsSummary(UninstallRunResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            int Of(UninstallOutcome outcome) => result.Items.Count(x => x.Outcome == outcome);

            var culture = CultureInfo.CurrentCulture;
            var text = string.Format(culture, Strings.Results_Summary, Of(UninstallOutcome.Completed), Of(UninstallOutcome.Failed),
                Of(UninstallOutcome.Skipped), Of(UninstallOutcome.Protected), Of(UninstallOutcome.Invalid));
            var stillRunning = Of(UninstallOutcome.StillRunning);
            return stillRunning == 0
                ? text
                : text + " " + string.Format(culture, Strings.Results_StillRunning, stillRunning);
        }

        private void RaiseCommands()
        {
            _startCommand.RaiseCanExecuteChanged();
            _cancelCommand.RaiseCanExecuteChanged();
            _closeCommand.RaiseCanExecuteChanged();
            _findLeftoversCommand.RaiseCanExecuteChanged();
            _removeLeftoversCommand.RaiseCanExecuteChanged();
            _selectVeryGoodCommand.RaiseCanExecuteChanged();
            _selectGoodCommand.RaiseCanExecuteChanged();
            _selectNoneCommand.RaiseCanExecuteChanged();
        }
    }
}
