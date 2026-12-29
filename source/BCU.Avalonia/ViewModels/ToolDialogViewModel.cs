using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    public enum ToolDialogKind
    {
        None = 0,

        /// <summary>The confirmation, the wait and the result of Modify or of a run of MsiExec.</summary>
        Action,
        Properties,
        WindowPicker,
        Help,
        About
    }

    public enum ToolActionStep
    {
        Confirm = 0,
        Running,
        Done
    }

    /// <summary>A page of the properties dialog, shown as a chip. One page is active at a time.</summary>
    public sealed class PropertyPageViewModel : ObservableObject
    {
        private bool _isActive;

        public PropertyPageViewModel(PropertyPage page, string label, Action<PropertyPageViewModel> select)
        {
            Page = page;
            Label = label;
            SelectCommand = new RelayCommand(() => select(this));
        }

        public PropertyPage Page { get; }
        public string Label { get; }
        public ICommand SelectCommand { get; }

        public bool IsActive
        {
            get => _isActive;
            set
            {
                if (SetProperty(ref _isActive, value)) OnPropertyChanged(nameof(AccessibleName));
            }
        }

        /// <summary>The state is a part of the name, so that it does not depend on the color of the chip.</summary>
        public string AccessibleName => string.Format(CultureInfo.CurrentCulture,
            _isActive ? Strings.Properties_PageShown : Strings.Properties_PageNotShown, Label);
    }

    /// <summary>A window in the list of "uninstall by window".</summary>
    public sealed class WindowRowViewModel
    {
        public WindowRowViewModel(OpenWindowInfo info)
        {
            Info = info ?? throw new ArgumentNullException(nameof(info));
        }

        public OpenWindowInfo Info { get; }
        public string Title => Info.Title;
        public string File => Info.File;

        public string AccessibleName => string.Format(CultureInfo.CurrentCulture, Strings.Picker_RowName, Info.Title, Info.File);
    }

    /// <summary>A line of the help page: keys or a command, and what it does.</summary>
    public sealed record HelpRow(string Subject, string Text)
    {
        public string AccessibleName => Subject + ": " + Text;
    }

    /// <summary>The title of a group of lines of the help page. It is an item of the list that takes no focus.</summary>
    public sealed record HelpHeader(string Title);

    /// <summary>
    ///     The dialog of the commands that are not an uninstall: the confirmation of Modify and MsiExec, the
    ///     properties of an application, the list of windows, the help page and the about page. One dialog is
    ///     open at a time. A program starts only after the user confirmed the command line in the dialog.
    /// </summary>
    public sealed class ToolDialogViewModel : ObservableObject
    {
        private readonly IApplicationActions? _actions;
        private readonly IWindowPicker? _windowPicker;
        private readonly RelayCommand _startActionCommand;
        private readonly RelayCommand _cancelCommand;
        private readonly RelayCommand _closeCommand;
        private readonly RelayCommand _copyPropertiesCommand;
        private readonly RelayCommand _pickWindowCommand;
        private readonly RelayCommand _refreshWindowsCommand;
        private readonly RelayCommand _openManualCommand;

        private ToolDialogKind _kind;
        private ToolActionStep _actionStep;
        private ApplicationInfo? _application;
        private MsiMode? _msiMode;
        private bool _actionAllowed;
        private string _title = string.Empty;
        private string _actionIntro = string.Empty;
        private string _actionCommandLine = string.Empty;
        private string _actionProblem = string.Empty;
        private string _actionStatus = string.Empty;
        private string _actionStartText = string.Empty;
        private bool _machineChanged;
        private CancellationTokenSource? _cancellation;
        private int _propertiesVersion;
        private bool _isLoadingProperties;
        private IReadOnlyList<PropertyRow> _propertyRows = Array.Empty<PropertyRow>();
        private IReadOnlyList<WindowRowViewModel> _windows = Array.Empty<WindowRowViewModel>();
        private WindowRowViewModel? _selectedWindow;
        private string _message = string.Empty;

        public ToolDialogViewModel(IApplicationActions? actions, IWindowPicker? windowPicker)
        {
            _actions = actions;
            _windowPicker = windowPicker;

            _startActionCommand = new RelayCommand(() => _ = StartActionAsync(), () => CanStartAction);
            _cancelCommand = new RelayCommand(Cancel, () => IsOpen && !CanClose && !(IsActionRunning && _restoreService != null));
            _closeCommand = new RelayCommand(Close, () => CanClose);
            _copyPropertiesCommand = new RelayCommand(() => _ = CopyPropertiesAsync(), () => IsProperties && _propertyRows.Count > 0);
            _pickWindowCommand = new RelayCommand(PickWindow, () => IsWindowPicker && _selectedWindow != null);
            _refreshWindowsCommand = new RelayCommand(LoadWindows, () => IsWindowPicker);
            _openManualCommand = new RelayCommand(OpenManual, () => IsHelp && CanOpenManual);

            PropertyPages = new[]
            {
                new PropertyPageViewModel(PropertyPage.Overview, Strings.Properties_PageOverview, SelectPage),
                new PropertyPageViewModel(PropertyPage.UninstallerFile, Strings.Properties_PageFile, SelectPage),
                new PropertyPageViewModel(PropertyPage.Certificate, Strings.Properties_PageCertificate, SelectPage),
                new PropertyPageViewModel(PropertyPage.Registry, Strings.Properties_PageRegistry, SelectPage)
            };

            HelpItems = new object[]
            {
                new HelpHeader(Strings.Help_KeysTitle),
                new HelpRow("F1", Strings.Help_KeyHelp),
                new HelpRow("Alt+Enter", Strings.Help_KeyProperties),
                new HelpRow("F5", Strings.Help_KeyReload),
                new HelpRow("Ctrl+A", Strings.Help_KeySelectAll),
                new HelpRow("Ctrl+Shift+A", Strings.Help_KeySelectNone),
                new HelpRow("Ctrl+I", Strings.Help_KeyInvert),
                new HelpRow("Enter", Strings.Help_KeyEnter),
                new HelpRow("F6, Shift+F6", Strings.Help_KeyRegions),
                new HelpRow("Shift+F10", Strings.Help_KeyMenu),
                new HelpRow("Esc", Strings.Help_KeyEscape),
                new HelpHeader(Strings.Help_CommandsTitle),
                new HelpRow(Strings.Command_Uninstall, Strings.Help_Uninstall),
                new HelpRow(Strings.Command_ManualUninstall, Strings.Help_Manual),
                new HelpRow(Strings.Command_Modify, Strings.Help_Modify),
                new HelpRow(Strings.Command_Msi, Strings.Help_Msi),
                new HelpRow(Strings.Help_FindSubject, Strings.Help_Find),
                new HelpRow(Strings.Help_ScriptSubject, Strings.Help_Scripts),
                new HelpRow(Strings.Command_Properties, Strings.Help_Properties)
            };

            var assembly = typeof(ToolDialogViewModel).Assembly;
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                          ?? assembly.GetName().Version?.ToString() ?? string.Empty;
            // The part after the plus sign is the commit of the build
            var plus = version.IndexOf('+');
            AboutRows = new[]
            {
                new PropertyRow(Strings.About_Program, Strings.App_Title),
                new PropertyRow(Strings.About_Version, plus > 0 ? version.Substring(0, plus) : version),
                new PropertyRow(Strings.About_Runtime, ".NET " + Environment.Version.ToString(3)),
                new PropertyRow(Strings.About_Licence, Strings.About_LicenceText),
                new PropertyRow(Strings.About_Authors, Strings.About_AuthorsText)
            };
        }

        /// <summary>Raised when the dialog closes. The argument is true when a program ran that can change the list.</summary>
        public event Action<bool>? Closed;

        /// <summary>Raised when the dialog opens, closes or changes its step.</summary>
        public event Action? StateChanged;

        /// <summary>Raised when the user picked a window. The dialog is closed then.</summary>
        public event Action<OpenWindowInfo>? WindowPicked;

        /// <summary>Puts a text on the clipboard. The window sets it.</summary>
        public Func<string, Task>? CopyText { get; set; }

        public ICommand StartActionCommand => _startActionCommand;

        /// <summary>Closes a confirmation or the list of windows with no change, or stops the wait for a program that runs.</summary>
        public ICommand CancelCommand => _cancelCommand;

        public ICommand CloseCommand => _closeCommand;
        public ICommand CopyPropertiesCommand => _copyPropertiesCommand;
        public ICommand PickWindowCommand => _pickWindowCommand;
        public ICommand RefreshWindowsCommand => _refreshWindowsCommand;
        public ICommand OpenManualCommand => _openManualCommand;

        public ToolDialogKind Kind => _kind;
        public bool IsOpen => _kind != ToolDialogKind.None;
        public bool IsAction => _kind == ToolDialogKind.Action;
        public bool IsProperties => _kind == ToolDialogKind.Properties;
        public bool IsWindowPicker => _kind == ToolDialogKind.WindowPicker;
        public bool IsHelp => _kind == ToolDialogKind.Help;
        public bool IsAbout => _kind == ToolDialogKind.About;

        /// <summary>A dialog with a list takes the width and the height of the uninstall flow.</summary>
        public bool IsWide => IsProperties || IsWindowPicker || IsHelp;

        /// <summary>True while the dialog waits for a program that it started. The window does not close then.</summary>
        public bool IsBusy => IsAction && _actionStep == ToolActionStep.Running;

        public bool IsActionConfirm => IsAction && _actionStep == ToolActionStep.Confirm;
        public bool IsActionRunning => IsBusy;
        public bool IsActionDone => IsAction && _actionStep == ToolActionStep.Done;

        /// <summary>The close button shows. In the other states the cancel button shows.</summary>
        public bool CanClose => IsOpen && !IsActionConfirm && !IsActionRunning && !IsWindowPicker;

        public string CancelText => IsActionRunning ? Strings.Action_StopWaiting : Strings.Flow_Cancel;

        public string Title
        {
            get => _title;
            private set => SetProperty(ref _title, value);
        }

        /// <summary>A note of the dialog, for example why the manual did not open or that a text was copied.</summary>
        public string Message
        {
            get => _message;
            private set
            {
                if (SetProperty(ref _message, value)) OnPropertyChanged(nameof(HasMessage));
            }
        }

        public bool HasMessage => !string.IsNullOrEmpty(_message);

        private static readonly string[] StateProperties =
        {
            nameof(Kind), nameof(IsOpen), nameof(IsAction), nameof(IsProperties), nameof(IsWindowPicker), nameof(IsHelp),
            nameof(IsAbout), nameof(IsWide), nameof(IsBusy), nameof(IsActionConfirm), nameof(IsActionRunning), nameof(IsActionDone),
            nameof(CanClose), nameof(CancelText), nameof(CanStartAction), nameof(ShowsStartAction), nameof(CanOpenManual), nameof(ShowsOpenManual)
        };

        private void SetState(ToolDialogKind kind, ToolActionStep step = ToolActionStep.Confirm)
        {
            _kind = kind;
            _actionStep = step;
            foreach (var name in StateProperties) OnPropertyChanged(name);
            _startActionCommand.RaiseCanExecuteChanged();
            _cancelCommand.RaiseCanExecuteChanged();
            _closeCommand.RaiseCanExecuteChanged();
            _copyPropertiesCommand.RaiseCanExecuteChanged();
            _pickWindowCommand.RaiseCanExecuteChanged();
            _refreshWindowsCommand.RaiseCanExecuteChanged();
            _openManualCommand.RaiseCanExecuteChanged();
            StateChanged?.Invoke();
        }

        private void Begin(string title)
        {
            if (IsOpen) throw new InvalidOperationException("A dialog is already open.");

            _machineChanged = false;
            _restoreService = null;
            _application = null;
            _msiMode = null;
            Message = string.Empty;
            Title = title;
        }

        private IUninstallService? _restoreService;

        public void OpenRestorePoint(IUninstallService service)
        {
            Begin(Strings.Options_CreatePoint);
            _restoreService = service;
            var reason = service.GetUnavailableReason();
            ShowCheck(new ActionCheck(reason == null, string.Empty, reason ?? string.Empty),
                Strings.Options_CreatePoint, Strings.Options_CreatePoint);
        }

        // ---- Modify and MsiExec ----

        public string ActionIntro
        {
            get => _actionIntro;
            private set => SetProperty(ref _actionIntro, value);
        }

        /// <summary>The command line that starts when the user confirms. Empty when there is none to show.</summary>
        public string ActionCommandLine
        {
            get => _actionCommandLine;
            private set
            {
                if (SetProperty(ref _actionCommandLine, value)) OnPropertyChanged(nameof(HasActionCommandLine));
            }
        }

        public bool HasActionCommandLine => !string.IsNullOrEmpty(_actionCommandLine);

        /// <summary>Why the action cannot start. Empty when it can.</summary>
        public string ActionProblem
        {
            get => _actionProblem;
            private set
            {
                if (SetProperty(ref _actionProblem, value)) OnPropertyChanged(nameof(HasActionProblem));
            }
        }

        public bool HasActionProblem => !string.IsNullOrEmpty(_actionProblem);

        /// <summary>The state of the program while it runs, and its result afterwards.</summary>
        public string ActionStatus
        {
            get => _actionStatus;
            private set
            {
                if (SetProperty(ref _actionStatus, value)) OnPropertyChanged(nameof(HasActionStatus));
            }
        }

        public bool HasActionStatus => !string.IsNullOrEmpty(_actionStatus);

        /// <summary>The text of the button that starts the program.</summary>
        public string ActionStartText
        {
            get => _actionStartText;
            private set => SetProperty(ref _actionStartText, value);
        }

        public bool CanStartAction => IsActionConfirm && _actionAllowed;

        /// <summary>The start button shows in the confirmation, also when it is disabled: the problem text says why.</summary>
        public bool ShowsStartAction => IsActionConfirm;

        /// <summary>Shows the command line of the modify command of the application and asks before it starts.</summary>
        public void OpenModify(ApplicationInfo application)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            if (_actions == null) throw new InvalidOperationException("No application actions.");

            Begin(string.Format(CultureInfo.CurrentCulture, Strings.Modify_Title, application.Name));
            _application = application;
            ShowCheck(_actions.CheckModify(application), Strings.Modify_Intro, Strings.Modify_Start);
        }

        /// <summary>Shows the command line of MsiExec for the application and asks before it starts.</summary>
        public void OpenMsi(ApplicationInfo application, MsiMode mode)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            if (_actions == null) throw new InvalidOperationException("No application actions.");

            var (title, intro) = mode switch
            {
                MsiMode.InstallOrConfigure => (Strings.Msi_TitleInstall, Strings.Msi_IntroInstall),
                MsiMode.QuietUninstall => (Strings.Msi_TitleQuiet, Strings.Msi_IntroQuiet),
                _ => (Strings.Msi_TitleUninstall, Strings.Msi_IntroUninstall)
            };
            Begin(string.Format(CultureInfo.CurrentCulture, title, application.Name));
            _application = application;
            _msiMode = mode;
            ShowCheck(_actions.CheckMsi(application, mode), intro, Strings.Msi_Start);
        }

        private void ShowCheck(ActionCheck check, string intro, string startText)
        {
            _actionAllowed = check.Allowed;
            ActionIntro = intro;
            ActionCommandLine = check.CommandLine;
            ActionProblem = check.Problem;
            ActionStatus = string.Empty;
            ActionStartText = startText;
            SetState(ToolDialogKind.Action);
        }

        /// <summary>Starts the program of the confirmation and waits for its end.</summary>
        public async Task StartActionAsync()
        {
            if (!CanStartAction) return;
            if (_restoreService != null)
            {
                ActionStatus = Strings.Action_Running;
                SetState(ToolDialogKind.Action, ToolActionStep.Running);
                try { ActionStatus = await _restoreService.CreateRestorePointAsync(); }
                catch (Exception ex) { ActionStatus = Strings.Note_RestorePointFailed + " " + ex.Message; }
                SetState(ToolDialogKind.Action, ToolActionStep.Done);
                return;
            }
            if (_actions == null || _application == null) return;

            var application = _application;
            var mode = _msiMode;
            var cancellation = new CancellationTokenSource();
            _cancellation = cancellation;
            // The program can change or remove the application, so the list is read again afterwards
            _machineChanged = true;
            ActionStatus = Strings.Action_Running;
            SetState(ToolDialogKind.Action, ToolActionStep.Running);

            ActionResult result;
            try
            {
                result = mode.HasValue
                    ? await _actions.RunMsiAsync(application, mode.Value, cancellation.Token)
                    : await _actions.ModifyAsync(application, cancellation.Token);
            }
            catch (Exception ex)
            {
                result = new ActionResult(false, string.Format(CultureInfo.CurrentCulture, Strings.Action_NotStarted, ex.Message));
            }
            finally
            {
                if (ReferenceEquals(_cancellation, cancellation)) _cancellation = null;
                cancellation.Dispose();
            }

            ActionStatus = result.Message;
            SetState(ToolDialogKind.Action, ToolActionStep.Done);
        }

        // ---- Properties ----

        public IReadOnlyList<PropertyPageViewModel> PropertyPages { get; }

        public IReadOnlyList<PropertyRow> PropertyRows
        {
            get => _propertyRows;
            private set
            {
                if (!SetProperty(ref _propertyRows, value)) return;
                OnPropertyChanged(nameof(HasNoPropertyRows));
                _copyPropertiesCommand.RaiseCanExecuteChanged();
            }
        }

        public bool IsLoadingProperties
        {
            get => _isLoadingProperties;
            private set
            {
                if (SetProperty(ref _isLoadingProperties, value)) OnPropertyChanged(nameof(HasNoPropertyRows));
            }
        }

        public bool HasNoPropertyRows => !_isLoadingProperties && _propertyRows.Count == 0;

        /// <summary>Shows the properties of the application, with the overview page first.</summary>
        public Task OpenPropertiesAsync(ApplicationInfo application)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            if (_actions == null) throw new InvalidOperationException("No application actions.");

            Begin(string.Format(CultureInfo.CurrentCulture, Strings.Properties_Title, application.Name));
            _application = application;
            foreach (var page in PropertyPages) page.IsActive = page.Page == PropertyPage.Overview;
            PropertyRows = Array.Empty<PropertyRow>();
            SetState(ToolDialogKind.Properties);
            return LoadPageAsync(PropertyPage.Overview);
        }

        private void SelectPage(PropertyPageViewModel page)
        {
            if (!IsProperties || page.IsActive) return;

            foreach (var other in PropertyPages) other.IsActive = ReferenceEquals(other, page);
            _ = LoadPageAsync(page.Page);
        }

        /// <summary>Shows a page of the properties. A page that is slow does not replace a page that was asked for later.</summary>
        public async Task LoadPageAsync(PropertyPage page)
        {
            if (!IsProperties || _actions == null || _application == null) return;

            foreach (var other in PropertyPages) other.IsActive = other.Page == page;
            var version = ++_propertiesVersion;
            Message = string.Empty;
            PropertyRows = Array.Empty<PropertyRow>();
            IsLoadingProperties = true;

            IReadOnlyList<PropertyRow> rows;
            try
            {
                rows = await _actions.GetPropertiesAsync(_application, page, CancellationToken.None);
            }
            catch (Exception ex)
            {
                rows = new[] { new PropertyRow(Strings.Properties_Error, ex.Message) };
            }

            if (version != _propertiesVersion || !IsProperties) return;
            IsLoadingProperties = false;
            PropertyRows = rows;
        }

        /// <summary>The rows of the page as text: one line for each row, the name and the value with a tab between.</summary>
        public string PropertiesText()
        {
            var text = new StringBuilder();
            foreach (var row in _propertyRows)
                text.Append(row.Name).Append('\t').Append(row.Value).AppendLine();
            return text.ToString();
        }

        public async Task CopyPropertiesAsync()
        {
            if (!IsProperties || _propertyRows.Count == 0 || CopyText == null) return;

            try
            {
                await CopyText(PropertiesText());
                Message = string.Format(CultureInfo.CurrentCulture, Strings.Properties_Copied, _propertyRows.Count);
            }
            catch (Exception ex)
            {
                Message = string.Format(CultureInfo.CurrentCulture, Strings.Copy_Failed, ex.Message);
            }
        }

        // ---- Uninstall by window ----

        public IReadOnlyList<WindowRowViewModel> Windows
        {
            get => _windows;
            private set
            {
                if (SetProperty(ref _windows, value)) OnPropertyChanged(nameof(HasNoWindows));
            }
        }

        public bool HasNoWindows => _windows.Count == 0;

        public WindowRowViewModel? SelectedWindow
        {
            get => _selectedWindow;
            set
            {
                if (SetProperty(ref _selectedWindow, value)) _pickWindowCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>Lists the windows of the programs that run. The user picks one, and nothing changes before that.</summary>
        public void OpenWindowPicker()
        {
            if (_windowPicker == null) throw new InvalidOperationException("No window list.");

            Begin(Strings.Picker_Title);
            SetState(ToolDialogKind.WindowPicker);
            LoadWindows();
        }

        private void LoadWindows()
        {
            if (!IsWindowPicker || _windowPicker == null) return;

            SelectedWindow = null;
            try
            {
                Windows = _windowPicker.ListWindows().Select(x => new WindowRowViewModel(x)).ToList();
                Message = string.Empty;
            }
            catch (Exception ex)
            {
                Windows = Array.Empty<WindowRowViewModel>();
                Message = string.Format(CultureInfo.CurrentCulture, Strings.Picker_Failed, ex.Message);
            }
        }

        private void PickWindow()
        {
            var picked = _selectedWindow;
            if (!IsWindowPicker || picked == null) return;

            Close();
            WindowPicked?.Invoke(picked.Info);
        }

        // ---- Help and About ----

        /// <summary>The lines of the help page in display order: a <see cref="HelpHeader" /> and its <see cref="HelpRow" /> lines.</summary>
        public IReadOnlyList<object> HelpItems { get; }
        public IReadOnlyList<PropertyRow> AboutRows { get; }

        public bool CanOpenManual => _actions != null && _actions.CanOpenManual;

        /// <summary>The button for the manual shows on the help page when the manual is installed.</summary>
        public bool ShowsOpenManual => IsHelp && CanOpenManual;

        public void OpenHelp()
        {
            Begin(Strings.Help_Title);
            SetState(ToolDialogKind.Help);
        }

        public void OpenAbout()
        {
            Begin(Strings.About_Title);
            SetState(ToolDialogKind.About);
        }

        private void OpenManual()
        {
            if (_actions == null) return;

            string? problem;
            try
            {
                problem = _actions.OpenManual();
            }
            catch (Exception ex)
            {
                problem = ex.Message;
            }
            Message = problem == null
                ? Strings.Help_ManualOpened
                : string.Format(CultureInfo.CurrentCulture, Strings.Help_ManualFailed, problem);
        }

        // ---- Close ----

        /// <summary>See <see cref="CancelCommand" />.</summary>
        public void Cancel()
        {
            if (IsActionRunning) _cancellation?.Cancel();
            else if (IsOpen && !CanClose) CloseCore();
        }

        /// <summary>Closes the dialog. It does nothing while the dialog waits for a program.</summary>
        public void Close()
        {
            if (!IsOpen || IsBusy) return;
            CloseCore();
        }

        private void CloseCore()
        {
            var changed = _machineChanged;
            _machineChanged = false;
            _restoreService = null;
            _application = null;
            _msiMode = null;
            _propertiesVersion++;
            IsLoadingProperties = false;
            PropertyRows = Array.Empty<PropertyRow>();
            Windows = Array.Empty<WindowRowViewModel>();
            SelectedWindow = null;
            Message = string.Empty;
            SetState(ToolDialogKind.None);
            Closed?.Invoke(changed);
        }
    }
}
