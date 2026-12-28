using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     The Hunter (upstream request 514): a small window on top of all others. The user drags its crosshair onto a
    ///     program window, or drops a shortcut, a program file or a folder on it. The application that belongs to the
    ///     target is selected in the list of this window. A second command starts the uninstall flow for it.
    /// </summary>
    public sealed partial class MainWindowViewModel
    {
        private HunterViewModel? _hunter;
        private RelayCommand? _toggleHunterCommand;
        private double? _hunterLeft;
        private double? _hunterTop;
        private bool _isHunterOpen;

        /// <summary>The state of the Hunter window. Null for a window that has no Hunter.</summary>
        public HunterViewModel? Hunter => _hunter;

        public bool HasHunter => _hunter != null;

        /// <summary>Opens and closes the Hunter window.</summary>
        public ICommand ToggleHunterCommand => _toggleHunterCommand ??= new RelayCommand(() => IsHunterOpen = !IsHunterOpen, () => _hunter != null);

        /// <summary>The Hunter window is open. The main window shows or closes the Hunter window when this changes.</summary>
        public bool IsHunterOpen
        {
            get => _isHunterOpen;
            set
            {
                if (value && _hunter == null) return;
                if (!SetProperty(ref _isHunterOpen, value)) return;
                if (_hunter != null) _hunter.IsOpen = value;
            }
        }

        /// <summary>The saved place of the Hunter window in device pixels. Null when none is saved.</summary>
        public double? HunterLeft => _hunterLeft;

        public double? HunterTop => _hunterTop;

        /// <summary>The list selected an application of the Hunter. The window scrolls the list to it.</summary>
        public event Action<ApplicationRowViewModel>? ApplicationRevealed;

        /// <summary>The Hunter started the uninstall flow, which shows in this window. The window comes to the front.</summary>
        public event Action? HunterUninstallStarted;

        /// <summary>
        ///     Gives the window its Hunter. Without a call there is no Hunter, and the command is disabled. The
        ///     resolver reads the window, the process and the program file with the native calls it is given.
        /// </summary>
        public void ConfigureHunter(IHunterNative native)
        {
            if (native == null) throw new ArgumentNullException(nameof(native));

            var resolver = new HunterTargetResolver(native, Environment.ProcessId, AppContext.BaseDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            ConfigureHunter(resolver);
        }

        internal void ConfigureHunter(HunterTargetResolver resolver)
        {
            _hunter = new HunterViewModel(resolver, _actions, _windowPicker, ShowHunterResult, () => _uninstallService != null && CanUseTools, StartHunterUninstall, () => CanUseTools);
            OnPropertyChanged(nameof(Hunter));
            OnPropertyChanged(nameof(HasHunter));
            _toggleHunterCommand?.RaiseCanExecuteChanged();
        }

        /// <summary>Keeps the place of the Hunter window. A place that is not a pair of numbers keeps the place that was saved before.</summary>
        public void SetHunterPlace(double left, double top)
        {
            var place = new AppSettings { HunterLeft = left, HunterTop = top }.Sanitized();
            if (!place.HunterLeft.HasValue) return;

            _hunterLeft = place.HunterLeft;
            _hunterTop = place.HunterTop;
            SaveSettings();
        }

        private void ResetHunter()
        {
            _hunter?.ResetResult();
        }

        private void RaiseHunterCommands()
        {
            _hunter?.RaiseCanExecuteChanged();
        }

        /// <summary>
        ///     Selects the first application of the Hunter that the list shows. An application that a filter hides is
        ///     named, and the list stays as it is.
        /// </summary>
        private HunterListResult ShowHunterResult(IReadOnlyList<ApplicationInfo> found)
        {
            var shown = new List<ApplicationRowViewModel>();
            var hidden = new List<ApplicationInfo>();
            foreach (var application in found)
            {
                var row = _allRows.FirstOrDefault(x => string.Equals(x.Info.Id, application.Id, StringComparison.Ordinal));
                if (row == null) continue;
                if (_visibleRows.Contains(row)) shown.Add(row);
                else hidden.Add(row.Info);
            }

            if (shown.Count > 0) RevealRows(shown);
            return new HunterListResult(shown.Select(x => x.Info).ToList(), hidden);
        }

        private void RevealRows(IReadOnlyList<ApplicationRowViewModel> rows)
        {
            SelectedEntry = rows[0];
            // Without check boxes the selected rows are the marked applications
            if (!_showCheckBoxes) SetSelectedRows(rows);
            ApplicationRevealed?.Invoke(rows[0]);
        }

        private void StartHunterUninstall(IReadOnlyList<ApplicationInfo> applications)
        {
            if (_uninstallService == null || !CanUseTools || applications.Count == 0) return;

            Flow.Open(applications, false);
            HunterUninstallStarted?.Invoke();
        }
    }
}
