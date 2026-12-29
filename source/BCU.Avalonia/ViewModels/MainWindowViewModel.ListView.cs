using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>A view of the list in the view box. The value is null for the entry that stands for the user's own switches.</summary>
    public sealed record QuickFilterOption(QuickFilter? Value, string Label)
    {
        /// <summary>False for the entry "Custom": the user gets it with the switches, not from the box.</summary>
        public bool IsSelectable => Value != null;

        public override string ToString() => Label;
    }

    public sealed record DoubleClickOption(ListDoubleClickAction Value, string Label)
    {
        public override string ToString() => Label;
    }

    /// <summary>
    ///     The part of the main window that sets up the list: the view (quick filters), the advanced filter, the
    ///     columns, the check boxes, the double click and the regions of the window that show.
    /// </summary>
    public sealed partial class MainWindowViewModel
    {
        private static readonly IReadOnlySet<string> NoMatches = new HashSet<string>();

        private IListFilterService? _listFilters;
        private IFilePicker? _filePicker;
        private IStartupSystem? _startupSystem;
        private RelayCommand _openStartupManagerCommand = null!;
        private RelayCommand _openColumnsCommand = null!;
        private RelayCommand _openAdvancedFilterCommand = null!;
        private RelayCommand _clearAdvancedFilterCommand = null!;
        private RelayCommand _openUninstallListCommand = null!;
        private RelayCommand _openWebsiteCommand = null!;

        private ListCondition _only;
        private IReadOnlyList<ColumnState> _columns = ListColumns.Defaults;
        private DoubleClickOption _selectedDoubleClick = null!;
        private bool _showCheckBoxes = true;
        private bool _showToolbar = true;
        private bool _easyMode;
        private bool _suggestEasyMode;
        private RelayCommand _acceptEasySuggestionCommand = null!;
        private RelayCommand _declineEasySuggestionCommand = null!;
        private bool _showSettingsPane = true;
        private bool _showStatusBar = true;
        private FilterListModel? _advancedFilter;
        private IReadOnlySet<string> _advancedMatches = NoMatches;
        private IReadOnlyList<string> _advancedTimedOut = Array.Empty<string>();
        private string? _advancedFailure;
        private FilterListModel? _pendingFilter;
        private string? _pendingStatus;
        private CancellationTokenSource? _filterCancellation;
        private Task _filterTask = Task.CompletedTask;
        private bool _isFilterRunning;
        private bool _statusIsProblem;
        private bool _noticeDismissed;
        private RelayCommand _dismissNoticeCommand = null!;
        private DialogViewModel? _activeDialog;
        private bool _isRebuilding;

        /// <summary>The switches of "Show in list" and the condition of one view.</summary>
        private sealed record ViewPreset(bool HideMicrosoft, bool ShowUnregistered, bool ShowSystemComponents, bool ShowProtected,
            bool ShowStoreApps, bool ShowTweaks, ListCondition Only);

        private static ViewPreset PresetOf(QuickFilter filter)
        {
            var everything = new ViewPreset(false, true, true, true, true, true, ListCondition.None);
            switch (filter)
            {
                case QuickFilter.BasicApplications:
                    return new ViewPreset(true, false, false, false, true, false, ListCondition.None);
                case QuickFilter.SystemComponents:
                    return new ViewPreset(false, false, true, false, true, true, ListCondition.SystemComponents);
                case QuickFilter.Everything:
                    return everything;
                case QuickFilter.StartedAutomatically:
                    return everything with { Only = ListCondition.StartedAutomatically };
                case QuickFilter.WebBrowsers:
                    return everything with { Only = ListCondition.WebBrowsers };
                case QuickFilter.Invalid:
                    return everything with { Only = ListCondition.Invalid };
                default:
                    var defaults = new AppSettings();
                    return new ViewPreset(defaults.HideMicrosoft, defaults.ShowUnregistered, defaults.ShowSystemComponents,
                        defaults.ShowProtected, defaults.ShowStoreApps, defaults.ShowTweaks, ListCondition.None);
            }
        }

        private void InitListView(AppSettings settings, IListFilterService? listFilters, IFilePicker? filePicker)
        {
            _listFilters = listFilters;
            _filePicker = filePicker;

            QuickFilterOptions = new[]
            {
                new QuickFilterOption(QuickFilter.Default, Strings.View_Default),
                new QuickFilterOption(QuickFilter.BasicApplications, Strings.View_BasicApplications),
                new QuickFilterOption(QuickFilter.SystemComponents, Strings.View_SystemComponents),
                new QuickFilterOption(QuickFilter.Everything, Strings.View_Everything),
                new QuickFilterOption(QuickFilter.StartedAutomatically, Strings.View_StartedAutomatically),
                new QuickFilterOption(QuickFilter.WebBrowsers, Strings.View_WebBrowsers),
                new QuickFilterOption(QuickFilter.Invalid, Strings.View_Invalid),
                new QuickFilterOption(null, Strings.View_Custom)
            };
            DoubleClickOptions = new[]
            {
                new DoubleClickOption(ListDoubleClickAction.ShowDetails, Strings.DoubleClick_ShowDetails),
                new DoubleClickOption(ListDoubleClickAction.Uninstall, Strings.DoubleClick_Uninstall),
                new DoubleClickOption(ListDoubleClickAction.DoNothing, Strings.DoubleClick_DoNothing)
            };

            _only = settings.Only;
            _columns = ListColumns.FromSettings(settings.Columns);
            _selectedDoubleClick = DoubleClickOptions.First(x => x.Value == settings.DoubleClick);
            _showCheckBoxes = settings.ShowCheckBoxes;
            _showToolbar = settings.ShowToolbar;
            _showSettingsPane = settings.ShowSettingsPane;
            _showStatusBar = settings.ShowStatusBar;
            InitEasyMode(settings);

            _openColumnsCommand = new RelayCommand(OpenColumns, () => CanOpenDialog);
            _openAdvancedFilterCommand = new RelayCommand(OpenAdvancedFilter, () => CanOpenDialog && _listFilters != null);
            _clearAdvancedFilterCommand = new RelayCommand(
                () => _ = ObserveFilterAsync(SetAdvancedFilterAsync(null, Strings.Filter_Cleared)), () => IsAdvancedFilterActive);
            _openUninstallListCommand = new RelayCommand(() => _ = ObserveFilterAsync(OpenUninstallListAsync()),
                () => CanOpenDialog && _listFilters != null && _filePicker != null);
            _openWebsiteCommand = new RelayCommand(OpenWebsite, () => CanOpenWebsite);
            _dismissNoticeCommand = new RelayCommand(DismissNotice, () => HasNotice);
        }

        /// <summary>Raised when the view model replaced the checks of the rows. Without check boxes the window then selects the checked rows.</summary>
        public event Action? ChecksReplaced;

        /// <summary>Raised when the user asks for the details of the current application. The window moves the focus to the details pane.</summary>
        public event Action? DetailsRequested;

        // ----- View (quick filters)

        public IReadOnlyList<QuickFilterOption> QuickFilterOptions { get; private set; } = Array.Empty<QuickFilterOption>();

        /// <summary>
        ///     The view of the list. A view sets the switches of "Show in list", and some views show only one
        ///     kind of application. The entry "Custom" stands for switches that are not those of a view.
        /// </summary>
        public QuickFilterOption SelectedQuickFilter
        {
            get => QuickFilterOptions.First(x => x.Value == CurrentQuickFilter());
            set
            {
                // A list control sets null while its items change. The entry "Custom" changes nothing.
                if (value?.Value == null || value.Value == CurrentQuickFilter()) return;
                ApplyQuickFilter(value.Value.Value);
            }
        }

        /// <summary>The condition that the view adds to the switches.</summary>
        public ListCondition Only => _only;

        private QuickFilter? CurrentQuickFilter()
        {
            var current = new ViewPreset(_hideMicrosoft, _showUnregistered, _showSystemComponents, _showProtected, _showStoreApps,
                _showTweaks, _only);
            // A view with a condition keeps its name while the user changes a switch: the condition still applies
            var candidates = _only == ListCondition.None
                ? new[] { QuickFilter.Default, QuickFilter.BasicApplications, QuickFilter.Everything }
                : new[] { QuickFilter.SystemComponents, QuickFilter.StartedAutomatically, QuickFilter.WebBrowsers, QuickFilter.Invalid };
            foreach (var candidate in candidates)
            {
                var preset = PresetOf(candidate);
                if (_only == ListCondition.None ? preset == current : preset.Only == _only) return candidate;
            }
            return null;
        }

        public void ApplyQuickFilter(QuickFilter filter)
        {
            var preset = PresetOf(filter);
            _hideMicrosoft = preset.HideMicrosoft;
            _showUnregistered = preset.ShowUnregistered;
            _showSystemComponents = preset.ShowSystemComponents;
            _showProtected = preset.ShowProtected;
            _showStoreApps = preset.ShowStoreApps;
            _showTweaks = preset.ShowTweaks;
            _only = preset.Only;
            OnPropertyChanged(nameof(HideMicrosoft));
            OnPropertyChanged(nameof(ShowUnregistered));
            OnPropertyChanged(nameof(ShowSystemComponents));
            OnPropertyChanged(nameof(ShowProtected));
            OnPropertyChanged(nameof(ShowStoreApps));
            OnPropertyChanged(nameof(ShowTweaks));
            OnPropertyChanged(nameof(Only));
            RebuildAndSave();
        }

        private bool PassesCondition(ApplicationInfo info)
        {
            return _only switch
            {
                ListCondition.SystemComponents => info.IsSystemComponent,
                ListCondition.StartedAutomatically => info.StartupEntryCount > 0,
                ListCondition.WebBrowsers => info.IsWebBrowser,
                ListCondition.Invalid => !info.HasValidUninstaller,
                _ => true
            };
        }

        // ----- Advanced filter

        public ICommand OpenAdvancedFilterCommand => _openAdvancedFilterCommand;
        public ICommand ClearAdvancedFilterCommand => _clearAdvancedFilterCommand;

        /// <summary>Asks for an uninstall list file (.bcul) and makes its filters the advanced filter of the list.</summary>
        public ICommand OpenUninstallListCommand => _openUninstallListCommand;

        /// <summary>The filters of the advanced filter. Null when the list has none.</summary>
        public FilterListModel? AdvancedFilter => _advancedFilter;

        public bool IsAdvancedFilterActive => _advancedFilter != null;

        /// <summary>False while an advanced filter is on: it takes the place of the view and of the switches of "Show in list".</summary>
        public bool CanUseSimpleFilters => _advancedFilter == null;

        /// <summary>
        ///     The text of the bar of the advanced filter. It also names the filters with a regular expression that
        ///     took too long, and the reason when the filters could not be tested.
        /// </summary>
        public string AdvancedFilterText
        {
            get
            {
                if (_advancedFilter == null) return string.Empty;

                var culture = CultureInfo.CurrentCulture;
                var text = string.Format(culture, Strings.Filter_ActiveText, _advancedFilter.Rules.Count);
                if (_advancedTimedOut.Count > 0)
                    text += " " + string.Format(culture, Strings.Filter_TimedOut, string.Join(", ", _advancedTimedOut));
                if (_advancedFailure != null)
                    text += " " + string.Format(culture, Strings.Filter_TestFailed, _advancedFailure);
                return text;
            }
        }

        /// <summary>The names of the filters of the last test with a regular expression that took too long.</summary>
        public IReadOnlyList<string> AdvancedFilterTimedOut => _advancedTimedOut;

        /// <summary>True when a filter took too long or the filters could not be tested. The bar then shows a caution.</summary>
        public bool HasAdvancedFilterProblem => _advancedFilter != null && (_advancedTimedOut.Count > 0 || _advancedFailure != null);

        /// <summary>True while a background thread tests the applications against the advanced filter.</summary>
        public bool IsFilterRunning
        {
            get => _isFilterRunning;
            private set => SetProperty(ref _isFilterRunning, value);
        }

        /// <summary>The last test of the advanced filter. It is complete when no test runs.</summary>
        public Task FilterTask => _filterTask;

        /// <summary>
        ///     Makes the filters the advanced filter of the list. It is not kept for the next start. Null or a
        ///     list with no filter takes the advanced filter off. The test of the applications runs on a background
        ///     thread, and the list changes when the result is there. A newer call stops the test of an older call.
        /// </summary>
        public Task SetAdvancedFilterAsync(FilterListModel? list, string? status = null)
        {
            var target = list != null && list.Rules.Count > 0 && _listFilters != null ? list : null;
            CancelFilterRun();
            _pendingFilter = target;
            _pendingStatus = status;
            if (target == null)
            {
                ApplyAdvancedFilter(null, FilterMatchResult.Empty, null);
                if (status != null) StatusText = status;
                return _filterTask = Task.CompletedTask;
            }

            return _filterTask = RunFilterAsync(target, status, true);
        }

        /// <summary>Tests the applications again after a scan. The old result stays in the list until the new one is there.</summary>
        private void RestartFilterRun()
        {
            CancelFilterRun();
            // A filter whose first test did not end is tested with the new applications, with its own status text
            var list = _pendingFilter ?? _advancedFilter;
            _filterTask = list == null || _listFilters == null
                ? Task.CompletedTask
                : RunFilterAsync(list, _pendingStatus, _pendingFilter != null);
        }

        private void CancelFilterRun()
        {
            var cancellation = _filterCancellation;
            if (cancellation == null) return;

            _filterCancellation = null;
            cancellation.Cancel();
            IsFilterRunning = false;
        }

        private async Task RunFilterAsync(FilterListModel list, string? status, bool report)
        {
            var cancellation = new CancellationTokenSource();
            _filterCancellation = cancellation;
            var token = cancellation.Token;
            var service = _listFilters!;
            var applications = _allRows.Select(x => x.Info).ToList();

            IsFilterRunning = true;
            if (report) StatusText = Strings.Filter_Testing;

            FilterMatchResult? result = null;
            string? failure = null;
            try
            {
                // The test can take long: each regular expression has a time limit for each value. The thread of
                // the user interface does not wait for it.
                result = await Task.Run(() => service.Match(list, applications, token), token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                // A filter that cannot be tested shows nothing, and the window says why
                failure = ex.Message;
            }

            var isCurrent = ReferenceEquals(_filterCancellation, cancellation);
            if (isCurrent) _filterCancellation = null;
            cancellation.Dispose();
            // A newer filter, or a stop, took the place of this test
            if (!isCurrent || (result == null && failure == null)) return;

            IsFilterRunning = false;
            _pendingFilter = null;
            _pendingStatus = null;
            ApplyAdvancedFilter(list, result ?? FilterMatchResult.Empty, failure);

            var culture = CultureInfo.CurrentCulture;
            if (failure != null)
                SetProblem(string.Format(culture, Strings.Filter_TestFailed, failure));
            else if (_advancedTimedOut.Count > 0)
                SetProblem(string.Format(culture, Strings.Filter_TimedOut, string.Join(", ", _advancedTimedOut)));
            else if (report && status != null)
                StatusText = status;
        }

        private void ApplyAdvancedFilter(FilterListModel? list, FilterMatchResult result, string? failure)
        {
            _advancedFilter = list;
            _advancedMatches = list == null ? NoMatches : result.Ids;
            _advancedTimedOut = list == null ? Array.Empty<string>() : result.TimedOutRules;
            _advancedFailure = list == null ? null : failure;
            OnPropertyChanged(nameof(AdvancedFilter));
            OnPropertyChanged(nameof(IsAdvancedFilterActive));
            OnPropertyChanged(nameof(CanUseSimpleFilters));
            OnPropertyChanged(nameof(ShowAdvancedFilterBar));
            OnPropertyChanged(nameof(AdvancedFilterText));
            OnPropertyChanged(nameof(AdvancedFilterTimedOut));
            OnPropertyChanged(nameof(HasAdvancedFilterProblem));
            _clearAdvancedFilterCommand.RaiseCanExecuteChanged();
            RebuildEntries();
        }

        private void OpenAdvancedFilter()
        {
            if (!_openAdvancedFilterCommand.CanExecute(null)) return;

            var culture = CultureInfo.CurrentCulture;
            var note = _advancedTimedOut.Count > 0
                ? string.Format(culture, Strings.Filter_TimedOut, string.Join(", ", _advancedTimedOut))
                : null;
            ActiveDialog = new AdvancedFilterViewModel(_advancedFilter, _listFilters!, _filePicker, (list, apply) =>
            {
                ActiveDialog = null;
                if (!apply) return;
                _ = ObserveFilterAsync(SetAdvancedFilterAsync(list, list == null
                    ? Strings.Filter_Cleared
                    : string.Format(culture, Strings.Filter_Applied, list.Rules.Count)));
            }, note);
        }

        public async Task OpenUninstallListAsync()
        {
            if (!_openUninstallListCommand.CanExecute(null)) return;

            string? path;
            try
            {
                path = await _filePicker!.PickOpenFileAsync(Strings.Filter_OpenTitle, AdvancedFilterViewModel.UninstallListKind);
            }
            catch (Exception ex)
            {
                SetProblem(string.Format(CultureInfo.CurrentCulture, Strings.Filter_OpenFailed, ex.Message));
                return;
            }
            if (string.IsNullOrWhiteSpace(path)) return;

            // The read of the file is not on the thread of the user interface
            var service = _listFilters!;
            var (list, problem) = await Task.Run(() =>
            {
                var loaded = service.Load(path, out var reason);
                return (loaded, reason);
            });
            var culture = CultureInfo.CurrentCulture;
            var name = Path.GetFileName(path);
            if (list == null)
                SetProblem(string.Format(culture, Strings.Filter_OpenFailed, problem));
            else if (list.Rules.Count == 0)
                StatusText = string.Format(culture, Strings.Filter_OpenedEmpty, name);
            else
                await SetAdvancedFilterAsync(list, string.Format(culture, Strings.Filter_Opened, name, list.Rules.Count));
        }

        /// <summary>
        ///     Waits for a step that a command started, so a failure of the step is not lost: the status text gives
        ///     the reason.
        /// </summary>
        private async Task ObserveFilterAsync(Task step)
        {
            try
            {
                await step;
            }
            catch (Exception ex)
            {
                SetProblem(string.Format(CultureInfo.CurrentCulture, Strings.Filter_TestFailed, ex.Message));
            }
        }

        // ----- Dialogs

        /// <summary>The dialog that shows over the window. Null when none is open.</summary>
        public DialogViewModel? ActiveDialog
        {
            get => _activeDialog;
            private set
            {
                if (SetProperty(ref _activeDialog, value)) RaiseDialogState();
            }
        }

        public bool IsDialogOpen => _activeDialog != null;

        /// <summary>False while the uninstall flow or a dialog is open: the content behind it takes no input.</summary>
        public bool IsMainEnabled => !IsOverlayOpen;

        /// <summary>No dialog of the list opens over another dialog, or while a search for an application runs.</summary>
        private bool CanOpenDialog => !IsOverlayOpen && !_isLookingUp;

        /// <summary>A dialog of the list opened or closed: each command that an open dialog stops gets its new state.</summary>
        private void RaiseDialogState()
        {
            OnPropertyChanged(nameof(IsDialogOpen));
            OnDialogStateChanged();
        }

        private void RaiseListDialogCommands()
        {
            // The commands of the dialog of a command are set up before the commands of the list
            _openColumnsCommand?.RaiseCanExecuteChanged();
            _openAdvancedFilterCommand?.RaiseCanExecuteChanged();
            _openUninstallListCommand?.RaiseCanExecuteChanged();
            RestorePointCommand?.RaiseCanExecuteChanged();
            _openStartupManagerCommand?.RaiseCanExecuteChanged();
        }

        // ----- Columns

        public ICommand OpenColumnsCommand => _openColumnsCommand;

        /// <summary>Every column of the list in the order of the user, with the choice and the width of each.</summary>
        public IReadOnlyList<ColumnState> ColumnStates => _columns;

        public void SetColumns(IReadOnlyList<ColumnState>? columns)
        {
            var normalized = ListColumns.Normalize(columns ?? ListColumns.Defaults);
            if (normalized.SequenceEqual(_columns)) return;

            _columns = normalized;
            OnPropertyChanged(nameof(ColumnStates));
            SaveSettings();
            EstimateLastUsedIfNeeded();
        }

        private void OpenColumns()
        {
            if (!CanOpenDialog) return;

            ActiveDialog = new ColumnChooserViewModel(_columns, result =>
            {
                ActiveDialog = null;
                if (result != null) SetColumns(result);
            });
        }

        // ----- Startup manager

        /// <summary>Opens the startup manager over the window. The command is off when the window has no startup system.</summary>
        public ICommand OpenStartupManagerCommand => _openStartupManagerCommand;

        private void OpenStartupManager()
        {
            if (!_openStartupManagerCommand.CanExecute(null)) return;

            var manager = new StartupManagerViewModel(_startupSystem!, () => ActiveDialog = null);
            ActiveDialog = manager;
            // The task of the read never faults: a failure shows in the status line of the dialog
            var load = manager.LoadAsync();
            load.ContinueWith(task => manager.ReportFault(task.Exception), System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
        }

        // ----- Check boxes and double click

        public IReadOnlyList<DoubleClickOption> DoubleClickOptions { get; private set; } = Array.Empty<DoubleClickOption>();

        /// <summary>What a double click on a row does. Enter on a row does the same.</summary>
        public DoubleClickOption SelectedDoubleClick
        {
            get => _selectedDoubleClick;
            set
            {
                if (value != null && SetProperty(ref _selectedDoubleClick, value)) SaveSettings();
            }
        }

        /// <summary>
        ///     Each row has a check box. Without the check boxes the selected rows of the list are the marked
        ///     applications, and the list lets the user select more than one row.
        /// </summary>
        public bool ShowCheckBoxes
        {
            get => _showCheckBoxes;
            set
            {
                if (!SetProperty(ref _showCheckBoxes, value)) return;
                if (!value) DropHiddenChecks();
                SaveSettings();
                ChecksReplaced?.Invoke();
            }
        }

        /// <summary>True while the lines of the list are replaced. The list control then reports a selection that the user did not make.</summary>
        public bool IsRebuilding => _isRebuilding;

        /// <summary>
        ///     Without check boxes: the rows that the user selected in the list become the marked applications.
        ///     With check boxes the call does nothing.
        /// </summary>
        public void SetSelectedRows(IReadOnlyCollection<ApplicationRowViewModel> rows)
        {
            if (_showCheckBoxes || _isRebuilding || rows == null) return;

            var selected = new HashSet<ApplicationRowViewModel>(rows);
            _updatingChecks = true;
            try
            {
                foreach (var row in _allRows)
                    row.IsChecked = selected.Contains(row);
            }
            finally
            {
                _updatingChecks = false;
            }
            UpdateTexts();
            // The caller can be the size map and not the list, so the list selects the marked rows
            ChecksReplaced?.Invoke();
        }

        /// <summary>A selection holds only rows that the list shows, so a row that a filter hides loses its mark.</summary>
        private void DropHiddenChecks()
        {
            var visible = new HashSet<ApplicationRowViewModel>(_visibleRows);
            _updatingChecks = true;
            try
            {
                foreach (var row in _allRows)
                {
                    if (row.IsChecked && !visible.Contains(row)) row.IsChecked = false;
                }
            }
            finally
            {
                _updatingChecks = false;
            }
            UpdateTexts();
        }

        /// <summary>
        ///     The action of a double click or of Enter on a row. The row becomes the current row. Then the chosen
        ///     action runs: nothing, the details of the application, or the confirmation of an uninstall. Only the
        ///     uninstall changes the marks: a row that is not marked becomes the only marked row, so the
        ///     confirmation is for that application. The other two actions keep the marks of the user.
        /// </summary>
        public void ActivateRow(ApplicationRowViewModel? row)
        {
            if (row == null || !IsMainEnabled || !_allRows.Contains(row)) return;

            Current = row;
            switch (_selectedDoubleClick.Value)
            {
                case ListDoubleClickAction.ShowDetails:
                    // Easy mode has no details pane to take the focus
                    if (!_easyMode) DetailsRequested?.Invoke();
                    break;
                case ListDoubleClickAction.Uninstall:
                    if (!row.IsChecked) CheckOnly(row);
                    BeginUninstall(false);
                    break;
            }
        }

        private void CheckOnly(ApplicationRowViewModel row)
        {
            _updatingChecks = true;
            try
            {
                foreach (var other in _allRows)
                    other.IsChecked = ReferenceEquals(other, row);
            }
            finally
            {
                _updatingChecks = false;
            }
            UpdateTexts();
            ChecksReplaced?.Invoke();
        }

        // ----- Regions of the window

        /// <summary>Show the command bar.</summary>
        public bool ShowToolbar
        {
            get => _showToolbar;
            set
            {
                if (!SetProperty(ref _showToolbar, value)) return;
                OnPropertyChanged(nameof(ShowCommandBar));
                SaveSettings();
            }
        }

        /// <summary>Show the pane with the settings of the list at the left side.</summary>
        public bool ShowSettingsPane
        {
            get => _showSettingsPane;
            set
            {
                if (!SetProperty(ref _showSettingsPane, value)) return;
                OnPropertyChanged(nameof(ShowFilterPane));
                SaveSettings();
            }
        }

        public bool ShowStatusBar
        {
            get => _showStatusBar;
            set
            {
                if (!SetProperty(ref _showStatusBar, value)) return;
                SaveSettings();
                RaiseNotice();
            }
        }

        // ----- Message while the status bar does not show

        /// <summary>
        ///     True while the last status text reports a failure and the status bar does not show. The window then
        ///     shows the text in a message bar, so a failure is never silent. The message goes away with the next
        ///     status text, when the user closes it, or when the status bar shows again.
        /// </summary>
        public bool HasNotice => _statusIsProblem && !_showStatusBar && !_noticeDismissed;

        /// <summary>The text of the message bar. Empty when <see cref="HasNotice" /> is false.</summary>
        public string NoticeText => HasNotice ? _statusText : string.Empty;

        /// <summary>
        ///     The status text for the live region that takes the place of the status bar. It is empty while the
        ///     message bar shows the status text, because the message bar announces it.
        /// </summary>
        public string AnnouncedStatus => HasNotice ? string.Empty : _statusText;

        public ICommand DismissNoticeCommand => _dismissNoticeCommand;

        private void DismissNotice()
        {
            if (!HasNotice) return;
            _noticeDismissed = true;
            RaiseNotice();
        }

        /// <summary>Sets a status text that reports a failure.</summary>
        private void SetProblem(string text) => SetStatus(text, true);

        private void SetStatus(string text, bool isProblem)
        {
            SetProperty(ref _statusText, text, nameof(StatusText));
            _statusIsProblem = isProblem;
            _noticeDismissed = false;
            RaiseNotice();
        }

        private void RaiseNotice()
        {
            OnPropertyChanged(nameof(HasNotice));
            OnPropertyChanged(nameof(NoticeText));
            OnPropertyChanged(nameof(AnnouncedStatus));
            _dismissNoticeCommand?.RaiseCanExecuteChanged();
        }

        // ----- Website

        /// <summary>Shows the web page of the current application in the browser of the user.</summary>
        public ICommand OpenWebsiteCommand => _openWebsiteCommand;

        public bool CanOpenWebsite => _tools != null && _current != null && _tools.CanOpenWebsite(_current.Info);

        private void OpenWebsite()
        {
            if (!CanOpenWebsite) return;
            ReportOpen(() => _tools!.OpenWebsite(_current!.Info), Strings.Open_WebsiteDone);
        }
    }
}
