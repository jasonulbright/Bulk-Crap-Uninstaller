using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     Easy mode (upstream request 183): the same window and the same view models with a second state of what
    ///     shows. A plain list of programs, one search box and one Uninstall button. The mode changes what shows and
    ///     what the list holds. It does not change any engine call: the Uninstall button opens the same
    ///     confirmation, with the same guards, as in the other mode.
    /// </summary>
    public sealed partial class MainWindowViewModel
    {
        /// <summary>The columns of the list in Easy mode: the name, the publisher, the install date and the size.</summary>
        private static readonly ListColumn[] EasyColumns = { ListColumn.Name, ListColumn.Publisher, ListColumn.Installed, ListColumn.Size };

        private void InitEasyMode(AppSettings settings)
        {
            _easyMode = settings.EasyMode;
            // The offer shows on the first run, and again until the user answers it
            _suggestEasyMode = settings.SuggestEasyMode || (_settingsStore?.IsFirstRun ?? false);
            _acceptEasySuggestionCommand = new RelayCommand(() => IsEasyMode = true);
            _declineEasySuggestionCommand = new RelayCommand(DeclineEasySuggestion);
        }

        /// <summary>
        ///     Easy mode is on. The change is live: the selection, the search text and the checks of the programs that the
        ///     Easy list shows stay. The value is saved. A program that Easy mode does not list loses its check, so
        ///     the Uninstall button never acts on a program that the user cannot see.
        /// </summary>
        public bool IsEasyMode
        {
            get => _easyMode;
            set
            {
                if (!SetProperty(ref _easyMode, value)) return;
                // The user used the mode, so the offer is answered
                _suggestEasyMode = false;
                if (value) UncheckProgramsOfOtherMode();
                RebuildEntries();
                OnPropertyChanged(nameof(IsAdvancedMode));
                OnPropertyChanged(nameof(ShowFilterPane));
                OnPropertyChanged(nameof(ShowDetailsPane));
                OnPropertyChanged(nameof(ShowCommandBar));
                OnPropertyChanged(nameof(ShowAdvancedFilterBar));
                OnPropertyChanged(nameof(ShowList));
                OnPropertyChanged(nameof(ShowSizeMapView));
                OnPropertyChanged(nameof(LayoutColumns));
                OnPropertyChanged(nameof(ShowEasyModeSuggestion));
                OnPropertyChanged(nameof(IsListEmpty));
                OnPropertyChanged(nameof(IsSizeMapEmpty));
                // The keys of the commands that Easy mode hides (Alt+Enter, F1, Ctrl+A, Ctrl+Shift+A, Ctrl+I) work only while the command shows
                RaiseActionCommands();
                SaveSettings();
            }
        }

        /// <summary>The opposite of <see cref="IsEasyMode" />. The commands, filters and panes of the full window show only in this mode.</summary>
        public bool IsAdvancedMode => !_easyMode;

        /// <summary>The pane with the settings of the list. Easy mode has no pane: the list is the whole window.</summary>
        public bool ShowFilterPane => _showSettingsPane && !_easyMode;

        /// <summary>The details pane. Easy mode has none.</summary>
        public bool ShowDetailsPane => !_easyMode;

        /// <summary>
        ///     The command bar. Easy mode always has it, because the Uninstall button and the switch of the mode are in it,
        ///     also when the user hid the bar in the other mode.
        /// </summary>
        public bool ShowCommandBar => _showToolbar || _easyMode;

        /// <summary>The bar of an advanced filter. Easy mode does not use the filter, so the bar does not show.</summary>
        public bool ShowAdvancedFilterBar => IsAdvancedFilterActive && !_easyMode;

        /// <summary>The size map. Easy mode has the list only.</summary>
        public bool ShowSizeMapView => _showSizeMap && !_easyMode;

        /// <summary>
        ///     The columns of the list as the window lays them out: the columns of the user, or in Easy mode the name, the
        ///     publisher, the install date and the size. The columns of the user are not changed.
        /// </summary>
        public IReadOnlyList<ColumnState> LayoutColumns => _easyMode
            ? _columns.Select(x => x with { IsVisible = EasyColumns.Contains(x.Column) }).ToList()
            : _columns;

        /// <summary>The offer of Easy mode on the first run. It shows until the user answers it.</summary>
        public bool ShowEasyModeSuggestion => _suggestEasyMode && !_easyMode;

        /// <summary>Turns Easy mode on from the offer.</summary>
        public ICommand AcceptEasyModeSuggestionCommand => _acceptEasySuggestionCommand;

        /// <summary>Keeps the full window and does not offer Easy mode again.</summary>
        public ICommand DeclineEasyModeSuggestionCommand => _declineEasySuggestionCommand;

        private void DeclineEasySuggestion()
        {
            if (!_suggestEasyMode) return;
            _suggestEasyMode = false;
            OnPropertyChanged(nameof(ShowEasyModeSuggestion));
            SaveSettings();
        }

        /// <summary>
        ///     The programs of Easy mode: the programs of a person. Not a part of the system, not a protected item and not
        ///     a tweak. The same rules as the defaults of the switches of the pane, with the system parts and the protected
        ///     items off.
        /// </summary>
        private static bool PassesEasyMode(ApplicationInfo info)
        {
            return !info.IsSystemComponent && !info.IsProtected && !info.IsTweak;
        }

        private void UncheckProgramsOfOtherMode()
        {
            var hidden = _allRows.Where(x => x.IsChecked && !PassesEasyMode(x.Info)).ToList();
            if (hidden.Count == 0) return;

            _updatingChecks = true;
            try
            {
                foreach (var row in hidden) row.IsChecked = false;
            }
            finally
            {
                _updatingChecks = false;
            }
            UpdateTexts();
            ChecksReplaced?.Invoke();
        }
    }
}
