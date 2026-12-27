using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>One entry of the type box of the startup manager. A null kind shows every entry.</summary>
    public sealed record StartupTypeOption(StartupKind? Kind, string Label)
    {
        public override string ToString() => Label;
    }

    /// <summary>One startup entry in the list of the startup manager.</summary>
    public sealed class StartupRowViewModel : ObservableObject
    {
        private StartupItem _item;

        internal StartupRowViewModel(StartupItem item)
        {
            _item = item ?? throw new ArgumentNullException(nameof(item));
        }

        public StartupItem Item => _item;
        public string Id => _item.Id;
        public string Name => _item.Name;
        public StartupKind Kind => _item.Kind;
        public string Command => _item.Command;
        public string Location => _item.Location;
        public bool IsDisabled => _item.IsDisabled;
        public bool CanChange => _item.CanChange;
        public bool CanDelete => _item.CanDelete;
        public bool CanOpenLocation => _item.CanOpenLocation;
        public bool CanOpenFolder => _item.CanOpenFolder;

        public string TypeText => TypeName(_item.Kind);

        /// <summary>The state as a word. The look of the row never carries the state alone.</summary>
        public string StateText => _item.IsDisabled ? Strings.Startup_StateDisabled : Strings.Startup_StateEnabled;

        public string AccessibleName => string.Format(CultureInfo.CurrentCulture, Strings.Startup_RowName, Name, TypeText, StateText, Command);

        internal static string TypeName(StartupKind kind)
        {
            return kind switch
            {
                StartupKind.Task => Strings.Startup_TypeTask,
                StartupKind.BrowserHelper => Strings.Startup_TypeBrowser,
                StartupKind.Service => Strings.Startup_TypeService,
                _ => Strings.Startup_TypeStartup
            };
        }

        internal void SetDisabled(bool disabled)
        {
            if (_item.IsDisabled == disabled) return;
            _item = _item with { IsDisabled = disabled };
            OnPropertyChanged(nameof(IsDisabled));
            OnPropertyChanged(nameof(StateText));
            OnPropertyChanged(nameof(AccessibleName));
        }
    }

    /// <summary>
    ///     The startup manager: the startup entries of the computer, a search, a type filter, and the actions on
    ///     the selected entry: enable or disable, delete after a confirmation, and show where it is stored. The
    ///     entries of a Windows service are listed and nothing more. All access to the computer goes through
    ///     <see cref="IStartupSystem" />.
    /// </summary>
    public sealed class StartupManagerViewModel : DialogViewModel
    {
        private readonly IStartupSystem _system;
        private readonly Action _closed;
        private readonly RelayCommand _toggleCommand;
        private readonly RelayCommand _deleteCommand;
        private readonly RelayCommand _confirmDeleteCommand;
        private readonly RelayCommand _cancelDeleteCommand;
        private readonly RelayCommand _openLocationCommand;
        private readonly RelayCommand _openFolderCommand;
        private readonly RelayCommand _reloadCommand;
        private readonly RelayCommand _closeCommand;

        private List<StartupRowViewModel> _all = new();
        private IReadOnlyList<StartupRowViewModel> _rows = Array.Empty<StartupRowViewModel>();
        private StartupRowViewModel? _selected;
        private StartupRowViewModel? _pendingDelete;
        private StartupTypeOption _type;
        private string _searchText = string.Empty;
        private string _statusText = string.Empty;
        private bool _hasProblem;
        private bool _isLoading;
        private bool _loadFailed;
        private bool _isClosed;
        private int _loadVersion;

        public StartupManagerViewModel(IStartupSystem system, Action? closed = null)
        {
            _system = system ?? throw new ArgumentNullException(nameof(system));
            _closed = closed ?? (() => { });

            TypeOptions = new[]
            {
                new StartupTypeOption(null, Strings.Startup_TypeAll),
                new StartupTypeOption(StartupKind.Startup, Strings.Startup_TypeStartup),
                new StartupTypeOption(StartupKind.Task, Strings.Startup_TypeTask),
                new StartupTypeOption(StartupKind.BrowserHelper, Strings.Startup_TypeBrowser),
                new StartupTypeOption(StartupKind.Service, Strings.Startup_TypeService)
            };
            _type = TypeOptions[0];

            _toggleCommand = new RelayCommand(Toggle, () => !IsBusy && _selected is { CanChange: true });
            _deleteCommand = new RelayCommand(RequestDelete, () => !IsBusy && _selected is { CanDelete: true });
            _confirmDeleteCommand = new RelayCommand(ConfirmDelete, () => IsConfirmingDelete);
            _cancelDeleteCommand = new RelayCommand(CancelDelete, () => IsConfirmingDelete);
            _openLocationCommand = new RelayCommand(OpenLocation, () => !IsBusy && _selected is { CanOpenLocation: true });
            _openFolderCommand = new RelayCommand(OpenFolder, () => !IsBusy && _selected is { CanOpenFolder: true });
            _reloadCommand = new RelayCommand(() => _ = LoadAsync(), () => !IsLoading && !IsConfirmingDelete);
            _closeCommand = new RelayCommand(Close);
        }

        public IReadOnlyList<StartupTypeOption> TypeOptions { get; }

        /// <summary>The read that is running or that ran last. A test awaits it.</summary>
        public Task LoadTask { get; private set; } = Task.CompletedTask;

        /// <summary>The rows that the search and the type allow, ordered by name.</summary>
        public IReadOnlyList<StartupRowViewModel> Rows => _rows;

        public StartupTypeOption SelectedType
        {
            get => _type;
            set
            {
                if (value != null && SetProperty(ref _type, value)) ApplyFilter();
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value ?? string.Empty)) ApplyFilter();
            }
        }

        public StartupRowViewModel? SelectedRow
        {
            get => _selected;
            set
            {
                if (!SetProperty(ref _selected, value)) return;
                RaiseSelectionState();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (!SetProperty(ref _isLoading, value)) return;
                OnPropertyChanged(nameof(IsBusy));
                OnPropertyChanged(nameof(EmptyText));
                OnPropertyChanged(nameof(HasEmptyText));
                RaiseSelectionState();
            }
        }

        /// <summary>True while the list is read or the delete waits for the answer. The actions on an entry are off then.</summary>
        public bool IsBusy => _isLoading || IsConfirmingDelete;

        public bool IsConfirmingDelete => _pendingDelete != null;

        /// <summary>The text of the live region: the count of the entries, or the result of the last action.</summary>
        public string StatusText
        {
            get => _statusText;
            private set => SetProperty(ref _statusText, value);
        }

        /// <summary>True when <see cref="StatusText" /> reports a failure. The bar shows an icon too.</summary>
        public bool HasProblem
        {
            get => _hasProblem;
            private set => SetProperty(ref _hasProblem, value);
        }

        /// <summary>The text that stands in the place of an empty list, or an empty text.</summary>
        public string EmptyText
        {
            get
            {
                if (_isLoading) return Strings.Startup_Loading;
                if (_rows.Count > 0 || _loadFailed) return string.Empty;
                return _all.Count == 0 ? Strings.Startup_Empty : Strings.Startup_NoMatch;
            }
        }

        public bool HasEmptyText => EmptyText.Length > 0;

        /// <summary>The name of the toggle button: the action on the selected entry.</summary>
        public string ToggleText => _selected is { IsDisabled: true } ? Strings.Startup_Enable : Strings.Startup_Disable;

        /// <summary>The note under the actions when the selected entry is a service that the window does not change.</summary>
        public string ActionNote => _selected is { CanChange: false } ? Strings.Startup_ServiceReadOnly : string.Empty;

        public bool HasActionNote => ActionNote.Length > 0;

        /// <summary>The text of the confirmation of the delete: it names the entry and says that no undo exists.</summary>
        public string ConfirmText => _pendingDelete == null
            ? string.Empty
            : string.Format(CultureInfo.CurrentCulture, Strings.Startup_ConfirmBody, _pendingDelete.Name, _pendingDelete.Location);

        public ICommand ToggleCommand => _toggleCommand;
        public ICommand DeleteCommand => _deleteCommand;
        public ICommand ConfirmDeleteCommand => _confirmDeleteCommand;
        public ICommand CancelDeleteCommand => _cancelDeleteCommand;
        public ICommand OpenLocationCommand => _openLocationCommand;
        public ICommand OpenFolderCommand => _openFolderCommand;
        public ICommand ReloadCommand => _reloadCommand;
        public ICommand CloseCommand => _closeCommand;

        /// <summary>Escape: it ends the question of the delete first, and closes the dialog when no question is open.</summary>
        public override ICommand CancelCommand => _closeCommand;

        /// <summary>Raised when the focus should return to the list, after the delete question ended or an entry went away.</summary>
        public event Action? ListFocusRequested;

        /// <summary>Raised when the question of the delete opened, so the view can move the focus to the button that changes nothing.</summary>
        public event Action? ConfirmOpened;

        /// <summary>Raised when the user ended the question without a delete, so the view can return the focus to the delete button.</summary>
        public event Action? ConfirmCancelled;

        public Task LoadAsync()
        {
            var version = ++_loadVersion;
            IsLoading = true;
            _loadFailed = false;
            _reloadCommand.RaiseCanExecuteChanged();
            LoadTask = LoadCoreAsync(version);
            return LoadTask;
        }

        private async Task LoadCoreAsync(int version)
        {
            IReadOnlyList<StartupItem>? items = null;
            string? failure = null;
            try
            {
                items = await Task.Run(() => _system.Load()).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                failure = ex.Message;
            }

            // A newer read or a closed dialog made this answer stale
            if (version != _loadVersion || _isClosed) return;

            var keep = _selected?.Name;
            var keepKind = _selected?.Kind;
            if (items != null)
            {
                _all = items.Select(x => new StartupRowViewModel(x)).ToList();
                _loadFailed = false;
            }
            else
            {
                _all = new List<StartupRowViewModel>();
                _loadFailed = true;
            }

            IsLoading = false;
            ApplyFilter(keep, keepKind);
            _reloadCommand.RaiseCanExecuteChanged();
            if (failure != null) Report(string.Format(CultureInfo.CurrentCulture, Strings.Startup_LoadFailed, failure), true);
        }

        private void ApplyFilter(string? keepName = null, StartupKind? keepKind = null)
        {
            var wasSelected = keepName == null ? _selected : null;
            var query = _all.AsEnumerable();
            if (_type.Kind is { } kind) query = query.Where(x => x.Kind == kind);

            var text = _searchText.Trim();
            if (text.Length > 0)
            {
                query = query.Where(x => Contains(x.Name, text) || Contains(x.Command, text) || Contains(x.Location, text)
                                         || Contains(x.TypeText, text));
            }

            _rows = query.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
            OnPropertyChanged(nameof(Rows));

            // The selection stays on the same entry when the entry is still in the list
            var next = wasSelected != null && _rows.Contains(wasSelected)
                ? wasSelected
                : keepName != null ? _rows.FirstOrDefault(x => x.Name == keepName && x.Kind == keepKind) : null;
            SelectedRow = next;
            OnPropertyChanged(nameof(EmptyText));
            OnPropertyChanged(nameof(HasEmptyText));

            if (!_loadFailed && !_isLoading) Report(string.Format(CultureInfo.CurrentCulture, Strings.Startup_Count, _rows.Count, _all.Count), false);
        }

        private static bool Contains(string? value, string text)
        {
            return value != null && value.Contains(text, StringComparison.CurrentCultureIgnoreCase);
        }

        private void Report(string text, bool problem)
        {
            HasProblem = problem;
            StatusText = text;
        }

        private void RaiseSelectionState()
        {
            OnPropertyChanged(nameof(ToggleText));
            OnPropertyChanged(nameof(ActionNote));
            OnPropertyChanged(nameof(HasActionNote));
            _toggleCommand.RaiseCanExecuteChanged();
            _deleteCommand.RaiseCanExecuteChanged();
            _openLocationCommand.RaiseCanExecuteChanged();
            _openFolderCommand.RaiseCanExecuteChanged();
            _reloadCommand.RaiseCanExecuteChanged();
        }

        private void Toggle()
        {
            if (_selected is not { CanChange: true } row) return;

            var enable = row.IsDisabled;
            var problem = _system.SetEnabled(row.Id, enable);
            if (problem != null)
            {
                Report(string.Format(CultureInfo.CurrentCulture, Strings.Startup_ChangeFailed, row.Name, problem), true);
                return;
            }

            row.SetDisabled(!enable);
            RaiseSelectionState();
            Report(string.Format(CultureInfo.CurrentCulture, enable ? Strings.Startup_StatusEnabled : Strings.Startup_StatusDisabled, row.Name), false);
        }

        private void RequestDelete()
        {
            if (_selected is not { CanDelete: true } row) return;

            _pendingDelete = row;
            RaiseConfirmState();
            ConfirmOpened?.Invoke();
        }

        private void CancelDelete()
        {
            if (_pendingDelete == null) return;

            _pendingDelete = null;
            RaiseConfirmState();
            ConfirmCancelled?.Invoke();
        }

        private void ConfirmDelete()
        {
            var row = _pendingDelete;
            if (row == null) return;

            _pendingDelete = null;
            RaiseConfirmState();

            var problem = _system.Delete(row.Id);
            if (problem != null)
            {
                Report(string.Format(CultureInfo.CurrentCulture, Strings.Startup_DeleteFailed, row.Name, problem), true);
                ListFocusRequested?.Invoke();
                return;
            }

            // The next entry takes the selection, so the keyboard user stays in the list
            var index = _rows.ToList().IndexOf(row);
            _all.Remove(row);
            ApplyFilter();
            if (_rows.Count > 0) SelectedRow = _rows[Math.Min(Math.Max(index, 0), _rows.Count - 1)];
            Report(string.Format(CultureInfo.CurrentCulture, Strings.Startup_StatusDeleted, row.Name), false);
            ListFocusRequested?.Invoke();
        }

        private void RaiseConfirmState()
        {
            OnPropertyChanged(nameof(IsConfirmingDelete));
            OnPropertyChanged(nameof(IsBusy));
            OnPropertyChanged(nameof(ConfirmText));
            RaiseSelectionState();
            _confirmDeleteCommand.RaiseCanExecuteChanged();
            _cancelDeleteCommand.RaiseCanExecuteChanged();
        }

        private void OpenLocation()
        {
            if (_selected is not { CanOpenLocation: true } row) return;
            ReportOpen(row, _system.OpenLocation(row.Id));
        }

        private void OpenFolder()
        {
            if (_selected is not { CanOpenFolder: true } row) return;
            ReportOpen(row, _system.OpenFolder(row.Id));
        }

        private void ReportOpen(StartupRowViewModel row, string? problem)
        {
            if (problem != null) Report(string.Format(CultureInfo.CurrentCulture, Strings.Startup_OpenFailed, row.Name, problem), true);
        }

        private void Close()
        {
            // Escape first ends the question of the delete
            if (IsConfirmingDelete)
            {
                CancelDelete();
                return;
            }

            _isClosed = true;
            _closed();
        }
    }
}
