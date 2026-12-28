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
    /// <summary>The kind of the message of the Hunter. The window shows it with a word and a style.</summary>
    public enum HunterStatusKind
    {
        /// <summary>The help text, a progress text or the window under the pointer.</summary>
        Info = 0,

        /// <summary>An application was found and selected in the list.</summary>
        Success,

        /// <summary>Nothing was selected, and the reason is a fact the user can act on (no match, a filter hides it, the window is ignored).</summary>
        Caution,

        /// <summary>A call failed.</summary>
        Critical
    }

    /// <summary>What the list of the main window did with the applications that the Hunter found.</summary>
    /// <param name="Shown">The applications that the list shows. The first one is selected.</param>
    /// <param name="Hidden">The applications that are in the scan, but that a filter of the list hides.</param>
    public sealed record HunterListResult(IReadOnlyList<ApplicationInfo> Shown, IReadOnlyList<ApplicationInfo> Hidden);

    /// <summary>
    ///     The state of the Hunter window. A target (a window under the crosshair, dropped files, a window that the
    ///     user picked from a list) becomes a lookup of the installed applications. The result is selected in the list
    ///     of the main window. A second command starts the uninstall flow for it, with the normal confirmation. The
    ///     Hunter never stops, changes or touches the program of the target.
    /// </summary>
    public sealed class HunterViewModel : ObservableObject
    {
        /// <summary>The longest wait for a lookup. A lookup compares paths of the scan, so it is far below this.</summary>
        public static readonly TimeSpan LookupTimeout = TimeSpan.FromSeconds(20);

        private readonly HunterTargetResolver _resolver;
        private readonly IApplicationActions? _actions;
        private readonly Func<IReadOnlyList<ApplicationInfo>, HunterListResult> _showInList;
        private readonly Func<bool> _canUninstall;
        private readonly Action<IReadOnlyList<ApplicationInfo>> _uninstall;
        private readonly Func<bool> _canHunt;
        private readonly RelayCommand _uninstallCommand;
        private readonly RelayCommand _pickFromListCommand;
        private IReadOnlyList<ApplicationInfo> _matches = Array.Empty<ApplicationInfo>();
        private CancellationTokenSource? _cancellation;
        private string _statusText = string.Empty;
        private HunterStatusKind _statusKind;
        private string _hoverText = string.Empty;
        private bool _isBusy;
        private bool _isOpen;
        private bool _cancelledByUser;

        public HunterViewModel(HunterTargetResolver resolver, IApplicationActions? actions, IWindowPicker? windowPicker, Func<IReadOnlyList<ApplicationInfo>, HunterListResult> showInList,
            Func<bool> canUninstall, Action<IReadOnlyList<ApplicationInfo>> uninstall, Func<bool>? canHunt = null)
        {
            _canHunt = canHunt ?? (() => true);
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            _actions = actions;
            WindowPicker = windowPicker;
            _showInList = showInList ?? throw new ArgumentNullException(nameof(showInList));
            _canUninstall = canUninstall ?? throw new ArgumentNullException(nameof(canUninstall));
            _uninstall = uninstall ?? throw new ArgumentNullException(nameof(uninstall));
            _uninstallCommand = new RelayCommand(StartUninstall, () => CanUninstall);
            _pickFromListCommand = new RelayCommand(() => ListRequested?.Invoke(), () => !_isBusy && WindowPicker != null && _canHunt());
        }

        /// <summary>The list of open windows for the keyboard way. Null for a window without it.</summary>
        public IWindowPicker? WindowPicker { get; }

        /// <summary>The user asked for the list of open windows (the way to use the Hunter with the keyboard).</summary>
        public event Action? ListRequested;

        /// <summary>The window is open. The main window sets it, and the window of the Hunter follows it.</summary>
        public bool IsOpen
        {
            get => _isOpen;
            set => SetProperty(ref _isOpen, value);
        }

        public string StatusText
        {
            get => _statusText;
            private set
            {
                if (SetProperty(ref _statusText, value)) OnPropertyChanged(nameof(HasStatus));
            }
        }

        /// <summary>False until the first hunt: the window shows only its help text.</summary>
        public bool HasStatus => _statusText.Length > 0;

        public HunterStatusKind StatusKind
        {
            get => _statusKind;
            private set
            {
                if (!SetProperty(ref _statusKind, value)) return;
                OnPropertyChanged(nameof(IsInfo));
                OnPropertyChanged(nameof(IsSuccess));
                OnPropertyChanged(nameof(IsCaution));
                OnPropertyChanged(nameof(IsCritical));
            }
        }

        public bool IsInfo => _statusKind == HunterStatusKind.Info;
        public bool IsSuccess => _statusKind == HunterStatusKind.Success;
        public bool IsCaution => _statusKind == HunterStatusKind.Caution;
        public bool IsCritical => _statusKind == HunterStatusKind.Critical;

        /// <summary>The program under the crosshair while the user drags it. Empty when the crosshair is not dragged.</summary>
        public string HoverText
        {
            get => _hoverText;
            private set
            {
                if (SetProperty(ref _hoverText, value)) OnPropertyChanged(nameof(HasHover));
            }
        }

        public bool HasHover => _hoverText.Length > 0;

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (!SetProperty(ref _isBusy, value)) return;
                _uninstallCommand.RaiseCanExecuteChanged();
                _pickFromListCommand.RaiseCanExecuteChanged();
            }
        }

        /// <summary>The applications of the last hunt that the list shows. They are what the uninstall command removes.</summary>
        public IReadOnlyList<ApplicationInfo> Matches => _matches;

        public bool CanUninstall => !_isBusy && _matches.Count > 0 && _canUninstall();

        public ICommand UninstallCommand => _uninstallCommand;

        public ICommand PickFromListCommand => _pickFromListCommand;

        /// <summary>Tells the Hunter that the state of the main window changed (a dialog opened or closed).</summary>
        public void RaiseCanExecuteChanged()
        {
            _uninstallCommand.RaiseCanExecuteChanged();
            _pickFromListCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(CanUninstall));
        }

        /// <summary>
        ///     The list of the main window changed (a new scan, a reload). The applications of the last hunt are not in
        ///     the list any more, so the Hunter forgets them and the Uninstall command is off.
        /// </summary>
        public void ResetResult()
        {
            SetMatches(Array.Empty<ApplicationInfo>());
            if (_isBusy || _statusText.Length == 0) return;
            StatusKind = HunterStatusKind.Info;
            StatusText = string.Empty;
        }

        /// <summary>Shows the program under the crosshair. Nothing else changes.</summary>
        public void Hover(int x, int y)
        {
            var target = _resolver.FromPoint(x, y);
            HoverText = target.Kind switch
            {
                HunterTargetKind.Program => string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Over, target.Label),
                HunterTargetKind.OwnProgram or HunterTargetKind.SystemShell => string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Over, string.IsNullOrEmpty(target.Label) ? "-" : target.Label),
                _ => string.Empty
            };
        }

        public void EndHover()
        {
            HoverText = string.Empty;
        }

        /// <summary>The crosshair was released at a point of the screen, in device pixels.</summary>
        public Task HuntPointAsync(int x, int y)
        {
            EndHover();
            return RunAsync(_ => _resolver.FromPoint(x, y));
        }

        /// <summary>Files or folders were dropped on the window.</summary>
        public Task HuntPathsAsync(IReadOnlyList<string> paths)
        {
            return RunAsync(token => _resolver.FromPaths(paths, token));
        }

        /// <summary>The user picked a window from the list of open windows.</summary>
        public Task HuntWindowAsync(OpenWindowInfo window)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            return RunAsync(_ => _resolver.FromProgramFile(window.File, string.Empty, window.Title));
        }

        /// <summary>Ends a lookup that runs. The result of that lookup is dropped.</summary>
        public void Cancel()
        {
            var cancellation = _cancellation;
            if (cancellation == null) return;
            _cancelledByUser = true;
            cancellation.Cancel();
        }

        private async Task RunAsync(Func<CancellationToken, HunterTarget> resolve)
        {
            if (_isBusy) return;

            // A hunt does not start while the main window loads, shows a dialog or runs a search or an uninstall flow
            if (!_canHunt())
            {
                SetMatches(Array.Empty<ApplicationInfo>());
                Say(HunterStatusKind.Caution, Strings.Hunter_Busy);
                return;
            }

            using var cancellation = new CancellationTokenSource(LookupTimeout);
            _cancellation = cancellation;
            _cancelledByUser = false;
            IsBusy = true;
            SetMatches(Array.Empty<ApplicationInfo>());
            try
            {
                HunterTarget target;
                try
                {
                    // Reading a window, a file or a shortcut can wait for the disk or for Windows, so it runs away from the thread of the window
                    target = await Task.Run(() => resolve(cancellation.Token), cancellation.Token).WaitAsync(cancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    SayCancelled();
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Say(HunterStatusKind.Critical, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Failed, ex.Message));
                    return;
                }

                if (!target.IsProgram)
                {
                    Say(target.Kind == HunterTargetKind.Failed ? HunterStatusKind.Critical : HunterStatusKind.Caution, target.Message);
                    return;
                }

                if (_actions == null)
                {
                    Say(HunterStatusKind.Critical, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Failed, Strings.Command_NotAvailableTooltip));
                    return;
                }

                Say(HunterStatusKind.Info, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Checking, target.Label));
                LookupResult result;
                try
                {
                    // A service that does not end at a cancel must not keep the window, so the wait ends here too
                    result = await _actions.FindInstalledApplicationsAsync(target.Paths, cancellation.Token).WaitAsync(cancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    SayCancelled();
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Say(HunterStatusKind.Critical, string.Format(CultureInfo.CurrentCulture, Strings.Lookup_Failed, ex.Message));
                    return;
                }

                // The main window can have changed while the lookup ran. Then the selection stays as it is.
                if (!_canHunt())
                {
                    Say(HunterStatusKind.Caution, Strings.Hunter_Busy);
                    return;
                }

                var skipped = target.Skipped > 0 ? " " + string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Skipped, target.Skipped) : string.Empty;
                if (result.Applications.Count == 0)
                {
                    // A folder that holds several applications belongs to none of them: the user chooses one in the list
                    if (result.Candidates.Count > 0)
                        Say(HunterStatusKind.Caution, SeveralText(target.Label, result.Candidates) + skipped);
                    else
                        Say(HunterStatusKind.Caution, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_NoMatch, target.Label) + skipped);
                    return;
                }

                var shown = _showInList(result.Applications);
                SetMatches(shown.Shown);
                if (shown.Shown.Count > 0)
                {
                    var names = string.Join(", ", shown.Shown.Select(x => x.Name));
                    var text = string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Found, names);
                    if (shown.Shown.Any(x => x.IsProtected))
                        text += " " + string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Protected, string.Join(", ", shown.Shown.Where(x => x.IsProtected).Select(x => x.Name)));
                    if (result.Candidates.Count > 0) text += " " + SeveralText(target.Label, result.Candidates);
                    Say(HunterStatusKind.Success, text + skipped);
                }
                else if (shown.Hidden.Count > 0)
                {
                    Say(HunterStatusKind.Caution, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Hidden, string.Join(", ", shown.Hidden.Select(x => x.Name))) + skipped);
                }
                else
                {
                    Say(HunterStatusKind.Caution, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_NoMatch, target.Label) + skipped);
                }
            }
            finally
            {
                _cancellation = null;
                IsBusy = false;
            }
        }

        private static string SeveralText(string label, IReadOnlyList<ApplicationInfo> candidates)
        {
            return string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Several, label, candidates.Count, string.Join(", ", candidates.Select(x => x.Name)));
        }

        /// <summary>A cancel of the user is not a time out: each has its own text.</summary>
        private void SayCancelled()
        {
            Say(HunterStatusKind.Caution, _cancelledByUser ? Strings.Hunter_Cancelled : Strings.Hunter_Timeout);
        }

        private void Say(HunterStatusKind kind, string text)
        {
            StatusKind = kind;
            StatusText = text;
        }

        private void SetMatches(IReadOnlyList<ApplicationInfo> matches)
        {
            _matches = matches;
            OnPropertyChanged(nameof(Matches));
            OnPropertyChanged(nameof(CanUninstall));
            _uninstallCommand.RaiseCanExecuteChanged();
        }

        private void StartUninstall()
        {
            if (!CanUninstall) return;

            // The normal uninstall confirmation opens in the main window. Nothing is removed before the user confirms there.
            _uninstall(_matches);
        }
    }
}
