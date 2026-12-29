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
        private readonly RelayCommand _requestStopCommand;
        private readonly RelayCommand _confirmStopCommand;
        private readonly RelayCommand _cancelStopCommand;
        private readonly RelayCommand _requestRestartCommand;
        private readonly RelayCommand _confirmRestartCommand;
        private readonly RelayCommand _cancelRestartCommand;

        private bool _isStoppingProcesses;
        private bool _isStopConfirmVisible;
        private string _processStopText = string.Empty;
        private IReadOnlyList<string> _processStopNotes = Array.Empty<string>();
        private bool _canRestartElevated;
        private bool _isRestartConfirmVisible;
        private string _restartMessage = string.Empty;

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

        private bool _isEasy;
        private bool _cleanUpLeftovers = true;
        private int _easyHiddenLeftovers;
        private bool _preferQuiet;
        private bool _simulate;
        private string? _realRunBlockedReason;
        private bool _createRestorePoint;
        private bool _checkRunningProcesses = true;
        private bool _storeAllUsers;
        private bool _storeDeprovision;
        private bool _runCommands;
        private string _preCommandsText = string.Empty;
        private string _postCommandsText = string.Empty;
        private int _planVersion;
        private bool _isCheckingProcesses;
        private bool _hasRunningProcessWarning;
        private bool _runningProcessesAcknowledged;
        private string _runningProcessText = string.Empty;
        private IReadOnlyList<RunningProcessRowViewModel> _runningProcesses = Array.Empty<RunningProcessRowViewModel>();
        private IReadOnlyList<string> _runNotes = Array.Empty<string>();
        private bool _isSimulatedRun;
        private bool _isLeftoverPreview;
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

            _startCommand = new RelayCommand(() => _ = StartAsync(),
                () => Step == FlowStep.Confirm && RunnableCount > 0 && !IsProcessWorkRunning);
            _cancelCommand = new RelayCommand(Cancel, () => CanCancel);
            _closeCommand = new RelayCommand(Close, () => CanClose);
            _findLeftoversCommand = new RelayCommand(() => _ = FindLeftoversAsync(), () => CanFindLeftovers);
            _removeLeftoversCommand = new RelayCommand(() => _ = RemoveLeftoversAsync(),
                () => Step == FlowStep.Leftovers && CanRemoveLeftovers && !IsProcessWorkRunning);
            _selectVeryGoodCommand = new RelayCommand(() => SelectLeftovers(LeftoverConfidence.VeryGood), () => CanSelectLeftovers);
            _selectGoodCommand = new RelayCommand(() => SelectLeftovers(LeftoverConfidence.Good), () => CanSelectLeftovers);
            _selectNoneCommand = new RelayCommand(() => SelectLeftovers(null), () => CanSelectLeftovers);

            _requestStopCommand = new RelayCommand(() => IsStopConfirmVisible = true, () => CanOfferStop);
            _confirmStopCommand = new RelayCommand(() => _ = StopProcessesAsync(), () => _isStopConfirmVisible && CanOfferStop);
            _cancelStopCommand = new RelayCommand(() => IsStopConfirmVisible = false, () => _isStopConfirmVisible);
            _requestRestartCommand = new RelayCommand(() => IsRestartConfirmVisible = true, () => CanRestartElevated);
            _confirmRestartCommand = new RelayCommand(ConfirmRestart, () => _isRestartConfirmVisible && CanRestartElevated);
            _cancelRestartCommand = new RelayCommand(() => IsRestartConfirmVisible = false, () => _isRestartConfirmVisible);
        }

        /// <summary>Raised before the program is started again with administrator rights, so that the owner can save its state.</summary>
        public event Action? RestartStarting;

        /// <summary>Raised after the program started again with administrator rights. This program must close.</summary>
        public event Action? RestartStarted;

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

        /// <summary>Shows the question whether the listed programs are stopped. It stops nothing.</summary>
        public ICommand RequestStopProcessesCommand => _requestStopCommand;

        /// <summary>The answer "yes" to the question of <see cref="RequestStopProcessesCommand" />: stops the listed programs.</summary>
        public ICommand ConfirmStopProcessesCommand => _confirmStopCommand;

        public ICommand CancelStopProcessesCommand => _cancelStopCommand;

        /// <summary>Shows the question whether the program starts again with administrator rights. It starts nothing.</summary>
        public ICommand RequestRestartCommand => _requestRestartCommand;

        /// <summary>The answer "yes" to the question of <see cref="RequestRestartCommand" />.</summary>
        public ICommand ConfirmRestartCommand => _confirmRestartCommand;

        public ICommand CancelRestartCommand => _cancelRestartCommand;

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
            nameof(IsLeftovers), nameof(IsLeftoverRemoval), nameof(IsLeftoverResults), nameof(Title), nameof(LeftoversIntro), nameof(CanCancel),
            nameof(EasyRunSummary), nameof(HasEasyRunSummary),
            nameof(CanClose), nameof(CanFindLeftovers), nameof(ShowsStatusRows), nameof(ShowsProgress), nameof(CancelText),
            nameof(CanSelectLeftovers), nameof(ShowsLeftoverSelection), nameof(ShowsRunNotes), nameof(CanOfferStop),
            nameof(ShowsStopOffer), nameof(ShowsRunningProcessWarning), nameof(RunningProcessHint), nameof(RunningProcessListName), nameof(CanRestartElevated),
            nameof(ShowsRestartOffer)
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

        /// <summary>The text above the list of leftovers: what the items are and which are selected.</summary>
        public string LeftoversIntro => _isManual ? Strings.Manual_Intro : _isEasy ? Strings.Easy_LeftoversIntro : Strings.Leftovers_Intro;

        /// <summary>
        ///     The flow is for Easy mode: plain words, the safe defaults of the engine, and one choice for the leftover files.
        ///     The main window sets it before it opens the flow. It does not change the engine call of a step.
        /// </summary>
        public bool IsEasy
        {
            get => _isEasy;
            set
            {
                if (!SetProperty(ref _isEasy, value)) return;
                OnPropertyChanged(nameof(IsAdvanced));
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(LeftoversIntro));
                OnPropertyChanged(nameof(ConfirmSummary));
            }
        }

        /// <summary>The opposite of <see cref="IsEasy" />.</summary>
        public bool IsAdvanced => !_isEasy;

        /// <summary>
        ///     One line about the uninstall that the leftover step of Easy mode follows: how many programs the run removed and how many
        ///     it did not. Without it the user would not see the failure of a program, because the search for files starts by itself.
        ///     The line shows on the leftover step of Easy mode only.
        /// </summary>
        public string EasyRunSummary
        {
            get
            {
                if (!_isEasy || _isManual || _runResult == null || _step != FlowStep.Leftovers) return string.Empty;
                var removed = _runResult.Items.Count(x => x.Outcome == UninstallOutcome.Completed);
                return string.Format(CultureInfo.CurrentCulture, Strings.Easy_RunSummary, removed, _runResult.Items.Count - removed);
            }
        }

        /// <summary>True while <see cref="EasyRunSummary" /> has a line to show.</summary>
        public bool HasEasyRunSummary => EasyRunSummary.Length > 0;

        /// <summary>
        ///     Easy mode: look for the leftover files of an uninstall that completed, and offer the files that are verified
        ///     for removal. Nothing is removed before the user confirms the list. It is on at the start of each flow.
        /// </summary>
        public bool CleanUpLeftovers
        {
            get => _cleanUpLeftovers;
            set => SetProperty(ref _cleanUpLeftovers, value);
        }

        public string Title
        {
            get
            {
                switch (_step)
                {
                    case FlowStep.Running: return _isSimulatedRun ? Strings.Flow_SimulationRunningTitle : Strings.Flow_RunningTitle;
                    case FlowStep.Results: return _isSimulatedRun ? Strings.Flow_SimulationResultsTitle : Strings.Flow_ResultsTitle;
                    case FlowStep.LeftoverScan: return _isManual ? Strings.Manual_ScanTitle : Strings.Flow_LeftoverScanTitle;
                    case FlowStep.Leftovers:
                        if (_isManual) return _isLeftoverPreview ? Strings.Manual_PreviewTitle : Strings.Manual_Title;
                        if (_isLeftoverPreview) return Strings.Flow_LeftoverPreviewTitle;
                        return _isEasy ? Strings.Easy_LeftoversTitle : Strings.Flow_LeftoversTitle;
                    case FlowStep.LeftoverRemoval: return Strings.Flow_LeftoverRemovalTitle;
                    case FlowStep.LeftoverResults: return Strings.Flow_LeftoverResultsTitle;
                    default: return _isEasy ? Strings.Easy_ConfirmTitle : Strings.Flow_ConfirmTitle;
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
                    case FlowStep.Leftovers: return _isLeftoverPreview ? Strings.Flow_Close : Strings.Leftovers_KeepAll;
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
                OnPropertyChanged(nameof(HasStoreApps));
                _startCommand.RaiseCanExecuteChanged();
            }
        }

        public int RunnableCount => _planRows.Count(x => x.WillRun);
        public int SkippedCount => _planRows.Count - RunnableCount;

        public string ConfirmSummary => string.Format(CultureInfo.CurrentCulture,
            _isEasy ? Strings.Easy_Summary : Strings.Confirm_Summary, RunnableCount, SkippedCount);
        public string StartText => string.Format(CultureInfo.CurrentCulture,
            _simulate ? Strings.Confirm_StartSimulation : Strings.Confirm_Start, RunnableCount);

        public bool HasNothingToRun => RunnableCount == 0;

        // Advanced preferences are saved separately from commands, scope and simulation.
        internal UninstallPreferences Preferences { get; set; } = new();
        internal event Action? PreferencesChanged;

        private void ChangePreferences(UninstallPreferences value, string property)
        {
            if (Preferences == value) return;
            Preferences = value;
            OnPropertyChanged(property);
            if (property == nameof(IntelligentSort) && _step == FlowStep.Confirm) BuildPlan();
            PreferencesChanged?.Invoke();
        }

        public bool Concurrent
        {
            get => Preferences.Concurrent;
            set => ChangePreferences(Preferences with { Concurrent = value }, nameof(Concurrent));
        }

        public bool OneLoud
        {
            get => Preferences.OneLoud;
            set => ChangePreferences(Preferences with { OneLoud = value }, nameof(OneLoud));
        }

        public bool IntelligentSort
        {
            get => Preferences.IntelligentSort;
            set => ChangePreferences(Preferences with { IntelligentSort = value }, nameof(IntelligentSort));
        }

        public bool RetryQuiet
        {
            get => Preferences.RetryQuiet;
            set => ChangePreferences(Preferences with { RetryQuiet = value }, nameof(RetryQuiet));
        }

        public bool StopStuck
        {
            get => Preferences.StopStuck;
            set => ChangePreferences(Preferences with { StopStuck = value }, nameof(StopStuck));
        }

        public bool ReviewLeftovers
        {
            get => Preferences.ReviewLeftovers;
            set => ChangePreferences(Preferences with { ReviewLeftovers = value }, nameof(ReviewLeftovers));
        }

        public bool AutoClose
        {
            get => Preferences.AutoClose;
            set => ChangePreferences(Preferences with { AutoClose = value }, nameof(AutoClose));
        }

        public IReadOnlyList<int> Limits { get; } = Enumerable.Range(2, 7).ToArray();

        public int LimitIndex
        {
            get => Preferences.Maximum - 2;
            set
            {
                if (value >= 0 && value < Limits.Count)
                    ChangePreferences(Preferences with { Maximum = Limits[value] }, nameof(LimitIndex));
            }
        }

        public int SelectionIndex
        {
            get => (int)Preferences.Selection;
            set
            {
                if (Enum.IsDefined((LeftoverSelection)value))
                    ChangePreferences(Preferences with { Selection = (LeftoverSelection)value }, nameof(SelectionIndex));
            }
        }

        private LeftoverConfidence? InitialSelection => Preferences.Selection switch
        {
            LeftoverSelection.Good => DefaultSelectionLevel,
            LeftoverSelection.VeryGood => LeftoverConfidence.VeryGood,
            _ => null
        };

        /// <summary>
        ///     Act the uninstall out. Nothing is started and nothing changes. It is on and can not be turned off
        ///     when the service can not run a real uninstall.
        /// </summary>
        public bool Simulate
        {
            get => _simulate;
            set
            {
                if (_realRunBlockedReason != null) value = true;
                if (!SetProperty(ref _simulate, value)) return;
                OnPropertyChanged(nameof(StartText));
                // A simulation changes nothing, so it stops no program
                IsStopConfirmVisible = false;
                RaiseStopState();
            }
        }

        /// <summary>False when only a simulation can run. <see cref="SimulationOnlyText" /> gives the reason.</summary>
        public bool CanChangeSimulate => _realRunBlockedReason == null;

        public bool IsSimulationOnly => _realRunBlockedReason != null;

        public string SimulationOnlyText => _realRunBlockedReason == null
            ? string.Empty
            : string.Format(CultureInfo.CurrentCulture, Strings.Confirm_SimulationOnly, _realRunBlockedReason);

        public bool CreateRestorePoint
        {
            get => _createRestorePoint;
            set
            {
                if (SetProperty(ref _createRestorePoint, value) && !_isEasy)
                    ChangePreferences(Preferences with { CreateRestorePoint = value }, nameof(CreateRestorePoint));
            }
        }

        /// <summary>Look for programs that run from the folders of the applications before the run starts.</summary>
        public bool CheckRunningProcesses
        {
            get => _checkRunningProcesses;
            set
            {
                if (SetProperty(ref _checkRunningProcesses, value)) ClearRunningProcessWarning();
            }
        }

        /// <summary>The selection holds a Store app, so the removal scope is a choice.</summary>
        public bool HasStoreApps => _planRows.Any(x => x.Item.Method == UninstallMethod.Store);

        /// <summary>Remove a Store app for all users. False removes it for the user that runs the program. A change builds the list again.</summary>
        public bool StoreAllUsers
        {
            get => _storeAllUsers;
            set
            {
                if (!SetProperty(ref _storeAllUsers, value)) return;
                OnPropertyChanged(nameof(StoreCurrentUser));
                if (!value) StoreDeprovision = false;
                if (_step == FlowStep.Confirm) BuildPlan();
            }
        }

        /// <summary>The opposite of <see cref="StoreAllUsers" />, for the second radio button.</summary>
        public bool StoreCurrentUser
        {
            get => !_storeAllUsers;
            set
            {
                if (value) StoreAllUsers = false;
            }
        }

        /// <summary>Also stop Windows from installing the app for new users. Only with <see cref="StoreAllUsers" />.</summary>
        public bool StoreDeprovision
        {
            get => _storeDeprovision;
            set => SetProperty(ref _storeDeprovision, value && _storeAllUsers);
        }

        /// <summary>Run the commands of <see cref="PreCommandsText" /> and <see cref="PostCommandsText" />.</summary>
        public bool RunCommands
        {
            get => _runCommands;
            set => SetProperty(ref _runCommands, value);
        }

        /// <summary>One command for each line. They run before the first uninstaller starts.</summary>
        public string PreCommandsText
        {
            get => _preCommandsText;
            set => SetProperty(ref _preCommandsText, value ?? string.Empty);
        }

        /// <summary>One command for each line. They run after the last uninstaller ended.</summary>
        public string PostCommandsText
        {
            get => _postCommandsText;
            set => SetProperty(ref _postCommandsText, value ?? string.Empty);
        }

        /// <summary>The choices of the confirmation as the service takes them.</summary>
        public UninstallOptions CurrentOptions()
        {
            return new UninstallOptions
            {
                Preferences = _isEasy ? new UninstallPreferences() : Preferences,
                PreferQuiet = _preferQuiet,
                Simulate = _simulate,
                CreateRestorePoint = _createRestorePoint,
                StoreScope = _storeAllUsers ? StoreRemovalScope.AllUsers : StoreRemovalScope.CurrentUser,
                StoreDeprovision = _storeAllUsers && _storeDeprovision,
                PreCommands = _runCommands ? CommandLines(_preCommandsText) : Array.Empty<string>(),
                PostCommands = _runCommands ? CommandLines(_postCommandsText) : Array.Empty<string>()
            };
        }

        /// <summary>True while the options can be changed. The check for running programs and the stop of programs fix them.</summary>
        public bool CanEditOptions => !IsProcessWorkRunning;

        internal static bool SameOptions(UninstallOptions a, UninstallOptions b)
        {
            return a.Preferences == b.Preferences && a.PreferQuiet == b.PreferQuiet
                   && a.Simulate == b.Simulate
                   && a.CreateRestorePoint == b.CreateRestorePoint
                   && a.StoreScope == b.StoreScope
                   && a.StoreDeprovision == b.StoreDeprovision
                   && a.PreCommands.SequenceEqual(b.PreCommands, StringComparer.Ordinal)
                   && a.PostCommands.SequenceEqual(b.PostCommands, StringComparer.Ordinal);
        }

        internal static IReadOnlyList<string> CommandLines(string text)
        {
            return (text ?? string.Empty).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => x.Length > 0)
                .ToList();
        }

        // ---- Programs that run from the folders of the applications ----

        public bool IsCheckingProcesses
        {
            get => _isCheckingProcesses;
            private set
            {
                if (!SetProperty(ref _isCheckingProcesses, value)) return;
                _startCommand.RaiseCanExecuteChanged();
                _removeLeftoversCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(CanEditOptions));
                OnPropertyChanged(nameof(IsProcessWorkInProgress));
            }
        }

        /// <summary>True while the listed programs are stopped. No run and no removal starts then.</summary>
        public bool IsStoppingProcesses
        {
            get => _isStoppingProcesses;
            private set
            {
                if (!SetProperty(ref _isStoppingProcesses, value)) return;
                _startCommand.RaiseCanExecuteChanged();
                _removeLeftoversCommand.RaiseCanExecuteChanged();
                RaiseStopState();
            }
        }

        private bool IsProcessWorkRunning => _isCheckingProcesses || _isStoppingProcesses;

        /// <summary>The check for running programs, or the stop of programs, is in progress.</summary>
        public bool IsProcessWorkInProgress => IsProcessWorkRunning;

        private bool _isShuttingDown;

        /// <summary>
        ///     The window accepted a request to close. From now on no run and no removal starts, also when a check for
        ///     running programs that began before the request returns with no program found.
        /// </summary>
        public void BeginShutdown() => _isShuttingDown = true;

        /// <summary>The request to close was cancelled, for example at a confirmation: the flow may start a run again.</summary>
        public void EndShutdown() => _isShuttingDown = false;

        /// <summary>True between <see cref="BeginShutdown" /> and <see cref="EndShutdown" />.</summary>
        public bool IsShuttingDown => _isShuttingDown;

        private int _serviceTasksRunning;

        /// <summary>
        ///     True while a run of the uninstall service or a removal of leftovers has not returned. This is the real
        ///     state of the worker. <see cref="IsBusy" /> is the step of the window and can stay set with no task.
        /// </summary>
        public bool IsServiceWorkRunning => System.Threading.Volatile.Read(ref _serviceTasksRunning) > 0;

        private async Task<T> TrackServiceTask<T>(Func<Task<T>> start)
        {
            System.Threading.Interlocked.Increment(ref _serviceTasksRunning);
            try
            {
                return await start();
            }
            finally
            {
                System.Threading.Interlocked.Decrement(ref _serviceTasksRunning);
            }
        }

        /// <summary>A real run or a real removal is prepared. A simulation and a preview stop no program.</summary>
        private bool StopAllowedInStep => (_step == FlowStep.Confirm && !_simulate) ||
                                          (_step == FlowStep.Leftovers && !_isLeftoverPreview);

        /// <summary>The warning lists programs and the user can ask to stop them.</summary>
        public bool CanOfferStop => _hasRunningProcessWarning && StoppableCount > 0 && !_isStoppingProcesses &&
                                    StopAllowedInStep;

        /// <summary>The listed programs that can be stopped. A program that only loaded a file from a folder is not one.</summary>
        private int StoppableCount => _runningProcesses.Count(x => x.CanStop);

        /// <summary>The button that asks to stop the programs is shown. It is hidden while its question is shown.</summary>
        public bool ShowsStopOffer => CanOfferStop && !_isStopConfirmVisible;

        /// <summary>The question whether the listed programs are stopped is shown. Nothing is stopped before the answer.</summary>
        public bool IsStopConfirmVisible
        {
            get => _isStopConfirmVisible;
            private set
            {
                if (SetProperty(ref _isStopConfirmVisible, value && CanOfferStop)) RaiseStopState();
            }
        }

        public string StopConfirmText => string.Format(CultureInfo.CurrentCulture, Strings.Stop_Confirm, StoppableCount);

        /// <summary>What the last stop did, when no listed program runs any more. Empty when there is nothing to say.</summary>
        public string ProcessStopText
        {
            get => _processStopText;
            private set
            {
                if (SetProperty(ref _processStopText, value)) OnPropertyChanged(nameof(HasProcessStopText));
            }
        }

        public bool HasProcessStopText => !string.IsNullOrEmpty(_processStopText);

        /// <summary>One line for each program that the last stop did not stop, with the reason.</summary>
        public IReadOnlyList<string> ProcessStopNotes
        {
            get => _processStopNotes;
            private set
            {
                if (SetProperty(ref _processStopNotes, value)) OnPropertyChanged(nameof(HasProcessStopNotes));
            }
        }

        public bool HasProcessStopNotes => _processStopNotes.Count > 0;

        public string RunningProcessHint => StopAllowedInStep && StoppableCount > 0
            ? Strings.Confirm_ProcessHintStop
            : Strings.Confirm_ProcessHint;

        public string RunningProcessListName => _step == FlowStep.Leftovers ? Strings.Leftovers_ProcessList : Strings.Confirm_ProcessList;

        private void RaiseStopState()
        {
            OnPropertyChanged(nameof(CanEditOptions));
            OnPropertyChanged(nameof(CanOfferStop));
            OnPropertyChanged(nameof(ShowsStopOffer));
            OnPropertyChanged(nameof(StopConfirmText));
            OnPropertyChanged(nameof(RunningProcessHint));
            _requestStopCommand.RaiseCanExecuteChanged();
            _confirmStopCommand.RaiseCanExecuteChanged();
            _cancelStopCommand.RaiseCanExecuteChanged();
        }

        // ---- A start of the program with administrator rights ----

        /// <summary>
        ///     Only a simulation can run, and the service can start the program again with administrator rights.
        /// </summary>
        public bool CanRestartElevated => _step == FlowStep.Confirm && _canRestartElevated;

        public bool ShowsRestartOffer => CanRestartElevated && !_isRestartConfirmVisible;

        /// <summary>The question whether the program starts again is shown. Nothing starts before the answer.</summary>
        public bool IsRestartConfirmVisible
        {
            get => _isRestartConfirmVisible;
            private set
            {
                if (!SetProperty(ref _isRestartConfirmVisible, value && CanRestartElevated)) return;
                RaiseRestartState();
            }
        }

        /// <summary>Why the program did not start again. Empty when there is nothing to say.</summary>
        public string RestartMessage
        {
            get => _restartMessage;
            private set
            {
                if (SetProperty(ref _restartMessage, value)) OnPropertyChanged(nameof(HasRestartMessage));
            }
        }

        public bool HasRestartMessage => !string.IsNullOrEmpty(_restartMessage);

        private void RaiseRestartState()
        {
            OnPropertyChanged(nameof(CanRestartElevated));
            OnPropertyChanged(nameof(ShowsRestartOffer));
            _requestRestartCommand.RaiseCanExecuteChanged();
            _confirmRestartCommand.RaiseCanExecuteChanged();
            _cancelRestartCommand.RaiseCanExecuteChanged();
        }

        /// <summary>
        ///     Starts the program again with administrator rights after the user answered "yes". The applications
        ///     that are checked now are not checked in the new program.
        /// </summary>
        private void ConfirmRestart()
        {
            if (!_isRestartConfirmVisible || !CanRestartElevated) return;

            RestartStarting?.Invoke();
            ElevationRestartResult result;
            try
            {
                result = _service!.RestartElevated();
            }
            catch (Exception ex)
            {
                result = new ElevationRestartResult(false, ex.Message);
            }

            IsRestartConfirmVisible = false;
            if (!result.Started)
            {
                RestartMessage = string.Format(CultureInfo.CurrentCulture, Strings.Restart_Failed, result.Message);
                return;
            }

            // One new program is enough
            _canRestartElevated = false;
            RestartMessage = Strings.Restart_Started;
            RaiseRestartState();
            RestartStarted?.Invoke();
        }

        /// <summary>
        ///     The check found running programs, or it failed. The run starts only after the user confirms with
        ///     <see cref="RunningProcessesAcknowledged" />, or after a new check that finds none.
        /// </summary>
        public bool HasRunningProcessWarning
        {
            get => _hasRunningProcessWarning;
            private set
            {
                if (!SetProperty(ref _hasRunningProcessWarning, value)) return;
                OnPropertyChanged(nameof(ShowsRunningProcessWarning));
                RaiseStopState();
            }
        }

        /// <summary>The warning is shown in the step that it belongs to: the confirmation or the leftovers.</summary>
        public bool ShowsRunningProcessWarning => _hasRunningProcessWarning && (IsConfirm || IsLeftovers);

        public string RunningProcessText
        {
            get => _runningProcessText;
            private set => SetProperty(ref _runningProcessText, value);
        }

        public IReadOnlyList<RunningProcessRowViewModel> RunningProcesses
        {
            get => _runningProcesses;
            private set
            {
                if (SetProperty(ref _runningProcesses, value)) RaiseStopState();
            }
        }

        /// <summary>The user starts the run although the programs run. It is only kept while the warning is shown.</summary>
        public bool RunningProcessesAcknowledged
        {
            get => _runningProcessesAcknowledged;
            set => SetProperty(ref _runningProcessesAcknowledged, value && _hasRunningProcessWarning);
        }

        /// <param name="keepStopText">The text about the last stop stays. It describes why there is no warning.</param>
        private void ClearRunningProcessWarning(bool keepStopText = false)
        {
            IsStopConfirmVisible = false;
            RunningProcesses = Array.Empty<RunningProcessRowViewModel>();
            RunningProcessText = string.Empty;
            HasRunningProcessWarning = false;
            RunningProcessesAcknowledged = false;
            ProcessStopNotes = Array.Empty<string>();
            if (!keepStopText) ProcessStopText = string.Empty;
        }

        // ---- Progress and results ----

        public IReadOnlyList<StatusRowViewModel> StatusRows
        {
            get => _statusRows;
            private set => SetProperty(ref _statusRows, value);
        }

        /// <summary>The run that is shown is a simulation.</summary>
        public bool IsSimulatedRun
        {
            get => _isSimulatedRun;
            private set
            {
                if (SetProperty(ref _isSimulatedRun, value)) OnPropertyChanged(nameof(Title));
            }
        }

        /// <summary>Lines about the run as a whole, for example the restore point and the commands.</summary>
        public IReadOnlyList<string> RunNotes
        {
            get => _runNotes;
            private set
            {
                if (SetProperty(ref _runNotes, value)) OnPropertyChanged(nameof(ShowsRunNotes));
            }
        }

        public bool ShowsRunNotes => IsResults && _runNotes.Count > 0;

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
                if (!SetProperty(ref _leftoverGroups, value)) return;
                OnPropertyChanged(nameof(HasNoLeftovers));
                OnPropertyChanged(nameof(ShowsLeftoverSelection));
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
            !_isLeftoverPreview && SelectedLeftoverCount > 0 && (!NeedsLowConfidenceConfirmation || _lowConfidenceConfirmed) &&
            (!NeedsInstalledConfirmation || _installedConfirmed);

        private bool _installedConfirmed;

        /// <summary>The shown names of the applications of the checked items. Empty when no item is checked.</summary>
        private string _installedNames = string.Empty;

        /// <summary>
        ///     The applications of the checked items of an uninstall by hand, in the order of their names. An
        ///     item with no application name counts as an application of its own and is shown with a fixed text,
        ///     so the result is empty only when no item is checked.
        /// </summary>
        private string CheckedInstalledNames()
        {
            if (!_isManual) return string.Empty;
            return string.Join(", ", _leftoverItems.Where(x => x.IsChecked && x.CanSelect)
                .Select(x => string.IsNullOrWhiteSpace(x.Item.Application) ? Strings.Manual_NoName : x.Item.Application)
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase));
        }

        /// <summary>
        ///     True in an uninstall by hand while an item is checked: the items belong to applications that are
        ///     still installed, so the removal needs one more confirmation that names them.
        /// </summary>
        public bool NeedsInstalledConfirmation => _isManual && !_isLeftoverPreview && SelectedLeftoverCount > 0;

        public string InstalledConfirmText => string.Format(CultureInfo.CurrentCulture, Strings.Manual_ConfirmInstalled, _installedNames);

        /// <summary>
        ///     The user confirmed the removal of items of the named applications, which are still installed. A
        ///     change of the applications of the checked items clears it.
        /// </summary>
        public bool InstalledConfirmed
        {
            get => _installedConfirmed;
            set
            {
                if (value && !NeedsInstalledConfirmation) value = false;
                if (SetProperty(ref _installedConfirmed, value)) _removeLeftoversCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>The items follow a simulation. They are shown and none can be selected or deleted.</summary>
        public bool IsLeftoverPreview
        {
            get => _isLeftoverPreview;
            private set
            {
                if (!SetProperty(ref _isLeftoverPreview, value)) return;
                OnPropertyChanged(nameof(CanSelectLeftovers));
                OnPropertyChanged(nameof(ShowsLeftoverSelection));
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(CancelText));
                RaiseCommands();
                RaiseStopState();
            }
        }

        public bool CanSelectLeftovers => _step == FlowStep.Leftovers && !_isLeftoverPreview;

        /// <summary>The commands that select items are shown: there are items and they can be selected.</summary>
        public bool ShowsLeftoverSelection => CanSelectLeftovers && !HasNoLeftovers;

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
        public void Open(IReadOnlyList<ApplicationInfo> applications, bool preferQuiet, bool easy = false)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            if (_service == null) throw new InvalidOperationException("No uninstall service.");
            if (IsOpen) throw new InvalidOperationException("The uninstall flow is already open.");
            if (applications.Count == 0) throw new ArgumentException("No application is selected.", nameof(applications));

            Reset();
            // The mode belongs to one flow: Reset clears it, and only this call sets it again
            IsEasy = easy;
            _createRestorePoint = !easy && Preferences.CreateRestorePoint;
            _applications = applications.ToList();
            _preferQuiet = preferQuiet;
            OnPropertyChanged(nameof(PreferQuiet));

            // Without the rights for a real uninstall the flow still opens: a simulation changes nothing.
            _realRunBlockedReason = _service.GetUnavailableReason();
            _simulate = _realRunBlockedReason != null;
            _canRestartElevated = _realRunBlockedReason != null && _service.CanRestartElevated();
            foreach (var name in OptionProperties) OnPropertyChanged(name);

            BuildPlan();
            Step = FlowStep.Confirm;
        }

        private static readonly string[] OptionProperties =
        {
            nameof(Simulate), nameof(CanChangeSimulate), nameof(IsSimulationOnly), nameof(SimulationOnlyText), nameof(StartText),
            nameof(CreateRestorePoint), nameof(CheckRunningProcesses), nameof(StoreAllUsers), nameof(StoreCurrentUser),
            nameof(StoreDeprovision), nameof(RunCommands), nameof(PreCommandsText), nameof(PostCommandsText)
        };

        private void BuildPlan()
        {
            // A check for running programs describes the plan that it was made for
            _planVersion++;
            ClearRunningProcessWarning();
            _plan = _service!.CreatePlan(_applications, CurrentOptions());
            PlanRows = _plan.Items.Select(x => new PlanRowViewModel(x, _isEasy)).ToList();
        }

        /// <summary>
        ///     Looks for running programs when the choice is on and the user did not confirm a warning.
        /// </summary>
        /// <returns>True when the run can start now.</returns>
        private Task<bool> CheckRunningProcessesAsync(UninstallPlan plan)
        {
            if (!_checkRunningProcesses) return Task.FromResult(true);
            return CheckProcessesAsync(FlowStep.Confirm, () => _service!.FindRunningProcessesAsync(plan, CancellationToken.None));
        }

        /// <summary>
        ///     Looks for the programs that run from the selected leftover files and folders, as the Windows
        ///     Forms window does before it deletes leftovers. The check has no switch.
        /// </summary>
        /// <returns>True when the removal can start now.</returns>
        private Task<bool> CheckLeftoverProcessesAsync(LeftoverScanResult scan, IReadOnlyList<LeftoverItem> selected)
        {
            return CheckProcessesAsync(FlowStep.Leftovers,
                () => _service!.FindLeftoverProcessesAsync(scan, selected, CancellationToken.None));
        }

        private string ProcessesFoundText(FlowStep step, int count)
        {
            return string.Format(CultureInfo.CurrentCulture,
                step == FlowStep.Leftovers ? Strings.Leftovers_ProcessesFound : Strings.Confirm_ProcessesFound, count);
        }

        /// <summary>Runs one check for running programs in a step and shows the warning when it finds programs or fails.</summary>
        /// <returns>True when the step can go on: no program was found, or the user confirmed the warning before.</returns>
        private async Task<bool> CheckProcessesAsync(FlowStep step, Func<Task<IReadOnlyList<RunningProcessInfo>>> find)
        {
            if (_runningProcessesAcknowledged) return true;

            var version = _planVersion;
            IReadOnlyList<RunningProcessInfo> found = Array.Empty<RunningProcessInfo>();
            string? failure = null;
            IsCheckingProcesses = true;
            try
            {
                found = await find();
            }
            catch (Exception ex)
            {
                failure = ex.Message;
            }
            finally
            {
                IsCheckingProcesses = false;
            }

            // The flow was closed, or the list or the selection changed while the check ran
            if (_step != step || version != _planVersion) return false;
            if (failure == null && found.Count == 0)
            {
                ClearRunningProcessWarning();
                return true;
            }

            ProcessStopText = string.Empty;
            ProcessStopNotes = Array.Empty<string>();
            RunningProcessesAcknowledged = false;
            RunningProcesses = found.Select(x => new RunningProcessRowViewModel(x)).ToList();
            RunningProcessText = failure != null
                ? string.Format(CultureInfo.CurrentCulture, Strings.Confirm_ProcessCheckFailed, failure)
                : ProcessesFoundText(step, found.Count);
            HasRunningProcessWarning = true;
            return false;
        }

        /// <summary>
        ///     Stops the programs of the warning after the user answered "yes" to the question, then looks
        ///     again. The run or the removal does not start by itself afterwards.
        /// </summary>
        public async Task StopProcessesAsync()
        {
            if (!_isStopConfirmVisible || !CanOfferStop) return;

            var step = _step;
            var version = _planVersion;
            var targets = _runningProcesses.Where(x => x.CanStop).Select(x => x.Process).ToList();
            IsStopConfirmVisible = false;

            IReadOnlyList<ProcessStopResult> results = Array.Empty<ProcessStopResult>();
            IReadOnlyList<RunningProcessInfo> remaining = Array.Empty<RunningProcessInfo>();
            string? failure = null;
            IsStoppingProcesses = true;
            try
            {
                results = await TrackServiceTask(() => _service!.StopProcessesAsync(targets, CancellationToken.None));
                remaining = await FindProcessesOfStepAsync(step);
            }
            catch (Exception ex)
            {
                failure = ex.Message;
            }
            finally
            {
                IsStoppingProcesses = false;
            }

            // The flow was closed, or the list or the selection changed while the programs were stopped
            if (_step != step || version != _planVersion) return;

            var culture = CultureInfo.CurrentCulture;
            var stopped = results.Count(x => x.Outcome is ProcessStopOutcome.Stopped or ProcessStopOutcome.AlreadyEnded);
            var notes = results
                .Where(x => x.Outcome is not (ProcessStopOutcome.Stopped or ProcessStopOutcome.AlreadyEnded))
                .Select(x => string.Format(culture, Strings.Stop_ResultLine, x.Process.Name, x.Process.Id,
                    UninstallText.StopOutcome(x.Outcome), x.Message).TrimEnd())
                .ToList();

            if (failure == null && remaining.Count == 0)
            {
                ClearRunningProcessWarning(true);
                ProcessStopText = string.Format(culture, Strings.Stop_AllStopped, stopped);
                return;
            }

            RunningProcessesAcknowledged = false;
            ProcessStopText = string.Empty;
            ProcessStopNotes = notes;
            if (failure != null)
            {
                // The programs that still run are not known, so the list stays as it was
                RunningProcessText = string.Format(culture, Strings.Confirm_ProcessCheckFailed, failure);
                return;
            }

            RunningProcesses = remaining.Select(x => new RunningProcessRowViewModel(x)).ToList();
            RunningProcessText = string.Format(culture, Strings.Stop_SomeRemain, stopped, remaining.Count);
        }

        private Task<IReadOnlyList<RunningProcessInfo>> FindProcessesOfStepAsync(FlowStep step)
        {
            return step == FlowStep.Leftovers
                ? _service!.FindLeftoverProcessesAsync(_scanResult!, CheckedLeftovers(), CancellationToken.None)
                : _service!.FindRunningProcessesAsync(new UninstallPlan(_plan!.Items, CurrentOptions()), CancellationToken.None);
        }

        private List<LeftoverItem> CheckedLeftovers()
        {
            return _leftoverItems.Where(x => x.IsChecked && x.CanSelect).Select(x => x.Item).ToList();
        }

        public async Task StartAsync()
        {
            if (_step != FlowStep.Confirm || _plan == null || RunnableCount == 0 || IsProcessWorkRunning) return;

            // A message of an earlier start (the options changed) is stale now
            Message = string.Empty;

            // The rows that the user confirmed, with the options as they are now
            var plan = new UninstallPlan(_plan.Items, CurrentOptions());
            var version = _planVersion;
            var applications = _applications;
            if (!await CheckRunningProcessesAsync(plan) || _isShuttingDown)
            {
                // A choice that builds the list again (the quiet uninstallers, the scope of Store apps) ended the check
                if (!_isShuttingDown && _step == FlowStep.Confirm && version != _planVersion && ReferenceEquals(applications, _applications))
                    Message = Strings.Confirm_OptionsChanged;
                return;
            }

            // The window shows the options as they are now. A run with other options than the window shows would
            // be a surprise, so a change during the check ends the start and the user starts again.
            if (_step != FlowStep.Confirm || !SameOptions(plan.Options, CurrentOptions()))
            {
                if (_step == FlowStep.Confirm) Message = Strings.Confirm_OptionsChanged;
                return;
            }

            Message = string.Empty;
            ProcessStopText = string.Empty;
            var cancellation = BeginStep();
            IsSimulatedRun = plan.Options.Simulate;
            RunNotes = Array.Empty<string>();
            StatusRows = plan.Items.Select(x => new StatusRowViewModel(InitialStatus(x))).ToList();
            ProgressText = RunProgress();
            Message = string.Empty;
            // The list of applications is read again after the flow, also when the run fails half way.
            // A simulation changes nothing.
            if (!plan.Options.Simulate) _machineChanged = true;
            Step = FlowStep.Running;

            try
            {
                var progress = new UiProgress<IReadOnlyList<UninstallItemStatus>>(statuses =>
                {
                    if (_step != FlowStep.Running || !ReferenceEquals(_cancellation, cancellation)) return;
                    ApplyStatuses(statuses);
                    ProgressText = RunProgress();
                });
                var result = await TrackServiceTask(() => _service!.RunAsync(plan, progress, cancellation.Token));

                _runResult = result;
                RunNotes = result.Notes;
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

            // The user chose to clean up, so the files of the programs that were removed are looked for now. The list
            // of the verified files is the confirmation: nothing is deleted before the user confirms it.
            // A run with a program that failed (or that still ran after a cancel) stays on the results, so the user reads the failure first.
            // The list of the files of that run is then one button away, as in the other mode.
            if ((_isEasy ? _cleanUpLeftovers : ReviewLeftovers) && !_isShuttingDown && !_isSimulatedRun && _runResult is { Cancelled: false } run
                && !run.Items.Any(x => x.Outcome is UninstallOutcome.Failed or UninstallOutcome.StillRunning) && CanFindLeftovers)
                await FindLeftoversAsync();
            else if (!_isEasy && AutoClose && !ReviewLeftovers && !_isShuttingDown && !_isSimulatedRun
                     && _runResult is { Cancelled: false, Notes.Count: 0, Items.Count: > 0 } completed
                     && completed.Items.All(x => x.Outcome == UninstallOutcome.Completed))
                Close();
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

        /// <summary>True while the flow shows an uninstall by hand: see <see cref="OpenManualAsync" />.</summary>
        public bool IsManual => _isManual;

        private bool _isManual;

        /// <summary>
        ///     Opens the flow for an uninstall by hand: it looks for the files, folders and registry items of
        ///     the applications and lists them. No uninstaller runs. Nothing is deleted before the user selects
        ///     items and confirms. A scan that fails or is cancelled shows its reason in the list step.
        /// </summary>
        public async Task OpenManualAsync(IReadOnlyList<ApplicationInfo> applications)
        {
            if (applications == null) throw new ArgumentNullException(nameof(applications));
            if (_service == null) throw new InvalidOperationException("No uninstall service.");
            if (IsOpen) throw new InvalidOperationException("The uninstall flow is already open.");
            if (applications.Count == 0) throw new ArgumentException("No application is selected.", nameof(applications));

            Reset();
            _applications = applications.ToList();
            _isManual = true;
            OnPropertyChanged(nameof(IsManual));
            var cancellation = BeginStep();
            ProgressText = Strings.Manual_Scanning;
            Message = string.Empty;
            Step = FlowStep.LeftoverScan;

            LeftoverScanResult scan;
            try
            {
                var progress = new UiProgress<string>(text =>
                {
                    if (_step == FlowStep.LeftoverScan && ReferenceEquals(_cancellation, cancellation) && !string.IsNullOrEmpty(text))
                        ProgressText = text;
                });
                scan = await _service.FindItemsOfInstalledAsync(_applications, progress, cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                scan = new LeftoverScanResult(Array.Empty<LeftoverItem>(), null, Strings.Leftovers_ScanCancelled);
            }
            catch (Exception ex)
            {
                scan = new LeftoverScanResult(Array.Empty<LeftoverItem>(), null,
                    string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_ScanFailed, ex.Message));
            }
            finally
            {
                EndStep(cancellation);
            }

            ShowLeftovers(scan);
        }

        private void ShowLeftovers(LeftoverScanResult scan)
        {
            _scanResult = scan;
            IsLeftoverPreview = scan.IsPreview;

            // A scan with a problem offers nothing, whatever items it carries.
            var items = scan.Problem == null ? scan.Items : Array.Empty<LeftoverItem>();
            // Easy mode lists only the files that the engine is sure about. The note below says that other files exist.
            _easyHiddenLeftovers = 0;
            if (_isEasy && !_isManual && !scan.IsPreview)
            {
                _easyHiddenLeftovers = items.Count(x => x.Confidence < LeftoverConfidence.VeryGood);
                items = items.Where(x => x.Confidence >= LeftoverConfidence.VeryGood).ToList();
            }
            var rows = new List<LeftoverItemViewModel>(items.Count);
            var groups = new List<LeftoverGroupViewModel>();
            foreach (var confidence in GroupOrder)
            {
                var groupRows = items.Where(x => x.Confidence == confidence)
                    .OrderBy(x => x.Application, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(x => x.Path, StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => new LeftoverItemViewModel(x, OnLeftoverCheckedChanged, scan.IsPreview))
                    .ToList();
                if (groupRows.Count == 0) continue;
                groups.Add(new LeftoverGroupViewModel(confidence, groupRows));
                rows.AddRange(groupRows);
            }

            _leftoverItems = rows;
            OnPropertyChanged(nameof(LeftoverItems));
            LeftoverGroups = groups;
            LeftoverNotes = _easyHiddenLeftovers == 0
                ? scan.Notes
                : scan.Notes.Concat(new[] { string.Format(CultureInfo.CurrentCulture, Strings.Easy_LeftoversHidden, _easyHiddenLeftovers) }).ToList();
            Message = scan.Problem ?? (_isManual
                ? (scan.IsPreview ? Strings.Manual_PreviewNote : Strings.Manual_Warning)
                : (scan.IsPreview ? Strings.Leftovers_PreviewNote : string.Empty));
            ProgressText = string.Empty;
            // After an uninstall the likely leftovers are checked. In an uninstall by hand the application is still
            // installed, so nothing is checked and the user checks each item.
            SelectLeftovers(scan.IsPreview || _isManual ? null : _isEasy ? LeftoverConfidence.VeryGood : InitialSelection);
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
            // A check for running programs describes the selection that it was made for
            _planVersion++;
            ClearRunningProcessWarning();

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
            var installedNames = CheckedInstalledNames();
            // A confirmation is for the named applications. With no checked item there is nothing to confirm.
            if (installedNames.Length == 0 || !string.Equals(installedNames, _installedNames, StringComparison.Ordinal))
            {
                _installedNames = installedNames;
                _installedConfirmed = false;
            }
            OnPropertyChanged(nameof(InstalledConfirmed));
            OnPropertyChanged(nameof(NeedsInstalledConfirmation));
            OnPropertyChanged(nameof(InstalledConfirmText));
            OnPropertyChanged(nameof(SelectedLeftoverCount));
            OnPropertyChanged(nameof(LeftoverSelectionText));
            OnPropertyChanged(nameof(RemoveLeftoversText));
            _removeLeftoversCommand.RaiseCanExecuteChanged();
        }

        public async Task RemoveLeftoversAsync()
        {
            if (_step != FlowStep.Leftovers || _scanResult == null || _scanResult.IsPreview) return;

            var scan = _scanResult;
            var selected = CheckedLeftovers();
            if (selected.Count == 0 || !CanRemoveLeftovers || IsProcessWorkRunning) return;
            if (!await CheckLeftoverProcessesAsync(scan, selected) || _isShuttingDown) return;

            ProcessStopText = string.Empty;
            var cancellation = BeginStep();
            ProgressText = string.Format(CultureInfo.CurrentCulture, Strings.Leftovers_Removing, selected.Count);
            Message = string.Empty;
            _machineChanged = true;
            Step = FlowStep.LeftoverRemoval;

            try
            {
                var result = await TrackServiceTask(() => _service!.RemoveLeftoversAsync(scan, selected, cancellation.Token));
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
            // Easy mode belongs to the flow that the main window opened for it. A flow for a lookup or an uninstall by hand never has it.
            IsEasy = false;
            _applications = Array.Empty<ApplicationInfo>();
            _plan = null;
            _runResult = null;
            _scanResult = null;
            _machineChanged = false;
            _isManual = false;
            OnPropertyChanged(nameof(IsManual));
            // The confirmation of an uninstall by hand belongs to one flow
            _installedConfirmed = false;
            _installedNames = string.Empty;
            OnPropertyChanged(nameof(InstalledConfirmed));
            OnPropertyChanged(nameof(NeedsInstalledConfirmation));
            OnPropertyChanged(nameof(InstalledConfirmText));
            _planVersion++;
            _realRunBlockedReason = null;
            _canRestartElevated = false;
            _isRestartConfirmVisible = false;
            OnPropertyChanged(nameof(IsRestartConfirmVisible));
            RestartMessage = string.Empty;
            _simulate = false;
            _cleanUpLeftovers = true;
            OnPropertyChanged(nameof(CleanUpLeftovers));
            _easyHiddenLeftovers = 0;
            _createRestorePoint = false;
            _checkRunningProcesses = true;
            _storeAllUsers = false;
            _storeDeprovision = false;
            _runCommands = false;
            _preCommandsText = string.Empty;
            _postCommandsText = string.Empty;
            foreach (var name in OptionProperties) OnPropertyChanged(name);
            ClearRunningProcessWarning();
            RunNotes = Array.Empty<string>();
            IsSimulatedRun = false;
            IsLeftoverPreview = false;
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
            RaiseStopState();
            RaiseRestartState();
        }
    }
}
