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
    /// <summary>
    ///     The commands that need engine code besides the uninstall: modify, MsiExec, properties, the uninstall
    ///     by hand, the lookup of an application by window, folder or file, the scripts, help and about.
    /// </summary>
    public sealed partial class MainWindowViewModel
    {
        private IApplicationActions? _actions;
        private IWindowPicker? _windowPicker;
        private bool _isLookingUp;
        private CancellationTokenSource? _lookupCancellation;
        private RelayCommand _cancelLookupCommand = null!;
        private RelayCommand _modifyCommand = null!;
        private RelayCommand _propertiesCommand = null!;
        private RelayCommand _manualUninstallCommand = null!;
        private RelayCommand _msiInstallCommand = null!;
        private RelayCommand _msiUninstallCommand = null!;
        private RelayCommand _msiQuietUninstallCommand = null!;
        private RelayCommand _findByWindowCommand = null!;
        private RelayCommand _findByFolderCommand = null!;
        private RelayCommand _findByFileCommand = null!;
        private RelayCommand _exportBatchScriptCommand = null!;
        private RelayCommand _exportStoreScriptCommand = null!;
        private RelayCommand _helpCommand = null!;
        private RelayCommand _aboutCommand = null!;
        private RelayCommand[] _actionCommands = Array.Empty<RelayCommand>();

        private void InitializeActions(IApplicationActions? actions, IWindowPicker? windowPicker)
        {
            _actions = actions;
            _windowPicker = windowPicker;
            Dialog = new ToolDialogViewModel(actions, windowPicker);
            Dialog.StateChanged += OnDialogStateChanged;
            Dialog.Closed += OnFlowClosed;
            Dialog.WindowPicked += window => _ = FindAndOpenAsync(new[] { window.File });

            _modifyCommand = new RelayCommand(() => Dialog.OpenModify(_current!.Info), () => CanModify);
            _propertiesCommand = new RelayCommand(() => _ = Dialog.OpenPropertiesAsync(_current!.Info),
                () => !_easyMode && _actions != null && _current != null && CanUseTools);
            _manualUninstallCommand = new RelayCommand(() => _ = Flow.OpenManualAsync(ActionTargets()), () => CanUninstallManually);
            _msiInstallCommand = new RelayCommand(() => Dialog.OpenMsi(_current!.Info, MsiMode.InstallOrConfigure), () => CanUseMsi);
            _msiUninstallCommand = new RelayCommand(() => Dialog.OpenMsi(_current!.Info, MsiMode.Uninstall), () => CanUseMsi);
            _msiQuietUninstallCommand = new RelayCommand(() => Dialog.OpenMsi(_current!.Info, MsiMode.QuietUninstall), () => CanUseMsi);
            _findByWindowCommand = new RelayCommand(() => Dialog.OpenWindowPicker(), () => CanFind && _windowPicker != null);
            _findByFolderCommand = new RelayCommand(() => _ = FindByFolderAsync(), () => CanFind);
            _findByFileCommand = new RelayCommand(() => _ = FindByFileAsync(), () => CanFind);
            _exportBatchScriptCommand = new RelayCommand(() => _ = ExportScriptAsync(ScriptKind.BatchUninstall),
                () => _actions != null && CanUseTools && ActionTargets().Count > 0);
            _exportStoreScriptCommand = new RelayCommand(() => _ = ExportScriptAsync(ScriptKind.StoreAppRemove),
                () => _actions != null && CanUseTools && ActionTargets().Any(x => x.Certificate == CertificateState.StoreApp));
            _cancelLookupCommand = new RelayCommand(CancelLookup, () => _isLookingUp);
            _helpCommand = new RelayCommand(() => Dialog.OpenHelp(), () => !_easyMode && !IsOverlayOpen && !_isLookingUp);
            _aboutCommand = new RelayCommand(() => Dialog.OpenAbout(), () => !IsOverlayOpen && !_isLookingUp);
            _actionCommands = new[]
            {
                _modifyCommand, _propertiesCommand, _manualUninstallCommand, _msiInstallCommand, _msiUninstallCommand,
                _msiQuietUninstallCommand, _findByWindowCommand, _findByFolderCommand, _findByFileCommand,
                _exportBatchScriptCommand, _exportStoreScriptCommand, _helpCommand, _aboutCommand, _cancelLookupCommand
            };
        }

        /// <summary>The dialog of Modify, MsiExec, the properties, the list of windows, help and about.</summary>
        public ToolDialogViewModel Dialog { get; private set; } = null!;

        /// <summary>True while the uninstall flow or a dialog covers the window. The content behind it is disabled.</summary>
        public bool IsOverlayOpen => Flow.IsOpen || Dialog.IsOpen || IsDialogOpen;

        /// <summary>
        ///     Asks the user for the file of a script. It returns null when the user cancels. The window sets it.
        /// </summary>
        /// <remarks>The second argument is the count of the commands that the script will have.</remarks>
        public Func<ScriptKind, int, Task<string?>>? PickScriptFile { get; set; }

        /// <summary>Asks the user for folders. It returns an empty list when the user cancels. The window sets it.</summary>
        public Func<Task<IReadOnlyList<string>>>? PickFolders { get; set; }

        /// <summary>Asks the user for a program file. It returns null when the user cancels. The window sets it.</summary>
        public Func<Task<string?>>? PickProgramFile { get; set; }

        /// <summary>Shows the command that changes or repairs the current application and asks before it starts.</summary>
        public ICommand ModifyCommand => _modifyCommand;

        /// <summary>Shows every property of the current application, its uninstaller file, its certificate and its registry values.</summary>
        public ICommand PropertiesCommand => _propertiesCommand;

        /// <summary>
        ///     Looks for the files, folders and registry items of the checked applications, or of the current one
        ///     when none is checked, and lists them. No uninstaller runs. Nothing is deleted before the user
        ///     confirms the list.
        /// </summary>
        public ICommand ManualUninstallCommand => _manualUninstallCommand;

        public ICommand MsiInstallCommand => _msiInstallCommand;
        public ICommand MsiUninstallCommand => _msiUninstallCommand;
        public ICommand MsiQuietUninstallCommand => _msiQuietUninstallCommand;

        /// <summary>Lists the windows of the programs that run. The application of the picked window goes to the uninstall confirmation.</summary>
        public ICommand FindByWindowCommand => _findByWindowCommand;

        public ICommand FindByFolderCommand => _findByFolderCommand;
        public ICommand FindByFileCommand => _findByFileCommand;

        /// <summary>Stops the search for an application by window, folder or file. Nothing was changed by it.</summary>
        public ICommand CancelLookupCommand => _cancelLookupCommand;

        /// <summary>True while the search for an application by window, folder or file runs.</summary>
        public bool IsLookingUp => _isLookingUp;

        /// <summary>
        ///     Ends the wait for the search for an application. The other commands work again at once, and the
        ///     result of the search is dropped.
        /// </summary>
        public void CancelLookup()
        {
            _lookupCancellation?.Cancel();
        }

        /// <summary>Writes a batch file with the uninstall command of each target application. It runs nothing.</summary>
        public ICommand ExportBatchScriptCommand => _exportBatchScriptCommand;

        /// <summary>Writes a PowerShell file with one remove command for each target Store app. It runs nothing.</summary>
        public ICommand ExportStoreScriptCommand => _exportStoreScriptCommand;

        public ICommand HelpCommand => _helpCommand;
        public ICommand AboutCommand => _aboutCommand;

        private bool CanUseTools => !IsLoading && !IsOverlayOpen && !_isLookingUp;

        public bool CanModify => _actions != null && _current != null && CanUseTools && !string.IsNullOrEmpty(_current.Info.ModifyCommand);

        public bool CanUseMsi => _actions != null && _current != null && CanUseTools && !string.IsNullOrEmpty(_current.Info.ProductCode);

        private bool CanUninstallManually => _uninstallService != null && CanUseTools && ActionTargets().Count > 0;

        /// <summary>A found application goes to the uninstall confirmation, so a lookup needs the uninstall service.</summary>
        private bool CanFind => _actions != null && _uninstallService != null && CanUseTools;

        /// <summary>
        ///     The applications of a command for more than one application: the checked ones in the order of
        ///     their names, also one that a filter hides, or the current one when none is checked.
        /// </summary>
        public IReadOnlyList<ApplicationInfo> ActionTargets()
        {
            var checkedRows = _allRows.Where(x => x.IsChecked)
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(x => x.Info)
                .ToList();
            if (checkedRows.Count > 0) return checkedRows;
            return _current != null ? new[] { _current.Info } : Array.Empty<ApplicationInfo>();
        }

        private void OnDialogStateChanged()
        {
            _reloadCommand.RaiseCanExecuteChanged();
            RaiseUninstallCommands();
            RaiseToolCommands();
        }

        private void RaiseActionCommands()
        {
            foreach (var command in _actionCommands) command.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(IsOverlayOpen));
            OnPropertyChanged(nameof(IsMainEnabled));
            RaiseListDialogCommands();
            OnPropertyChanged(nameof(CanModify));
            OnPropertyChanged(nameof(CanUseMsi));
            RaiseHunterCommands();
        }

        private void SetLookingUp(bool value)
        {
            _isLookingUp = value;
            OnPropertyChanged(nameof(IsLookingUp));
            // No reload, uninstall or dialog starts while the search runs, so its result finds the window as it left it
            _reloadCommand.RaiseCanExecuteChanged();
            RaiseUninstallCommands();
            RaiseToolCommands();
            RaiseHunterCommands();
        }

        public async Task FindByFolderAsync()
        {
            if (!CanFind || PickFolders == null) return;

            IReadOnlyList<string> folders;
            try
            {
                folders = await PickFolders();
            }
            catch (Exception ex)
            {
                StatusText = string.Format(CultureInfo.CurrentCulture, Strings.Lookup_Failed, ex.Message);
                return;
            }
            if (folders == null || folders.Count == 0) return;

            await FindAndOpenAsync(folders);
        }

        public async Task FindByFileAsync()
        {
            if (!CanFind || PickProgramFile == null) return;

            string? file;
            try
            {
                file = await PickProgramFile();
            }
            catch (Exception ex)
            {
                StatusText = string.Format(CultureInfo.CurrentCulture, Strings.Lookup_Failed, ex.Message);
                return;
            }
            if (string.IsNullOrWhiteSpace(file)) return;

            await FindAndOpenAsync(new[] { file });
        }

        /// <summary>
        ///     Finds the applications of the paths and opens the uninstall confirmation for them. The
        ///     confirmation lists each application, and nothing is uninstalled before the user confirms there.
        /// </summary>
        public async Task FindAndOpenAsync(IReadOnlyList<string> paths)
        {
            if (!CanFind || paths == null || paths.Count == 0) return;

            var culture = CultureInfo.CurrentCulture;
            var cancellation = new CancellationTokenSource();
            _lookupCancellation = cancellation;
            SetLookingUp(true);
            StatusText = Strings.Lookup_Searching;
            LookupResult result;
            try
            {
                // A service that does not end at a cancel must not keep the window, so the wait ends here too
                result = await _actions!.FindApplicationsAsync(paths, cancellation.Token).WaitAsync(cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                StatusText = Strings.Lookup_Cancelled;
                return;
            }
            catch (Exception ex)
            {
                StatusText = string.Format(culture, Strings.Lookup_Failed, ex.Message);
                return;
            }
            finally
            {
                if (ReferenceEquals(_lookupCancellation, cancellation)) _lookupCancellation = null;
                cancellation.Dispose();
                SetLookingUp(false);
            }

            var notes = string.Join(" ", result.Notes);
            if (result.Applications.Count == 0)
            {
                StatusText = string.IsNullOrEmpty(notes) ? Strings.Lookup_None : notes;
                return;
            }
            // A scan or a dialog that started in the meantime keeps the window. The result is not used, and the
            // status line must not say that the search still runs.
            if (!CanFind)
            {
                StatusText = Strings.Lookup_Dropped;
                return;
            }

            // An application of the list is shown with the values of its row
            var applications = result.Applications
                .Select(x => _allRows.FirstOrDefault(row => string.Equals(row.Info.Id, x.Id, StringComparison.Ordinal))?.Info ?? x)
                .ToList();
            var found = string.Format(culture, Strings.Lookup_Found, applications.Count);
            StatusText = string.IsNullOrEmpty(notes) ? found : found + " " + notes;
            Flow.Open(applications, false);
        }

        public async Task ExportScriptAsync(ScriptKind kind)
        {
            if (_actions == null || !CanUseTools || PickScriptFile == null) return;

            var applications = ActionTargets();
            if (applications.Count == 0) return;

            var culture = CultureInfo.CurrentCulture;

            // The check comes before the question for a file: a script with no command is not offered
            ScriptCheck check;
            try
            {
                check = _actions.CheckScript(applications, kind);
            }
            catch (Exception ex)
            {
                StatusText = string.Format(culture, Strings.Export_Failed, ex.Message);
                return;
            }
            if (!check.Possible)
            {
                StatusText = string.Format(culture, Strings.Export_Failed, check.Problem);
                return;
            }

            // What the script will have and that it is only written, before the save dialog opens
            StatusText = string.Format(culture,
                kind == ScriptKind.StoreAppRemove ? Strings.Script_AboutStore : Strings.Script_AboutBatch, check.Count);

            string? file;
            try
            {
                file = await PickScriptFile(kind, check.Count);
            }
            catch (Exception ex)
            {
                StatusText = string.Format(culture, Strings.Export_Failed, ex.Message);
                return;
            }
            if (string.IsNullOrWhiteSpace(file))
            {
                StatusText = Strings.Script_Cancelled;
                return;
            }

            ExportResult result;
            try
            {
                result = _actions.ExportScript(applications, file, kind);
            }
            catch (Exception ex)
            {
                result = new ExportResult(false, 0, ex.Message);
            }

            var text = result.Success
                ? string.Format(culture, Strings.Script_Done, result.Count, file)
                : string.Format(culture, Strings.Export_Failed, result.Message);
            StatusText = result.Success && !string.IsNullOrEmpty(result.Message) ? text + " " + result.Message : text;
        }
    }
}
