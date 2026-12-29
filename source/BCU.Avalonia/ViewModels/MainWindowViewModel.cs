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
    public sealed class ThemeOption
    {
        public ThemeOption(ThemeChoice value, string label)
        {
            Value = value;
            Label = label;
        }

        public ThemeChoice Value { get; }
        public string Label { get; }

        public override string ToString() => Label;
    }

    public sealed partial class MainWindowViewModel : ObservableObject
    {
        private static readonly char[] SearchSeparators = { ' ', '\t' };

        private readonly IApplicationSource _source;
        private readonly IUninstallService? _uninstallService;
        private readonly ISettingsStore? _settingsStore;
        private readonly IApplicationTools? _tools;
        private readonly RelayCommand _exportCommand;
        private readonly RelayCommand _copyDetailsCommand;
        private readonly RelayCommand _openInstallFolderCommand;
        private readonly RelayCommand _openRegistryKeyCommand;
        private readonly RelayCommand _uninstallCommand;
        private readonly RelayCommand _uninstallQuietlyCommand;
        private readonly RelayCommand _reloadCommand;
        private readonly RelayCommand _selectAllCommand;
        private readonly RelayCommand _selectNoneCommand;
        private readonly RelayCommand _invertSelectionCommand;

        private IReadOnlyList<ApplicationRowViewModel> _allRows = Array.Empty<ApplicationRowViewModel>();
        private IReadOnlyList<ApplicationRowViewModel> _visibleRows = Array.Empty<ApplicationRowViewModel>();
        private IReadOnlyList<ListEntryViewModel> _entries = Array.Empty<ListEntryViewModel>();
        private CancellationTokenSource? _loadCancellation;
        private bool _updatingChecks;

        private string _searchText = string.Empty;
        private FilterChipViewModel _activeChip;
        private bool _hideMicrosoft;
        private bool _showUnregistered = true;
        private bool _showSystemComponents;
        private bool _showProtected;
        private bool _showTweaks = true;
        private bool _showStoreApps = true;
        private bool _showGroups = true;
        private ListEntryViewModel? _selectedEntry;
        private ApplicationRowViewModel? _current;
        private bool _isLoading;
        private string _statusText = Strings.Status_Ready;
        private string _selectionText = Strings.Status_NoneSelected;
        private string _totalText = string.Empty;
        private string _uninstallButtonText = Strings.Details_UninstallSelected;
        private ThemeOption _selectedTheme;
        private DensityLevel _density;
        private IconSizeLevel _iconSize;
        private TextSizeLevel _textSize;
        private bool _useMica = true;
        private SortOption _selectedSort;
        private bool _reverseSort;
        private bool _showSizeMap;
        private IReadOnlyList<SizeBarViewModel> _sizeBars = Array.Empty<SizeBarViewModel>();
        private SizeBarViewModel? _selectedSizeBar;
        private string _sizeMapSummary = string.Empty;
        private double? _windowWidth;
        private double? _windowHeight;
        private bool _isWindowMaximized;
        private double? _windowLeft;
        private double? _windowTop;

        /// <param name="uninstallService">Null for a window that only shows the list. The uninstall commands are then disabled.</param>
        /// <param name="settingsStore">Null for a window that keeps no settings.</param>
        /// <param name="tools">Null for a window without the export and without the commands that show a folder or a registry key.</param>
        /// <param name="actions">Null for a window without modify, MsiExec, properties, scripts and the lookup by path.</param>
        /// <param name="windowPicker">Null for a window without the uninstall by window.</param>
        /// <param name="listFilters">Null for a window without the advanced filter.</param>
        /// <param name="filePicker">Null for a window that cannot ask for an uninstall list file.</param>
        /// <param name="startupSystem">Null for a window without the startup manager.</param>
        public MainWindowViewModel(IApplicationSource source, IUninstallService? uninstallService = null,
            ISettingsStore? settingsStore = null, IApplicationTools? tools = null, IApplicationActions? actions = null,
            IWindowPicker? windowPicker = null, IListFilterService? listFilters = null, IFilePicker? filePicker = null,
            IStartupSystem? startupSystem = null)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _uninstallService = uninstallService;
            _settingsStore = settingsStore;
            _tools = tools;
            Flow = new UninstallFlowViewModel(uninstallService);
            Flow.StateChanged += OnFlowStateChanged;
            Flow.Closed += OnFlowClosed;
            // The new program reads the settings file when it starts, so the file is written before it starts
            Flow.RestartStarting += () => SaveSettings();
            Flow.RestartStarted += () => CloseRequested?.Invoke();
            InitializeActions(actions, windowPicker);

            Chips = new[]
            {
                new FilterChipViewModel(null, Strings.Chip_All, SelectChip),
                new FilterChipViewModel(CertificateState.Verified, Strings.Chip_Verified, SelectChip),
                new FilterChipViewModel(CertificateState.Unverified, Strings.Chip_Unverified, SelectChip),
                new FilterChipViewModel(CertificateState.Unregistered, Strings.Chip_Unregistered, SelectChip),
                new FilterChipViewModel(CertificateState.StoreApp, Strings.Chip_StoreApps, SelectChip),
                new FilterChipViewModel(CertificateState.NoCertificate, Strings.Chip_NoCertificate, SelectChip),
                new FilterChipViewModel(CertificateState.CheckFailed, Strings.Chip_CheckFailed, SelectChip, hideWhenEmpty: true)
            };
            ThemeOptions = new[]
            {
                new ThemeOption(ThemeChoice.System, Strings.Theme_System),
                new ThemeOption(ThemeChoice.Light, Strings.Theme_Light),
                new ThemeOption(ThemeChoice.Dark, Strings.Theme_Dark)
            };

            SortOptions = new[]
            {
                new SortOption(SortOrder.Name, Strings.Sort_Name),
                new SortOption(SortOrder.Publisher, Strings.Sort_Publisher),
                new SortOption(SortOrder.Size, Strings.Sort_Size),
                new SortOption(SortOrder.InstallDate, Strings.Sort_InstallDate),
                new SortOption(SortOrder.Certificate, Strings.Sort_Certificate),
                new SortOption(SortOrder.Version, Strings.Sort_Version),
                new SortOption(SortOrder.SupportLink, Strings.Column_SupportLink),
                new SortOption(SortOrder.UpdateLink, Strings.Column_UpdateLink),
                new SortOption(SortOrder.LastUsed, Strings.Column_LastUsed)
            };

            NameColumn = new ColumnHeaderViewModel(SortOrder.Name, Strings.Column_Name, SortByColumn);
            PublisherColumn = new ColumnHeaderViewModel(SortOrder.Publisher, Strings.Column_Publisher, SortByColumn);
            CertificateColumn = new ColumnHeaderViewModel(SortOrder.Certificate, Strings.Column_Certificate, SortByColumn);
            VersionColumn = new ColumnHeaderViewModel(SortOrder.Version, Strings.Column_Version, SortByColumn);
            InstalledColumn = new ColumnHeaderViewModel(SortOrder.InstallDate, Strings.Column_Installed, SortByColumn);
            SizeColumn = new ColumnHeaderViewModel(SortOrder.Size, Strings.Column_Size, SortByColumn);
            SupportLinkColumn = new ColumnHeaderViewModel(SortOrder.SupportLink, Strings.Column_SupportLink, SortByColumn);
            UpdateLinkColumn = new ColumnHeaderViewModel(SortOrder.UpdateLink, Strings.Column_UpdateLink, SortByColumn);
            LastUsedColumn = new ColumnHeaderViewModel(SortOrder.LastUsed, Strings.Column_LastUsed, SortByColumn);
            Columns = new[]
            {
                NameColumn, PublisherColumn, CertificateColumn, VersionColumn, InstalledColumn, SizeColumn,
                SupportLinkColumn, UpdateLinkColumn, LastUsedColumn
            };

            // The saved settings are applied before the first list is built, so nothing is saved back here.
            var settings = (settingsStore?.Load() ?? new AppSettings()).Sanitized();
            Flow.Preferences = settings.Uninstall;
            Flow.PreferencesChanged += () => SaveSettings();
            _selectedTheme = ThemeOptions.First(x => x.Value == settings.Theme);
            _density = settings.Density;
            _iconSize = settings.IconSize;
            _textSize = settings.TextSize;
            _useMica = settings.UseMica;
            _activeChip = Chips.FirstOrDefault(x => x.State == settings.Filter) ?? Chips[0];
            _activeChip.IsActive = true;
            _hideMicrosoft = settings.HideMicrosoft;
            _showUnregistered = settings.ShowUnregistered;
            _showSystemComponents = settings.ShowSystemComponents;
            _showProtected = settings.ShowProtected;
            _showTweaks = settings.ShowTweaks;
            _showStoreApps = settings.ShowStoreApps;
            _showGroups = settings.ShowGroups;
            _selectedSort = SortOptions.First(x => x.Value == settings.Sort);
            _reverseSort = settings.ReverseSort;
            _showSizeMap = settings.ShowSizeMap;
            _windowWidth = settings.WindowWidth;
            _windowHeight = settings.WindowHeight;
            _isWindowMaximized = settings.IsMaximized;
            _windowLeft = settings.WindowLeft;
            _windowTop = settings.WindowTop;
            _hunterLeft = settings.HunterLeft;
            _hunterTop = settings.HunterTop;
            InitListView(settings, listFilters, filePicker);
            _startupSystem = startupSystem;
            RestorePointCommand = new RelayCommand(() => Dialog.OpenRestorePoint(_uninstallService!),
                () => CanOpenDialog && _uninstallService != null);
            _openStartupManagerCommand = new RelayCommand(OpenStartupManager, () => CanOpenDialog && _startupSystem != null);

            _reloadCommand = new RelayCommand(() => _ = ReloadAsync(), () => !IsLoading && !Flow.IsOpen && !_isLookingUp);
            _selectAllCommand = new RelayCommand(() => SetChecks(_ => true), () => !_easyMode && _visibleRows.Count > 0);
            _selectNoneCommand = new RelayCommand(() => SetChecks(_ => false), () => !_easyMode && _visibleRows.Count > 0);
            _invertSelectionCommand = new RelayCommand(() => SetChecks(row => !row.IsChecked), () => !_easyMode && _visibleRows.Count > 0);

            _uninstallCommand = new RelayCommand(() => BeginUninstall(false), CanBeginUninstall);
            _uninstallQuietlyCommand = new RelayCommand(() => BeginUninstall(true), CanBeginUninstall);

            _exportCommand = new RelayCommand(() => _ = ExportAsync(), CanExport);
            _copyDetailsCommand = new RelayCommand(() => _ = CopyDetailsAsync(), () => _current != null);
            _openInstallFolderCommand = new RelayCommand(OpenInstallFolder, () => CanOpenInstallFolder);
            _openRegistryKeyCommand = new RelayCommand(OpenRegistryKey, () => CanOpenRegistryKey);
            InitLinks();

            UpdateColumns();
            UpdateTexts();
        }

        /// <summary>Raised when the window must close, for example after the program started again with administrator rights.</summary>
        public event Action? CloseRequested;

        /// <summary>
        ///     Asks the user for the file of an export. It returns null when the user cancels. The window sets
        ///     it. Without it the export does nothing.
        /// </summary>
        public Func<Task<string?>>? PickExportFile { get; set; }

        /// <summary>Puts a text on the clipboard. The window sets it.</summary>
        public Func<string, Task>? CopyText { get; set; }

        public ColumnHeaderViewModel NameColumn { get; }
        public ColumnHeaderViewModel PublisherColumn { get; }
        public ColumnHeaderViewModel CertificateColumn { get; }
        public ColumnHeaderViewModel VersionColumn { get; }
        public ColumnHeaderViewModel InstalledColumn { get; }
        public ColumnHeaderViewModel SizeColumn { get; }
        public ColumnHeaderViewModel SupportLinkColumn { get; }
        public ColumnHeaderViewModel UpdateLinkColumn { get; }
        public ColumnHeaderViewModel LastUsedColumn { get; }

        /// <summary>The names of the columns of the list, from left to right.</summary>
        public IReadOnlyList<ColumnHeaderViewModel> Columns { get; }

        /// <summary>
        ///     Writes the checked applications to a file that the user picks, or the applications that the list
        ///     shows when none is checked. The extension .csv gives comma separated text, any other gives JSON.
        /// </summary>
        public ICommand ExportCommand => _exportCommand;

        /// <summary>Puts the details of the current application on the clipboard as text.</summary>
        public ICommand CopyDetailsCommand => _copyDetailsCommand;

        public ICommand OpenInstallFolderCommand => _openInstallFolderCommand;
        public ICommand OpenRegistryKeyCommand => _openRegistryKeyCommand;

        public bool CanOpenInstallFolder => _tools != null && _current != null && _tools.CanOpenInstallFolder(_current.Info);
        public bool CanOpenRegistryKey => _tools != null && _current != null && _tools.CanOpenRegistryKey(_current.Info);

        /// <summary>Tooltip of the export button. It says what is written, or why the button is disabled.</summary>
        public string ExportTooltip
        {
            get
            {
                if (_tools == null) return Strings.Command_NotAvailableTooltip;
                var checkedCount = CheckedCount;
                return checkedCount > 0
                    ? string.Format(CultureInfo.CurrentCulture, Strings.Export_TooltipChecked, checkedCount)
                    : string.Format(CultureInfo.CurrentCulture, Strings.Export_TooltipShown, _visibleRows.Count);
            }
        }

        /// <summary>The checked applications, or the shown ones when none is checked, in the order of the list.</summary>
        public IReadOnlyList<ApplicationInfo> ExportTargets()
        {
            var checkedRows = _allRows.Where(x => x.IsChecked)
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            return (checkedRows.Count > 0 ? checkedRows : _visibleRows).Select(x => x.Info).ToList();
        }

        private bool CanExport()
        {
            return _tools != null && !IsLoading && !Flow.IsOpen && (_visibleRows.Count > 0 || _allRows.Any(x => x.IsChecked));
        }

        public static ExportFormat FormatOfFile(string file)
        {
            return file != null && file.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? ExportFormat.Csv : ExportFormat.Json;
        }

        public async Task ExportAsync()
        {
            if (!CanExport() || PickExportFile == null) return;

            var applications = ExportTargets();
            string? file;
            try
            {
                file = await PickExportFile();
            }
            catch (Exception ex)
            {
                SetProblem(string.Format(CultureInfo.CurrentCulture, Strings.Export_Failed, ex.Message));
                return;
            }
            if (string.IsNullOrWhiteSpace(file)) return;

            ExportResult result;
            try
            {
                result = _tools!.Export(applications, file, FormatOfFile(file));
            }
            catch (Exception ex)
            {
                result = new ExportResult(false, 0, ex.Message);
            }

            var culture = CultureInfo.CurrentCulture;
            var text = result.Success
                ? string.Format(culture, Strings.Export_Done, result.Count, file)
                : string.Format(culture, Strings.Export_Failed, result.Message);
            SetStatus(result.Success && !string.IsNullOrEmpty(result.Message) ? text + " " + result.Message : text, !result.Success);
        }

        public async Task CopyDetailsAsync()
        {
            var row = _current;
            if (row == null || CopyText == null) return;

            try
            {
                await CopyText(row.DetailsText());
                StatusText = string.Format(CultureInfo.CurrentCulture, Strings.Copy_Done, row.Name);
            }
            catch (Exception ex)
            {
                SetProblem(string.Format(CultureInfo.CurrentCulture, Strings.Copy_Failed, ex.Message));
            }
        }

        private void OpenInstallFolder()
        {
            if (!CanOpenInstallFolder) return;
            ReportOpen(() => _tools!.OpenInstallFolder(_current!.Info), Strings.Open_FolderDone);
        }

        private void OpenRegistryKey()
        {
            if (!CanOpenRegistryKey) return;
            ReportOpen(() => _tools!.OpenRegistryKey(_current!.Info), Strings.Open_RegistryKeyDone);
        }

        private void ReportOpen(Func<string?> open, string doneText)
        {
            var name = _current!.Name;
            string? problem;
            try
            {
                problem = open();
            }
            catch (Exception ex)
            {
                problem = ex.Message;
            }

            var culture = CultureInfo.CurrentCulture;
            SetStatus(problem == null
                ? string.Format(culture, doneText, name)
                : string.Format(culture, Strings.Open_Failed, name, problem), problem != null);
        }

        private void RaiseToolCommands()
        {
            _exportCommand.RaiseCanExecuteChanged();
            _copyDetailsCommand.RaiseCanExecuteChanged();
            _openInstallFolderCommand.RaiseCanExecuteChanged();
            _openRegistryKeyCommand.RaiseCanExecuteChanged();
            _openWebsiteCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(CanOpenInstallFolder));
            OnPropertyChanged(nameof(CanOpenRegistryKey));
            OnPropertyChanged(nameof(CanOpenWebsite));
            RaiseLinkCommands();
            OnPropertyChanged(nameof(ExportTooltip));
            RaiseActionCommands();
        }

        public IReadOnlyList<FilterChipViewModel> Chips { get; }
        public IReadOnlyList<ThemeOption> ThemeOptions { get; }
        public IReadOnlyList<SortOption> SortOptions { get; }

        public ICommand ReloadCommand => _reloadCommand;
        public ICommand SelectAllCommand => _selectAllCommand;
        public ICommand SelectNoneCommand => _selectNoneCommand;
        public ICommand InvertSelectionCommand => _invertSelectionCommand;

        /// <summary>Opens the confirmation for the checked applications. Nothing is uninstalled before the user confirms.</summary>
        public ICommand UninstallCommand => _uninstallCommand;

        /// <summary>The same as <see cref="UninstallCommand" />, with the quiet uninstallers chosen in the confirmation.</summary>
        public ICommand UninstallQuietlyCommand => _uninstallQuietlyCommand;

        /// <summary>The confirmation, the progress, the results and the leftovers of an uninstall.</summary>
        public UninstallFlowViewModel Flow { get; }

        /// <summary>The lines of the program list in display order: group headers and applications.</summary>
        public IReadOnlyList<ListEntryViewModel> Entries
        {
            get => _entries;
            private set
            {
                if (SetProperty(ref _entries, value)) OnPropertyChanged(nameof(IsListEmpty));
            }
        }

        /// <summary>The applications that pass all filters, in display order.</summary>
        public IReadOnlyList<ApplicationRowViewModel> VisibleRows => _visibleRows;

        public bool IsListEmpty => _entries.Count == 0 && !IsLoading && ShowList;

        /// <summary>
        ///     Text of the search box. Words are separated by spaces. An application is shown when its name,
        ///     publisher or version contains one of the words or more.
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value ?? string.Empty)) RebuildEntries();
            }
        }

        public bool HideMicrosoft
        {
            get => _hideMicrosoft;
            set { if (SetProperty(ref _hideMicrosoft, value)) RebuildAndSave(); }
        }

        public bool ShowUnregistered
        {
            get => _showUnregistered;
            set { if (SetProperty(ref _showUnregistered, value)) RebuildAndSave(); }
        }

        public bool ShowSystemComponents
        {
            get => _showSystemComponents;
            set { if (SetProperty(ref _showSystemComponents, value)) RebuildAndSave(); }
        }

        public bool ShowProtected
        {
            get => _showProtected;
            set { if (SetProperty(ref _showProtected, value)) RebuildAndSave(); }
        }

        public bool ShowTweaks
        {
            get => _showTweaks;
            set { if (SetProperty(ref _showTweaks, value)) RebuildAndSave(); }
        }

        public bool ShowStoreApps
        {
            get => _showStoreApps;
            set { if (SetProperty(ref _showStoreApps, value)) RebuildAndSave(); }
        }

        /// <summary>Show a header with the first letter above each group of applications.</summary>
        public bool ShowGroups
        {
            get => _showGroups;
            set { if (SetProperty(ref _showGroups, value)) RebuildAndSave(); }
        }

        /// <summary>The order of the applications. Group headers are shown only with the order by name.</summary>
        public SortOption SelectedSort
        {
            get => _selectedSort;
            set
            {
                // A list control sets null while its items change. The order then stays as it is.
                if (value == null || !SetProperty(ref _selectedSort, value)) return;
                UpdateColumns();
                RebuildAndSave();
                EstimateLastUsedIfNeeded();
            }
        }

        // ----- Last used (estimated): the estimate reads the registry, so a scan makes it only when the column is shown or sorted by

        private bool _lastUsedScanned;
        private bool _scanCompleted;

        /// <summary>True when the source makes the estimate on request, and the column "Last used" is shown or the list is sorted by it.</summary>
        private bool LastUsedWanted => _source.EstimatesLastUsedOnRequest
            && (_selectedSort.Value == SortOrder.LastUsed || _columns.Any(x => x.Column == ListColumn.LastUsed && x.IsVisible));

        /// <summary>
        ///     The last scan did not estimate the last use and the user now needs it: scan again. A scan that is running, or a dialog that
        ///     holds the applications, delays it to the end of the scan.
        /// </summary>
        private void EstimateLastUsedIfNeeded()
        {
            if (_scanCompleted && !_lastUsedScanned && LastUsedWanted && !IsLoading && !Flow.IsOpen) _ = ReloadAsync();
        }

        /// <summary>Tells the source whether the next scan estimates the last use.</summary>
        private void PrepareLastUsedEstimate()
        {
            var wanted = LastUsedWanted;
            if (_source.EstimatesLastUsedOnRequest) _source.EstimateLastUsed = wanted;
            _lastUsedScanned = wanted;
        }

        /// <summary>
        ///     Turn the order around. The first order of name, publisher, certificate and version has the lowest
        ///     value first. The first order of size and install date has the highest value first. An application
        ///     with no value comes last in both orders.
        /// </summary>
        public bool ReverseSort
        {
            get => _reverseSort;
            set
            {
                if (!SetProperty(ref _reverseSort, value)) return;
                UpdateColumns();
                RebuildAndSave();
            }
        }

        /// <summary>A column name was used: sort by the column, or turn the order around when the list is sorted by it.</summary>
        private void SortByColumn(ColumnHeaderViewModel column)
        {
            if (_selectedSort.Value == column.Order)
            {
                ReverseSort = !_reverseSort;
                return;
            }

            // One change of the list for both values
            _reverseSort = false;
            OnPropertyChanged(nameof(ReverseSort));
            SelectedSort = SortOptions.First(x => x.Value == column.Order);
        }

        private void UpdateColumns()
        {
            foreach (var column in Columns)
            {
                column.Update(column.Order == _selectedSort.Value,
                    ColumnHeaderViewModel.StartsAscending(column.Order) != _reverseSort);
            }
        }

        /// <summary>Show the size map in place of the list: one bar for each application, the largest first.</summary>
        public bool ShowSizeMap
        {
            get => _showSizeMap;
            set
            {
                if (!SetProperty(ref _showSizeMap, value)) return;
                OnPropertyChanged(nameof(ShowList));
                OnPropertyChanged(nameof(ShowSizeMapView));
                OnPropertyChanged(nameof(IsListEmpty));
                OnPropertyChanged(nameof(IsSizeMapEmpty));
                RebuildAndSave();
            }
        }

        public bool ShowList => !_showSizeMap || _easyMode;

        /// <summary>
        ///     The applications that pass all filters and have a size, the largest first. Empty while the size
        ///     map is not shown.
        /// </summary>
        public IReadOnlyList<SizeBarViewModel> SizeBars
        {
            get => _sizeBars;
            private set
            {
                if (SetProperty(ref _sizeBars, value)) OnPropertyChanged(nameof(IsSizeMapEmpty));
            }
        }

        public bool IsSizeMapEmpty => ShowSizeMapView && _sizeBars.Count == 0 && !IsLoading;

        /// <summary>How many applications the size map shows, their size, and how many have no size.</summary>
        public string SizeMapSummary
        {
            get => _sizeMapSummary;
            private set => SetProperty(ref _sizeMapSummary, value);
        }

        /// <summary>The bar that the size map has selected. Its application is shown in the details pane.</summary>
        public SizeBarViewModel? SelectedSizeBar
        {
            get => _selectedSizeBar;
            set
            {
                if (!SetProperty(ref _selectedSizeBar, value)) return;
                if (value == null) return;
                Current = value.Row;
                // Without check boxes the selected bar is the marked application
                SetSelectedRows(new[] { value.Row });
            }
        }

        /// <summary>The saved size of the window when it is not maximized. Null for the size of the design.</summary>
        public double? WindowWidth => _windowWidth;

        public double? WindowHeight => _windowHeight;
        public bool IsWindowMaximized => _isWindowMaximized;

        /// <summary>The saved place of the window when it is not maximized, in device pixels. Null when none is saved.</summary>
        public double? WindowLeft => _windowLeft;

        public double? WindowTop => _windowTop;

        /// <summary>The settings as they were loaded, for the window to decide how it opens.</summary>
        public AppSettings WindowSettings => new()
        {
            WindowWidth = _windowWidth,
            WindowHeight = _windowHeight,
            WindowLeft = _windowLeft,
            WindowTop = _windowTop,
            IsMaximized = _isWindowMaximized
        };

        /// <summary>
        ///     Keeps the size of the window. The window calls it when it closes.
        /// </summary>
        /// <param name="width">The width when the window is not maximized.</param>
        /// <param name="height">The height when the window is not maximized.</param>
        public void SetWindowState(double width, double height, bool isMaximized, double? left = null, double? top = null)
        {
            var size = new AppSettings { WindowWidth = width, WindowHeight = height }.Sanitized();
            // A size that is out of range keeps the size that was saved before
            if (size.WindowWidth.HasValue)
            {
                _windowWidth = size.WindowWidth;
                _windowHeight = size.WindowHeight;
            }
            // A place that is not a pair of numbers keeps the place that was saved before
            var place = new AppSettings { WindowLeft = left, WindowTop = top }.Sanitized();
            if (place.WindowLeft.HasValue)
            {
                _windowLeft = place.WindowLeft;
                _windowTop = place.WindowTop;
            }
            _isWindowMaximized = isMaximized;
            SaveSettings();
        }

        /// <summary>The settings as they are now.</summary>
        public RelayCommand RestorePointCommand { get; }

        public AppSettings CurrentSettings()
        {
            return new AppSettings
            {
                Uninstall = Flow.Preferences,
                Theme = _selectedTheme.Value,
                Density = _density,
                IconSize = _iconSize,
                TextSize = _textSize,
                UseMica = _useMica,
                Filter = _activeChip.State,
                HideMicrosoft = _hideMicrosoft,
                ShowUnregistered = _showUnregistered,
                ShowSystemComponents = _showSystemComponents,
                ShowProtected = _showProtected,
                ShowTweaks = _showTweaks,
                ShowStoreApps = _showStoreApps,
                ShowGroups = _showGroups,
                Sort = _selectedSort.Value,
                ReverseSort = _reverseSort,
                ShowSizeMap = _showSizeMap,
                WindowWidth = _windowWidth,
                WindowHeight = _windowHeight,
                IsMaximized = _isWindowMaximized,
                WindowLeft = _windowLeft,
                WindowTop = _windowTop,
                HunterLeft = _hunterLeft,
                HunterTop = _hunterTop,
                Only = _only,
                Columns = ListColumns.ToSettings(_columns),
                DoubleClick = _selectedDoubleClick.Value,
                ShowCheckBoxes = _showCheckBoxes,
                ShowToolbar = _showToolbar,
                ShowSettingsPane = _showSettingsPane,
                ShowStatusBar = _showStatusBar,
                EasyMode = _easyMode,
                SuggestEasyMode = _suggestEasyMode
            };
        }

        /// <summary>Writes the settings to the store. False when there is no store or the store could not save.</summary>
        public bool SaveSettings()
        {
            return _settingsStore != null && _settingsStore.Save(CurrentSettings());
        }

        private void RebuildAndSave()
        {
            RebuildEntries();
            SaveSettings();
        }

        /// <summary>The line that the list control has selected. A group header does not change <see cref="Current" />.</summary>
        public ListEntryViewModel? SelectedEntry
        {
            get => _selectedEntry;
            set
            {
                if (!SetProperty(ref _selectedEntry, value)) return;
                if (value is ApplicationRowViewModel row) Current = row;
            }
        }

        /// <summary>The application that the details pane shows.</summary>
        public ApplicationRowViewModel? Current
        {
            get => _current;
            private set
            {
                if (!SetProperty(ref _current, value)) return;
                OnPropertyChanged(nameof(HasCurrent));
                RaiseToolCommands();
            }
        }

        public bool HasCurrent => _current != null;

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (!SetProperty(ref _isLoading, value)) return;
                OnPropertyChanged(nameof(IsListEmpty));
                OnPropertyChanged(nameof(IsSizeMapEmpty));
                _reloadCommand.RaiseCanExecuteChanged();
                RaiseUninstallCommands();
                RaiseToolCommands();
                // A reload empties the list: the hunt result goes, and no hunt starts during the load
                if (value) ResetHunter();
                RaiseHunterCommands();
            }
        }

        /// <summary>The shortest time between two progress texts of a scan in the status. Zero shows each report.</summary>
        public TimeSpan ProgressInterval { get; set; } = TimeSpan.FromMilliseconds(250);

        public string StatusText
        {
            get => _statusText;
            private set => SetStatus(value, false);
        }

        public string SelectionText
        {
            get => _selectionText;
            private set => SetProperty(ref _selectionText, value);
        }

        public string TotalText
        {
            get => _totalText;
            private set => SetProperty(ref _totalText, value);
        }

        public string UninstallButtonText
        {
            get => _uninstallButtonText;
            private set => SetProperty(ref _uninstallButtonText, value);
        }

        public int CheckedCount => _allRows.Count(x => x.IsChecked);

        /// <summary>Tooltip of the uninstall buttons. It says why a disabled button is disabled.</summary>
        public string UninstallTooltip => UninstallHint(Strings.Command_UninstallTooltip);

        public string UninstallQuietlyTooltip => UninstallHint(Strings.Command_UninstallQuietlyTooltip);

        private string UninstallHint(string enabledText)
        {
            if (_uninstallService == null) return Strings.Command_NotAvailableTooltip;
            return CheckedCount == 0 ? Strings.Command_SelectFirstTooltip : enabledText;
        }

        private bool CanBeginUninstall()
        {
            return _uninstallService != null && !IsLoading && !Flow.IsOpen && !_isLookingUp && _allRows.Any(x => x.IsChecked);
        }

        private void BeginUninstall(bool preferQuiet)
        {
            if (!CanBeginUninstall()) return;

            // Every checked application is listed in the confirmation, also one that a filter hides.
            var applications = _allRows.Where(x => x.IsChecked)
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(x => x.Info)
                .ToList();
            Flow.Open(applications, preferQuiet, _easyMode);
        }

        private void OnFlowStateChanged()
        {
            _reloadCommand.RaiseCanExecuteChanged();
            RaiseUninstallCommands();
            RaiseToolCommands();
        }

        private void OnFlowClosed(bool machineChanged)
        {
            // An uninstall changes the list of installed applications, so the list is read again.
            if (machineChanged) _ = ReloadAsync();
        }

        private void RaiseUninstallCommands()
        {
            _uninstallCommand.RaiseCanExecuteChanged();
            _uninstallQuietlyCommand.RaiseCanExecuteChanged();
        }

        public ThemeOption SelectedTheme
        {
            get => _selectedTheme;
            set
            {
                // A list control sets null while its items change. The theme then stays as it is.
                if (value != null && SetProperty(ref _selectedTheme, value)) SaveSettings();
            }
        }

        /// <summary>The density of the window as the position of the slider: 0 Compact, 1 Standard, 2 Comfortable.</summary>
        public int DensityStep
        {
            get => (int)_density;
            set
            {
                if (!Enum.IsDefined(typeof(DensityLevel), value)) return;
                var level = (DensityLevel)value;
                if (level == _density) return;
                _density = level;
                OnPropertyChanged(nameof(DensityStep));
                OnPropertyChanged(nameof(Density));
                OnPropertyChanged(nameof(DensityText));
                SaveSettings();
            }
        }

        public DensityLevel Density => _density;

        /// <summary>The name of the density level, in the language of the window. It is the value text of the slider.</summary>
        public string DensityText => DensityName(_density);

        public static string DensityName(DensityLevel level)
        {
            return level switch
            {
                DensityLevel.Compact => Strings.Density_Compact,
                DensityLevel.Comfortable => Strings.Density_Comfortable,
                _ => Strings.Density_Standard
            };
        }

        /// <summary>Use the Mica window material where the system has it. False for a solid background.</summary>
        public bool UseMica
        {
            get => _useMica;
            set
            {
                if (SetProperty(ref _useMica, value)) SaveSettings();
            }
        }

        public async Task ReloadAsync()
        {
            // A scan replaces the applications that an open uninstall works on.
            if (Flow.IsOpen) return;

            CancelLoad();
            var cancellation = new CancellationTokenSource();
            _loadCancellation = cancellation;

            IsLoading = true;
            StatusText = Strings.Status_Loading;
            try
            {
                // A scan reports once for each step of each source. The status text is a live region, so each report
                // is an event for a screen reader, and a client of UI Automation answers each event on the UI thread.
                // The text changes at most once in the progress interval; the final status always shows.
                var throttle = new ProgressThrottle(ProgressInterval);
                var progress = new Progress<string>(text =>
                {
                    if (cancellation.IsCancellationRequested || string.IsNullOrEmpty(text)) return;
                    if (throttle.ShouldShow(Environment.TickCount64)) StatusText = text;
                });
                var token = cancellation.Token;
                PrepareLastUsedEstimate();
                var result = await _source.GetApplicationsAsync(progress, token);
                if (token.IsCancellationRequested) return;

                // Progress reports are queued. Cancel first, so that a report that arrives late cannot replace the final status.
                cancellation.Cancel();
                SetApplications(result.Applications);
                // The advanced filter tests the new applications on a background thread. The scan ends with it.
                await _filterTask;
                if (!ReferenceEquals(_loadCancellation, cancellation)) return;

                if (result.MissingHelpers.Count > 0 || result.FailedSources.Count > 0)
                    SetProblem(DescribeScanProblem(result));
                else if (!HasAdvancedFilterProblem)
                    StatusText = result.LastUsedNotChecked > 0
                        ? string.Format(CultureInfo.CurrentCulture, Strings.Status_LastUseTimeLimit, result.LastUsedNotChecked)
                        : Strings.Status_Ready;
                _scanCompleted = true;
            }
            catch (OperationCanceledException)
            {
                if (ReferenceEquals(_loadCancellation, cancellation)) StatusText = Strings.Status_Ready;
            }
            catch (Exception ex)
            {
                if (ReferenceEquals(_loadCancellation, cancellation))
                    SetProblem(string.Format(CultureInfo.CurrentCulture, Strings.Status_LoadFailed, ex.Message));
            }
            finally
            {
                if (ReferenceEquals(_loadCancellation, cancellation))
                {
                    _loadCancellation = null;
                    IsLoading = false;
                }
                cancellation.Dispose();
            }

            // The user can have asked for the column while the scan ran
            EstimateLastUsedIfNeeded();
        }

        /// <summary>
        ///     The status text of a scan that did not read every source. A missing helper file is named with its
        ///     file name and the way to get it, because the names of the sources alone do not tell the cause.
        /// </summary>
        internal static string DescribeScanProblem(ApplicationScanResult result)
        {
            var culture = CultureInfo.CurrentCulture;
            var parts = new List<string>();
            if (result.FailedSources.Count > 0)
                parts.Add(string.Format(culture, Strings.Status_SourcesFailed, string.Join(", ", result.FailedSources)));
            if (result.MissingHelpers.Count > 0)
                parts.Add(string.Format(culture, Strings.Status_HelpersMissing, string.Join(", ", result.MissingHelpers)));
            if (result.LastUsedNotChecked > 0)
                parts.Add(string.Format(culture, Strings.Status_LastUseTimeLimit, result.LastUsedNotChecked));
            return string.Join(" ", parts);
        }

        /// <summary>
        ///     Stops a scan that is in progress. The window is usable at once. The result of the stopped scan is
        ///     ignored when it arrives.
        /// </summary>
        public void CancelLoad()
        {
            var cancellation = _loadCancellation;
            if (cancellation == null) return;

            _loadCancellation = null;
            cancellation.Cancel();
            IsLoading = false;
            StatusText = Strings.Status_Ready;
        }

        private void SetApplications(IReadOnlyList<ApplicationInfo> applications)
        {
            _allRows = applications.Select(x => new ApplicationRowViewModel(x, OnRowCheckedChanged)).ToList();
            // The applications of the last hunt belong to the old list
            ResetHunter();
            Current = null;
            // The result of the last test stays in the list until the new test ends
            RestartFilterRun();
            RebuildEntries();
        }

        private void SelectChip(FilterChipViewModel chip)
        {
            if (ReferenceEquals(_activeChip, chip)) return;
            _activeChip.IsActive = false;
            _activeChip = chip;
            chip.IsActive = true;
            RebuildAndSave();
        }

        private bool PassesShowOptions(ApplicationInfo info)
        {
            // Easy mode shows the programs of a person: no advanced filter, no switch of the pane and no system part
            if (_easyMode) return PassesEasyMode(info);

            // An advanced filter takes the place of the view and of the switches, as in the Windows Forms window
            if (_advancedFilter != null) return _advancedMatches.Contains(info.Id);

            if (!PassesCondition(info)) return false;
            if (_hideMicrosoft && info.Publisher.Contains("Microsoft", StringComparison.OrdinalIgnoreCase)) return false;
            if (!_showUnregistered && info.Certificate == CertificateState.Unregistered) return false;
            if (!_showSystemComponents && info.IsSystemComponent) return false;
            if (!_showProtected && info.IsProtected) return false;
            if (!_showTweaks && info.IsTweak) return false;
            if (!_showStoreApps && info.Certificate == CertificateState.StoreApp) return false;
            return true;
        }

        private static bool PassesSearch(ApplicationInfo info, string[] words)
        {
            if (words.Length == 0) return true;
            foreach (var word in words)
            {
                if (info.Name.Contains(word, StringComparison.CurrentCultureIgnoreCase) ||
                    info.Publisher.Contains(word, StringComparison.CurrentCultureIgnoreCase) ||
                    info.Version.Contains(word, StringComparison.CurrentCultureIgnoreCase))
                    return true;
            }
            return false;
        }

        private void RebuildEntries()
        {
            _isRebuilding = true;
            try
            {
                RebuildEntriesCore();
            }
            finally
            {
                _isRebuilding = false;
            }

            OnPropertyChanged(nameof(SelectedQuickFilter));
            if (!_showCheckBoxes)
            {
                DropHiddenChecks();
                ChecksReplaced?.Invoke();
            }
        }

        private void RebuildEntriesCore()
        {
            var shown = _allRows.Where(x => PassesShowOptions(x.Info)).ToList();

            foreach (var chip in Chips)
                chip.Count = chip.State == null ? shown.Count : shown.Count(x => x.Certificate == chip.State.Value);

            var words = _searchText.Split(SearchSeparators, StringSplitOptions.RemoveEmptyEntries);
            var activeState = _easyMode ? null : _activeChip.State;
            var visible = shown
                .Where(x => (activeState == null || x.Certificate == activeState.Value) && PassesSearch(x.Info, words))
                .Select(x => (Row: x, Group: GroupKey.FromName(x.Name)));

            // A group is a first letter, so the headers only fit the order by name.
            var sort = _selectedSort.Value;
            var showGroups = _showGroups && sort == SortOrder.Name;
            var byName = StringComparer.CurrentCultureIgnoreCase;
            var descending = ColumnHeaderViewModel.StartsAscending(sort) == _reverseSort;

            // With groups the group is the first sort key. A name such as "(R) Tool" is in group R, but its
            // text sorts before all letters, so a sort by name alone can split a group.
            // An application with no size, no date or no version comes last in both orders.
            var sorted = (sort switch
                {
                    SortOrder.Publisher => Ordered(visible, x => x.Row.Info.Publisher, byName, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    SortOrder.Certificate => Ordered(visible, x => x.Row.CertificateText, byName, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    SortOrder.Version => Then(visible.OrderBy(x => string.IsNullOrWhiteSpace(x.Row.Info.Version)),
                            x => x.Row.Info.Version, VersionTextComparer.Instance, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    SortOrder.SupportLink => Then(visible.OrderBy(x => x.Row.SupportLink.Length == 0),
                            x => x.Row.SupportLink, byName, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    SortOrder.UpdateLink => Then(visible.OrderBy(x => x.Row.UpdateLink.Length == 0),
                            x => x.Row.UpdateLink, byName, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    SortOrder.Size => Then(visible.OrderBy(x => x.Row.Info.SizeBytes <= 0),
                            x => x.Row.Info.SizeBytes, Comparer<long>.Default, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    SortOrder.LastUsed => Then(visible.OrderBy(x => !x.Row.Info.LastUsedEstimate.HasValue),
                            x => x.Row.Info.LastUsedEstimate ?? DateTime.MinValue, Comparer<DateTime>.Default, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    SortOrder.InstallDate => Then(visible.OrderBy(x => !x.Row.Info.InstallDate.HasValue),
                            x => x.Row.Info.InstallDate ?? DateTime.MinValue, Comparer<DateTime>.Default, descending)
                        .ThenBy(x => x.Row.Name, byName),
                    _ => showGroups
                        ? Then(Ordered(visible, x => x.Group, GroupKey.Comparer, descending), x => x.Row.Name, byName, descending)
                        : Ordered(visible, x => x.Row.Name, byName, descending)
                })
                .ToList();

            var entries = new List<ListEntryViewModel>(sorted.Count + 32);
            var rows = new List<ApplicationRowViewModel>(sorted.Count);
            GroupKey? lastGroup = null;
            foreach (var item in sorted)
            {
                if (showGroups && (lastGroup == null || lastGroup.Value != item.Group))
                {
                    entries.Add(new GroupHeaderViewModel(item.Group.Title));
                    lastGroup = item.Group;
                }
                entries.Add(item.Row);
                rows.Add(item.Row);
            }

            _visibleRows = rows;
            OnPropertyChanged(nameof(VisibleRows));
            Entries = entries;

            // The list control clears its selection when the lines change. Select the current application again if it is still shown.
            SelectedEntry = _current != null && rows.Contains(_current) ? _current : null;
            RebuildSizeBars();

            _selectAllCommand.RaiseCanExecuteChanged();
            _selectNoneCommand.RaiseCanExecuteChanged();
            _invertSelectionCommand.RaiseCanExecuteChanged();
            UpdateTexts();
        }

        private static IOrderedEnumerable<T> Ordered<T, TKey>(IEnumerable<T> items, Func<T, TKey> key, IComparer<TKey> comparer,
            bool descending)
        {
            return descending ? items.OrderByDescending(key, comparer) : items.OrderBy(key, comparer);
        }

        private static IOrderedEnumerable<T> Then<T, TKey>(IOrderedEnumerable<T> items, Func<T, TKey> key, IComparer<TKey> comparer,
            bool descending)
        {
            return descending ? items.ThenByDescending(key, comparer) : items.ThenBy(key, comparer);
        }

        private void RebuildSizeBars()
        {
            if (!_showSizeMap || _easyMode)
            {
                SelectedSizeBar = null;
                SizeBars = Array.Empty<SizeBarViewModel>();
                SizeMapSummary = string.Empty;
                return;
            }

            // The order of the bars does not follow the order of the list: the map is always the largest first.
            var withSize = _visibleRows.Where(x => x.Info.SizeBytes > 0)
                .OrderByDescending(x => x.Info.SizeBytes)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            var largest = withSize.Count > 0 ? withSize[0].Info.SizeBytes : 0;
            var total = withSize.Sum(x => x.Info.SizeBytes);

            var bars = withSize.Select(x => new SizeBarViewModel(x, largest, total)).ToList();
            SizeBars = bars;
            SelectedSizeBar = _current == null ? null : bars.FirstOrDefault(x => ReferenceEquals(x.Row, _current));
            var withoutSize = _visibleRows.Count - withSize.Count;
            SizeMapSummary = withSize.Count == 0
                ? string.Format(CultureInfo.CurrentCulture, Strings.SizeMap_SummaryNone, withoutSize)
                : string.Format(CultureInfo.CurrentCulture, Strings.SizeMap_Summary, withSize.Count, DisplayFormat.Size(total), withoutSize);
        }

        private void SetChecks(Func<ApplicationRowViewModel, bool> newValue)
        {
            _updatingChecks = true;
            try
            {
                foreach (var row in _visibleRows)
                    row.IsChecked = newValue(row);
            }
            finally
            {
                _updatingChecks = false;
            }
            UpdateTexts();
            ChecksReplaced?.Invoke();
        }

        private void OnRowCheckedChanged(ApplicationRowViewModel row)
        {
            if (!_updatingChecks) UpdateTexts();
        }

        private void UpdateTexts()
        {
            var culture = CultureInfo.CurrentCulture;
            var checkedRows = _allRows.Where(x => x.IsChecked).ToList();

            SelectionText = checkedRows.Count == 0
                ? Strings.Status_NoneSelected
                : string.Format(culture, Strings.Status_Selected, checkedRows.Count, DisplayFormat.Size(checkedRows.Sum(x => x.Info.SizeBytes)));
            // Easy mode counts the programs of its list, so the total is the list that the user sees
            IReadOnlyList<ApplicationRowViewModel> counted = _easyMode ? _allRows.Where(x => PassesEasyMode(x.Info)).ToList() : _allRows;
            TotalText = string.Format(culture, Strings.Status_Total, counted.Count, DisplayFormat.Size(counted.Sum(x => x.Info.SizeBytes)));
            UninstallButtonText = checkedRows.Count == 0
                ? Strings.Details_UninstallSelected
                : string.Format(culture, Strings.Details_UninstallCount, checkedRows.Count);
            OnPropertyChanged(nameof(CheckedCount));
            OnPropertyChanged(nameof(UninstallTooltip));
            OnPropertyChanged(nameof(UninstallQuietlyTooltip));
            RaiseUninstallCommands();
            _exportCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(ExportTooltip));
            RaiseActionCommands();
        }
    }
}
