using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Styling;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using Fluent2;

namespace BCU.AvaloniaUI.Views
{
    public partial class MainWindow : Window
    {
        public static readonly StyledProperty<bool> ShowPublisherColumnProperty =
            AvaloniaProperty.Register<MainWindow, bool>(nameof(ShowPublisherColumn), true);

        public static readonly StyledProperty<bool> ShowVersionColumnProperty =
            AvaloniaProperty.Register<MainWindow, bool>(nameof(ShowVersionColumn), true);

        public static readonly StyledProperty<bool> ShowInstalledColumnProperty =
            AvaloniaProperty.Register<MainWindow, bool>(nameof(ShowInstalledColumn), true);

        public static readonly StyledProperty<ColumnLayout?> ListLayoutProperty =
            AvaloniaProperty.Register<MainWindow, ColumnLayout?>(nameof(ListLayout));

        public static readonly StyledProperty<bool> ShowsCheckBoxesProperty =
            AvaloniaProperty.Register<MainWindow, bool>(nameof(ShowsCheckBoxes), true);

        private MainWindowViewModel? _viewModel;
        private bool _syncingSelection;
        private Control? _dialogOpener;

        static MainWindow()
        {
            // The scroll bars get the names of their regions (O3)
            ScrollBarAutomation.Register();
        }

        public MainWindow()
        {
            InitializeComponent();
            // Arabic and other right to left languages mirror the window. The dialogs are layers of this window.
            FlowDirection = UiLanguage.FlowDirectionOf(System.Globalization.CultureInfo.CurrentUICulture);
            DataContextChanged += (_, _) => AttachViewModel(DataContext as MainWindowViewModel);
            Closing += OnClosing;
            PositionChanged += (_, _) => TrackNormalPosition();
            // Mica when Windows gives it, and the class "mica" on the window while it shows. See Themes/Fluent2.
            Fluent2Backdrop.Apply(this);
            // The first focus is on the list, or on the search box while the list is empty. It is never on a button
            // that uninstalls. The focus outline shows from the first key on, not when the window opens.
            Opened += (_, _) => (ListTarget() ?? SearchBox).Focus();
            AddHandler(KeyDownEvent, OnRegionKey, RoutingStrategies.Tunnel);
            // The command bar has more than five buttons, so it is one tab stop and the arrow keys move in it
            CommandBar.AddHandler(KeyDownEvent, OnCommandBarKey, RoutingStrategies.Bubble);
            CommandBar.AddHandler(GotFocusEvent, OnCommandBarFocus, RoutingStrategies.Bubble);
            AddHandler(KeyDownEvent, OnTabKey, RoutingStrategies.Tunnel);
            // A focus change of the user while a scan runs is not undone when the scan ends
            AddHandler(GotFocusEvent, (_, e) =>
            {
                if (!ReferenceEquals(e.Source, this)) _focusChanges++;
            });
            // The scroll area of the details takes the focus, and the arrow keys scroll it by a line (Page up, Page down,
            // Home and End are the keys of a scroll viewer already)
            DetailsView.KeyDown += (_, e) =>
            {
                if (!ReferenceEquals(e.Source, DetailsView) || e.KeyModifiers != KeyModifiers.None) return;
                if (e.Key == Key.Down) DetailsView.LineDown();
                else if (e.Key == Key.Up) DetailsView.LineUp();
                else return;
                e.Handled = true;
            };
            Activated += (_, _) =>
            {
                if (!_restoreWhenActive) return;
                _restoreWhenActive = false;
                Dispatcher.UIThread.Post(RestoreListFocus, DispatcherPriority.Background);
            };
            AddListKeys();
            // The columns follow the width of the list card, from its first layout on
            ListCard.PropertyChanged += (_, e) =>
            {
                if (e.Property == BoundsProperty) ApplyColumnRules();
            };
        }

        /// <summary>
        ///     The row that takes the focus in the list that shows: the selected row, or the first row. A list box
        ///     takes no focus itself. Null while the list has no row.
        /// </summary>
        private Control? ListTarget()
        {
            var list = SizeMapList.IsVisible ? SizeMapList : ProgramList;
            var index = list.SelectedIndex;
            if (index < 0)
            {
                index = 0;
                foreach (var item in list.Items)
                {
                    if (item is not GroupHeaderViewModel) break;
                    index++;
                }
            }

            if (index >= list.ItemCount) return null;
            list.ScrollIntoView(index);
            return list.ContainerFromIndex(index);
        }

        /// <summary>
        ///     The regions of the window in visual order. Each is its container and the control in it that takes the
        ///     focus. F6 moves the focus to the next region and Shift+F6 to the region before.
        /// </summary>
        internal (Control Container, Control? Target)[] Regions() => new (Control, Control?)[]
        {
            (TitleBar, SearchBox),
            (CommandBarRegion, ReloadButton),
            (FilterPane, HideMicrosoftSwitch),
            (ListCard, ListTarget()),
            (DetailsPane, CopyDetailsButton)
        };

        /// <summary>
        ///     The keys of the commands of the command bar, so each command has a keyboard path while the bar does not
        ///     show: F5 reloads, Ctrl+A marks all applications of the list, Ctrl+Shift+A marks none and Ctrl+I inverts
        ///     the marks. A key does nothing while the uninstall flow or a dialog is open. The three keys that change
        ///     the marks do nothing for the list while a text box has the focus, so a key that the user presses while
        ///     typing does not change the marks. There Ctrl+A keeps its own function: it selects the text. F5 reloads
        ///     from each place.
        /// </summary>
        private void AddListKeys()
        {
            AddListKey(new KeyGesture(Key.F5), x => x.ReloadCommand, false);
            AddListKey(new KeyGesture(Key.A, KeyModifiers.Control), x => x.SelectAllCommand, true);
            AddListKey(new KeyGesture(Key.A, KeyModifiers.Control | KeyModifiers.Shift), x => x.SelectNoneCommand, true);
            AddListKey(new KeyGesture(Key.I, KeyModifiers.Control), x => x.InvertSelectionCommand, true);

            // Ctrl+F goes to the search box from each place of the window, also while the filter pane is hidden
            KeyBindings.Add(new KeyBinding
            {
                Gesture = new KeyGesture(Key.F, KeyModifiers.Control),
                Command = new RelayCommand(FocusSearch, CanFocusSearch)
            });
        }

        /// <summary>Ctrl+F works from each place of the window, except from another text box (a dialog has its own), where the key is the text box's.</summary>
        internal bool CanFocusSearch()
        {
            if (_viewModel == null || !_viewModel.IsMainEnabled) return false;
            return FocusManager?.GetFocusedElement() is not TextBox other || ReferenceEquals(other, SearchBox);
        }

        /// <summary>Gives the focus to the search box and selects its text, so that the next key replaces it.</summary>
        internal void FocusSearch()
        {
            SearchBox.Focus(NavigationMethod.Tab);
            SearchBox.SelectAll();
        }

        private void AddListKey(KeyGesture gesture, Func<MainWindowViewModel, System.Windows.Input.ICommand> command, bool notInTextBox)
        {
            bool CanRun()
            {
                if (_viewModel == null || !_viewModel.IsMainEnabled) return false;
                if (notInTextBox && FocusManager?.GetFocusedElement() is TextBox) return false;
                return command(_viewModel).CanExecute(null);
            }

            KeyBindings.Add(new KeyBinding
            {
                Gesture = gesture,
                Command = new RelayCommand(() => command(_viewModel!).Execute(null), CanRun)
            });
        }

        /// <summary>The buttons of the command bar that take the focus, in visual order.</summary>
        internal List<Button> CommandBarButtons()
        {
            return CommandBar.GetVisualDescendants().OfType<Button>()
                .Where(x => x.Focusable && x.IsEffectivelyVisible && x.IsEffectivelyEnabled && !IsInFlyout(x))
                .ToList();
        }

        private static bool IsInFlyout(Visual visual) => visual.FindAncestorOfType<PopupRoot>() != null;

        /// <summary>
        ///     The button that the bar remembers can become disabled (Uninstall after the selection clears). Tab and
        ///     Shift+Tab then go to the first button that takes the focus, not to a disabled one.
        /// </summary>
        private void OnTabKey(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Tab) return;
            if (KeyboardNavigation.GetTabOnceActiveElement(CommandBar) is not Control active) return;
            if (active.IsEffectivelyVisible && active.IsEffectivelyEnabled && active.Focusable) return;
            KeyboardNavigation.SetTabOnceActiveElement(CommandBar, CommandBarButtons().FirstOrDefault());
        }

        /// <summary>The bar is one tab stop: Tab comes back to the button that had the focus last.</summary>
        private void OnCommandBarFocus(object? sender, GotFocusEventArgs e)
        {
            if (e.Source is Button button && CommandBarButtons().Contains(button))
                KeyboardNavigation.SetTabOnceActiveElement(CommandBar, button);
        }

        /// <summary>Left and Right move between the buttons of the command bar, Home and End go to the first and the last.</summary>
        private void OnCommandBarKey(object? sender, KeyEventArgs e)
        {
            if (e.Handled || e.KeyModifiers != KeyModifiers.None) return;
            if (e.Key is not (Key.Left or Key.Right or Key.Home or Key.End)) return;
            if (e.Source is not Button current) return;

            var buttons = CommandBarButtons();
            var index = buttons.IndexOf(current);
            if (index < 0) return;

            // In a right to left window the Left key goes forward
            var forward = e.Key == Key.Right;
            if (FlowDirection == Avalonia.Media.FlowDirection.RightToLeft && (e.Key is Key.Left or Key.Right)) forward = !forward;
            int next = e.Key switch
            {
                Key.Home => 0,
                Key.End => buttons.Count - 1,
                _ => Math.Clamp(index + (forward ? 1 : -1), 0, buttons.Count - 1)
            };
            buttons[next].Focus(NavigationMethod.Directional);
            e.Handled = true;
        }

        private void OnRegionKey(object? sender, KeyEventArgs e)
        {
            // While the uninstall flow or a dialog is open the focus stays in it
            if (e.Key != Key.F6 || _viewModel == null || _viewModel.IsOverlayOpen) return;

            // A region that shows nothing that can take the focus is not a stop, such as the details pane with no selection
            var regions = Array.FindAll(Regions(), x => x.Target is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true });
            if (regions.Length == 0) return;

            var focused = FocusManager?.GetFocusedElement() as Visual;
            var current = Array.FindIndex(regions,
                x => focused != null && (ReferenceEquals(x.Container, focused) || x.Container.IsVisualAncestorOf(focused)));
            var back = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            var next = current < 0
                ? (back ? regions.Length - 1 : 0)
                : (current + (back ? -1 : 1) + regions.Length) % regions.Length;
            regions[next].Target!.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }

        /// <summary>The list shows the publisher column. A narrow window hides it. See <see cref="ListColumnRules" />.</summary>
        public bool ShowPublisherColumn
        {
            get => GetValue(ShowPublisherColumnProperty);
            private set => SetValue(ShowPublisherColumnProperty, value);
        }

        /// <summary>The list shows the version column.</summary>
        public bool ShowVersionColumn
        {
            get => GetValue(ShowVersionColumnProperty);
            private set => SetValue(ShowVersionColumnProperty, value);
        }

        /// <summary>The list shows the install date column.</summary>
        public bool ShowInstalledColumn
        {
            get => GetValue(ShowInstalledColumnProperty);
            private set => SetValue(ShowInstalledColumnProperty, value);
        }

        /// <summary>
        ///     The columns of the list as the column names and each row lay them out: the columns that the user
        ///     chose, less those that the width of the list card has no room for. See <see cref="ListColumnRules" />.
        /// </summary>
        public ColumnLayout? ListLayout
        {
            get => GetValue(ListLayoutProperty);
            private set => SetValue(ListLayoutProperty, value);
        }

        /// <summary>Each row has a check box. Without them the selected rows are the marked applications.</summary>
        public bool ShowsCheckBoxes
        {
            get => GetValue(ShowsCheckBoxesProperty);
            private set => SetValue(ShowsCheckBoxesProperty, value);
        }

        private void ApplyColumnRules()
        {
            var showCheckBoxes = _viewModel?.ShowCheckBoxes ?? true;
            var layout = ListColumnRules.Layout(ListCard.Bounds.Width, _viewModel?.LayoutColumns, showCheckBoxes,
                AppTextSize.ScaleOf(_viewModel?.TextSize ?? TextSizeLevel.Standard));
            if (!layout.Equals(ListLayout)) ListLayout = layout;

            ShowPublisherColumn = layout.Shows(nameof(ListColumn.Publisher));
            ShowVersionColumn = layout.Shows(nameof(ListColumn.Version));
            ShowInstalledColumn = layout.Shows(nameof(ListColumn.Installed));
            ShowsCheckBoxes = showCheckBoxes;

            // Without check boxes the selection is the set of marked applications, so it can hold more than one row
            var mode = showCheckBoxes ? SelectionMode.Single : SelectionMode.Multiple;
            if (ProgramList.SelectionMode != mode) ProgramList.SelectionMode = mode;
        }

        private void OnProgramSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (_viewModel == null || _syncingSelection || _viewModel.ShowCheckBoxes || _viewModel.IsRebuilding) return;

            var rows = ProgramList.SelectedItems?.OfType<ApplicationRowViewModel>().ToList();
            if (rows == null) return;

            // The list has the selection already, so the answer of the view model does not set it again
            _syncingSelection = true;
            try
            {
                _viewModel.SetSelectedRows(rows);
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        /// <summary>
        ///     Without check boxes: the view model changed the marks (select all, a filter, a double click), so
        ///     the list selects the marked rows.
        /// </summary>
        private void OnChecksReplaced()
        {
            if (_viewModel == null || _viewModel.ShowCheckBoxes || _syncingSelection) return;

            _syncingSelection = true;
            try
            {
                var selection = ProgramList.Selection;
                var entries = _viewModel.Entries;
                selection.BeginBatchUpdate();
                try
                {
                    selection.Clear();
                    for (var i = 0; i < entries.Count; i++)
                    {
                        if (entries[i] is ApplicationRowViewModel { IsChecked: true }) selection.Select(i);
                    }
                }
                finally
                {
                    selection.EndBatchUpdate();
                }
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        /// <summary>The row of the list that an input event came from. Null for a group header and for the check box of a row.</summary>
        private static ApplicationRowViewModel? RowOf(object? source)
        {
            if (source is not Visual visual) return null;
            if (visual is CheckBox || visual.FindAncestorOfType<CheckBox>() != null) return null;

            var item = visual as ListBoxItem ?? visual.FindAncestorOfType<ListBoxItem>();
            return item?.DataContext as ApplicationRowViewModel;
        }

        private void OnProgramDoubleTapped(object? sender, TappedEventArgs e)
        {
            if (RowOf(e.Source) is { } row) _viewModel?.ActivateRow(row);
        }

        /// <summary>Easy mode has no menu of commands for a row: the Uninstall button is the one action.</summary>
        private void OnRowMenuOpening(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_viewModel?.IsEasyMode == true) e.Cancel = true;
        }

        /// <summary>Enter on a row is the keyboard path of a double click.</summary>
        private void OnProgramKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None || e.Handled) return;
            if (RowOf(e.Source) is not { } row) return;

            _viewModel?.ActivateRow(row);
            e.Handled = true;
        }

        /// <summary>The user asked for the details of the application: the focus goes to the details pane.</summary>
        private void OnDetailsRequested()
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_viewModel is not { IsMainEnabled: true }) return;
                DetailsView.Offset = default;
                if (CopyDetailsButton.IsEffectivelyVisible && CopyDetailsButton.IsEffectivelyEnabled)
                    CopyDetailsButton.Focus(NavigationMethod.Tab);
            }, DispatcherPriority.Background);
        }

        /// <summary>
        ///     Keeps the keyboard focus in a dialog while it is open: on the button that changes nothing. The focus
        ///     returns to the control that opened the dialog when it closes.
        /// </summary>
        private void OnActiveDialogChanged()
        {
            if (_viewModel == null) return;

            if (_viewModel.ActiveDialog != null)
            {
                _dialogOpener ??= FocusManager?.GetFocusedElement() as Control;
                Dispatcher.UIThread.Post(() =>
                {
                    var cancel = DialogHost.GetVisualDescendants().OfType<Button>().FirstOrDefault(x => x.Name == "DialogCancelButton");
                    if (cancel is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true }) cancel.Focus();
                }, DispatcherPriority.Background);
                return;
            }

            var opener = _dialogOpener;
            _dialogOpener = null;
            Dispatcher.UIThread.Post(() =>
            {
                Control?[] targets = { opener, ViewOptionsButton, ListTarget(), SearchBox };
                targets.FirstOrDefault(x => x is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true } && x.IsAttachedToVisualTree())?.Focus();
            }, DispatcherPriority.Background);
        }

        /// <summary>
        ///     True while an uninstall, the removal of leftovers, a restore point, a command or the run of a setup
        ///     program that this window started is in progress. The shutdown guard ends nothing while it is true.
        /// </summary>
        internal bool IsWorkRunning => _viewModel != null && (_viewModel.Flow.IsServiceWorkRunning || _viewModel.Dialog.IsBusy);

        /// <summary>
        ///     True when the flow of the uninstall is still in the check for running programs or in the stop of
        ///     programs. Such a check can end with the start of an uninstall, so the window does not close then.
        /// </summary>
        private bool IsFlowPreparing => _viewModel != null && _viewModel.Flow.IsOpen && _viewModel.Flow.IsProcessWorkInProgress;

        /// <summary>
        ///     Makes the guard that starts at the first request to close the window. The application sets it. A test
        ///     window has none, so a test never ends its own process.
        /// </summary>
        internal Func<Func<bool>, ShutdownGuard>? ClosingGuardFactory { get; set; }

        private ShutdownGuard? _closingGuard;

        /// <summary>The guard of the first close request, or null before that request or when the window has no factory.</summary>
        internal ShutdownGuard? ClosingGuard => _closingGuard;

        private void OnClosing(object? sender, WindowClosingEventArgs e)
        {
            // Closing the window ends the process. An uninstall that is cut off half way leaves no result to show,
            // so the window stays open, asks the run to stop and closes on a later request.
            if (_viewModel != null && _viewModel.Flow.IsBusy)
            {
                e.Cancel = true;
                _viewModel.Flow.Cancel();
                return;
            }

            // The check for running programs of the confirmation or of the leftovers has not returned. It could start
            // an uninstall or a removal after the window is gone. The flow closes, which makes the check return
            // with nothing to start, and the next request closes the window.
            if (IsFlowPreparing)
            {
                e.Cancel = true;
                _viewModel!.Flow.Close();
                return;
            }

            // A setup program that this window started still runs: the first request ends the wait for it
            if (_viewModel != null && _viewModel.Dialog.IsBusy)
            {
                e.Cancel = true;
                _viewModel.Dialog.Cancel();
                return;
            }

            // A search for an application only reads. The window does not wait for it.
            _viewModel?.CancelLookup();
            _viewModel?.CancelLoad();
            SaveWindowState();
        }

        /// <summary>
        ///     Runs after all handlers of Closing. A handler can still cancel the close (a confirmation that the user
        ///     cancels): then the window stays open, the flow may start again and no guard ends the process.
        /// </summary>
        protected override void OnClosing(WindowClosingEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel)
            {
                _viewModel?.Flow.EndShutdown();
                return;
            }

            // The window closes now. Closing the window ends the process, but with a UI Automation client attached
            // the UI thread can stall before the Closed event, and the guard that starts there never runs. This
            // guard starts at the request, with a longer time, and it waits while work runs (IsWorkRunning).
            _viewModel?.Flow.BeginShutdown();
            if (_closingGuard == null && ClosingGuardFactory != null)
            {
                _closingGuard = ClosingGuardFactory(() => IsWorkRunning);
                _closingGuard.Start();
            }
        }

        /// <summary>The size of the window while it was not maximized. A maximized window reports the size of the screen.</summary>
        private Size _normalSize;

        private void TrackNormalSize()
        {
            if (WindowState == WindowState.Normal && ClientSize.Width > 0 && ClientSize.Height > 0 && _normalSize != ClientSize)
            {
                if (_normalSize.Width > 0 && !WindowPlacement.LooksLikeMaximizedSize(CurrentScreens(), _normalPosition, _normalSize)) _previousSize = _normalSize;
                _normalSize = ClientSize;
            }
        }

        /// <summary>The place of the window while it was not maximized or minimized, in device pixels.</summary>
        private PixelPoint? _normalPosition;

        /// <summary>The place before the last move. Windows can send the move to the origin of a maximized window while the state is still Normal.</summary>
        private PixelPoint? _previousPosition;

        private Size _previousSize;

        private void TrackNormalPosition()
        {
            // A minimized window reports a place far off the screens (-32000), which is no place to keep
            if (WindowState != WindowState.Normal || !IsVisible || Position.X <= -30000 || Position.Y <= -30000) return;
            if (_normalPosition != Position)
            {
                // The origin of a maximized window is no place to go back to, so it never replaces the place before it
                if (_normalPosition is { } old && !WindowPlacement.LooksLikeMaximizedOrigin(CurrentScreens(), old)) _previousPosition = old;
                _normalPosition = Position;
            }
        }

        /// <summary>
        ///     The window leaves the normal state. The move or the resize of a maximize can arrive before the state
        ///     changes, so the place and the size that were just taken can be those of the maximized window. Then the
        ///     values before them are the normal ones.
        /// </summary>
        private void SnapshotNormalState()
        {
            var screens = CurrentScreens();
            if (_normalPosition is { } place && WindowPlacement.LooksLikeMaximizedOrigin(screens, place) && _previousPosition is { } before)
                _normalPosition = before;
            if (_normalSize.Width > 0 && WindowPlacement.LooksLikeMaximizedSize(screens, _normalPosition, _normalSize) && _previousSize.Width > 0)
                _normalSize = _previousSize;
        }

        private void SaveWindowState()
        {
            if (_viewModel == null) return;

            TrackNormalSize();
            TrackNormalPosition();
            var size = _normalSize.Width > 0 ? _normalSize : new Size(Width, Height);
            // A minimized window opens in its normal state the next time
            _viewModel.SetWindowState(size.Width, size.Height, WindowState == WindowState.Maximized, _normalPosition?.X, _normalPosition?.Y);
        }

        /// <summary>The screens as the placement check needs them. Null when the window has no screen list (a headless run).</summary>
        private IReadOnlyList<ScreenArea>? CurrentScreens()
        {
            var all = Screens?.All;
            if (all == null || all.Count == 0) return null;
            // The primary screen is the first: a window with no saved place opens on it
            return all.OrderBy(x => x.IsPrimary ? 0 : 1).Select(x => new ScreenArea(x.WorkingArea, x.Scaling)).ToList();
        }

        /// <summary>
        ///     Gives the window the saved size and place. A size below the smallest size of the window is raised to
        ///     it. A place that is on no screen, or a size that is larger than the working area, gives the default
        ///     size, centred (see WindowPlacement).
        /// </summary>
        private void ApplyWindowState()
        {
            if (_viewModel == null) return;

            var minimum = new Size(MinWidth, MinHeight);
            var design = new Size(
                Application.Current?.TryFindResource("WindowWidth", ActualThemeVariant, out var w) == true && w is double dw ? dw : 1440,
                Application.Current?.TryFindResource("WindowHeight", ActualThemeVariant, out var h) == true && h is double dh ? dh : 900);
            var placement = WindowPlacement.Resolve(_viewModel.WindowSettings, CurrentScreens(), minimum, design);
            if (placement.Size is { } size)
            {
                Width = size.Width;
                Height = size.Height;
            }
            if (placement.Position is { } position)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = position;
                _normalPosition = position;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            if (placement.IsMaximized) WindowState = WindowState.Maximized;
            TrackNormalSize();
        }

        /// <summary>True when the window draws on the Mica material, false when it draws the solid background.</summary>
        public bool IsMicaActive => Classes.Contains("mica");

        private void AttachViewModel(MainWindowViewModel? viewModel)
        {
            if (ReferenceEquals(_viewModel, viewModel)) return;

            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                _viewModel.Flow.PropertyChanged -= OnFlowPropertyChanged;
                _viewModel.CloseRequested -= Close;
                _viewModel.ChecksReplaced -= OnChecksReplaced;
                _viewModel.DetailsRequested -= OnDetailsRequested;
                _viewModel.PickExportFile = null;
                _viewModel.CopyText = null;
                _viewModel.Dialog.StateChanged -= OnDialogStateChanged;
                _viewModel.Dialog.CopyText = null;
                _viewModel.PickScriptFile = null;
                _viewModel.PickFolders = null;
                _viewModel.PickProgramFile = null;
                DetachHunter(_viewModel);
            }
            _viewModel = viewModel;
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;
                _viewModel.Flow.PropertyChanged += OnFlowPropertyChanged;
                _viewModel.CloseRequested += Close;
                _viewModel.ChecksReplaced += OnChecksReplaced;
                _viewModel.DetailsRequested += OnDetailsRequested;
                _viewModel.PickExportFile = PickExportFileAsync;
                _viewModel.CopyText = CopyTextAsync;
                _viewModel.Dialog.StateChanged += OnDialogStateChanged;
                _viewModel.Dialog.CopyText = CopyTextAsync;
                _viewModel.PickScriptFile = PickScriptFileAsync;
                _viewModel.PickFolders = PickFoldersAsync;
                _viewModel.PickProgramFile = PickProgramFileAsync;
                AttachHunter(_viewModel);
            }

            ApplyColumnRules();
            OnChecksReplaced();

            ApplyTheme();
            ApplyDensity();
            ApplyTextSize();
            ApplyIconSize();
            ApplyMaterial();
            ApplyWindowState();
        }

        /// <summary>Asks for the file of an export with the save dialog of the system. Null when the user cancels.</summary>
        private async Task<string?> PickExportFileAsync()
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Strings.Export_DialogTitle,
                SuggestedFileName = Strings.Export_FileName,
                DefaultExtension = "json",
                ShowOverwritePrompt = true,
                FileTypeChoices = new[]
                {
                    new FilePickerFileType(Strings.Export_TypeJson) { Patterns = new[] { "*.json" } },
                    new FilePickerFileType(Strings.Export_TypeCsv) { Patterns = new[] { "*.csv" } }
                }
            });
            return file?.TryGetLocalPath();
        }

        /// <summary>Asks for the file of a script with the save dialog of the system. Null when the user cancels.</summary>
        private async Task<string?> PickScriptFileAsync(ScriptKind kind, int commandCount)
        {
            var isStore = kind == ScriptKind.StoreAppRemove;
            var extension = isStore ? "ps1" : "bat";
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = string.Format(System.Globalization.CultureInfo.CurrentCulture,
                    isStore ? Strings.Script_DialogTitleStoreCount : Strings.Script_DialogTitleBatchCount, commandCount),
                SuggestedFileName = isStore ? Strings.Script_FileNameStore : Strings.Script_FileNameBatch,
                DefaultExtension = extension,
                ShowOverwritePrompt = true,
                FileTypeChoices = new[]
                {
                    new FilePickerFileType(isStore ? Strings.Script_TypePowerShell : Strings.Script_TypeBatch)
                    {
                        Patterns = new[] { "*." + extension }
                    }
                }
            });
            return file?.TryGetLocalPath();
        }

        /// <summary>Asks for the folders of applications with the folder dialog of the system. Empty when the user cancels.</summary>
        private async Task<IReadOnlyList<string>> PickFoldersAsync()
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = Strings.Lookup_FolderDialogTitle,
                AllowMultiple = true
            });
            return folders.Select(x => x.TryGetLocalPath()).Where(x => !string.IsNullOrEmpty(x)).Select(x => x!).ToList();
        }

        /// <summary>Asks for a file of an application with the open dialog of the system. Null when the user cancels.</summary>
        private async Task<string?> PickProgramFileAsync()
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = Strings.Lookup_FileDialogTitle,
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType(Strings.Lookup_TypePrograms) { Patterns = new[] { "*.exe", "*.dll", "*.lnk" } },
                    new FilePickerFileType(Strings.Lookup_TypeAll) { Patterns = new[] { "*" } }
                }
            });
            return files.Count > 0 ? files[0].TryGetLocalPath() : null;
        }

        private void OnDialogStateChanged()
        {
            // The controls of the new state are shown after the bindings ran, so the focus moves afterwards.
            Dispatcher.UIThread.Post(MoveFocusForDialog, DispatcherPriority.Background);
            Dispatcher.UIThread.Post(() => ScrollBarAutomation.Refresh(this), DispatcherPriority.Background);
        }

        /// <summary>
        ///     Keeps the keyboard focus inside the dialog of a command while it is open: on the button that
        ///     changes nothing. The focus returns to the program list when the dialog closes and nothing else opens.
        /// </summary>
        private void MoveFocusForDialog()
        {
            if (_viewModel == null) return;

            var dialog = _viewModel.Dialog;
            if (!dialog.IsOpen)
            {
                if (!_viewModel.IsOverlayOpen) (ListTarget() ?? SearchBox).Focus();
                return;
            }

            // The focus stays where it is when it is in the dialog already, for example on a page chip
            if (FocusManager?.GetFocusedElement() is Visual focused && ToolDialog.IsVisualAncestorOf(focused) &&
                focused is Control { IsEffectivelyVisible: true, IsEffectivelyEnabled: true }) return;

            var button = dialog.CanClose ? ToolCloseButton : ToolCancelButton;
            if (button.IsEffectivelyVisible && button.IsEffectivelyEnabled) button.Focus();
        }

        private Task CopyTextAsync(string text)
        {
            var clipboard = Clipboard ?? throw new System.InvalidOperationException(Strings.Copy_NoClipboard);
            return clipboard.SetTextAsync(text);
        }

        /// <summary>
        ///     Easy mode hides the filter pane, the details pane and the view bar. The setting is a check item of the menu of the view bar,
        ///     so the focus is on the button that opened the menu when the mode turns on, and that button is hidden then. When the
        ///     focus is in a part that is hidden (or nowhere), it goes to the toggle of Easy mode in the command bar, so the keyboard
        ///     user does not lose the place. A focus on a control that still shows stays where it is.
        /// </summary>
        private void KeepFocusWhenEasyModeHidesIt()
        {
            if (_viewModel is not { IsEasyMode: true }) return;
            // The parts hide when the bindings run, and a closing menu gives the focus back to its button after that, so the focus is read later
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (_viewModel is not { IsEasyMode: true }) return;
                if (FocusManager?.GetFocusedElement() is Visual { IsEffectivelyVisible: true } and not Window) return;
                EasyModeButton.Focus(NavigationMethod.Tab);
            }, Avalonia.Threading.DispatcherPriority.Background);
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.SelectedTheme)) ApplyTheme();
            else if (e.PropertyName == nameof(MainWindowViewModel.Density)) ApplyDensity();
            else if (e.PropertyName == nameof(MainWindowViewModel.IconSize)) ApplyIconSize();
            else if (e.PropertyName == nameof(MainWindowViewModel.TextSize))
            {
                ApplyTextSize();
                ApplyColumnRules();
            }
            else if (e.PropertyName == nameof(MainWindowViewModel.UseMica)) ApplyMaterial();
            else if (e.PropertyName is nameof(MainWindowViewModel.ColumnStates) or nameof(MainWindowViewModel.LayoutColumns) or nameof(MainWindowViewModel.ShowCheckBoxes)) ApplyColumnRules();
            else if (e.PropertyName == nameof(MainWindowViewModel.IsEasyMode)) KeepFocusWhenEasyModeHidesIt();
            else if (e.PropertyName == nameof(MainWindowViewModel.ActiveDialog)) OnActiveDialogChanged();
            else if (e.PropertyName == nameof(MainWindowViewModel.IsLoading)) OnLoadingChanged();
            else if (e.PropertyName == nameof(MainWindowViewModel.IsHunterOpen)) OnHunterOpenChanged();
        }

        private bool _listHadFocusBeforeLoad;
        private string? _focusedRowKey;
        private int _focusChanges;
        private int _focusChangesAtReload;
        private bool _restoreWhenActive;

        /// <summary>The row that has the focus in a list, or null.</summary>
        private ApplicationRowViewModel? FocusedRow()
        {
            if (FocusManager?.GetFocusedElement() is not Visual focused) return null;

            var list = SizeMapList.IsVisible ? (Visual)SizeMapList : ProgramList;
            if (!ReferenceEquals(focused, list) && !list.IsVisualAncestorOf(focused)) return null;
            var item = focused as ListBoxItem ?? focused.FindAncestorOfType<ListBoxItem>();
            return item?.DataContext as ApplicationRowViewModel ?? (item?.DataContext as SizeBarViewModel)?.Row;
        }

        /// <summary>True when the focus is on a row of a list, or on a list.</summary>
        private bool FocusIsInList()
        {
            return FocusManager?.GetFocusedElement() is Visual focused &&
                   (ProgramList.IsVisualAncestorOf(focused) || SizeMapList.IsVisualAncestorOf(focused) ||
                    ReferenceEquals(focused, ProgramList) || ReferenceEquals(focused, SizeMapList));
        }

        /// <summary>
        ///     A reload replaces the rows, so the row that has the focus is removed and the focus falls to the window
        ///     (O1). When the focus was in the list, it returns to the list when the scan ends: to the row of the same
        ///     application if the scan finds it again, or else to the first row. The focus stays where it is when the
        ///     user moved it meanwhile.
        /// </summary>
        private void OnLoadingChanged()
        {
            if (_viewModel == null) return;

            if (_viewModel.IsLoading)
            {
                _listHadFocusBeforeLoad = FocusIsInList();
                _focusedRowKey = FocusedRow()?.SameApplicationKey;
                _focusChangesAtReload = _focusChanges;
                return;
            }

            if (!_listHadFocusBeforeLoad) return;
            _listHadFocusBeforeLoad = false;
            _restoreWhenActive = false;
            Dispatcher.UIThread.Post(RestoreListFocus, DispatcherPriority.Background);
        }

        /// <summary>
        ///     Puts the focus back on the list after a reload. It does nothing when the user chose another place after
        ///     the reload started. While the window is not active it waits for the activation, because a focus call
        ///     would take the focus of another window.
        /// </summary>
        private void RestoreListFocus()
        {
            if (_viewModel == null || _viewModel.IsOverlayOpen) return;
            if (!IsActive)
            {
                _restoreWhenActive = true;
                return;
            }

            var focused = FocusManager?.GetFocusedElement();
            var userMoved = _focusChanges != _focusChangesAtReload;
            // A row that the list box reused keeps the focus although its application changed: that is lost too
            var lost = focused == null || ReferenceEquals(focused, this) || focused is not Visual visual ||
                       !visual.IsAttachedToVisualTree() || (FocusIsInList() && !userMoved);
            if (!lost) return;

            var key = _focusedRowKey;
            _focusedRowKey = null;
            (FocusTargetOfRow(key) ?? ListTarget() ?? SearchBox).Focus();
        }

        /// <summary>The control of the row of the application with the key in the list that shows, or null.</summary>
        private Control? FocusTargetOfRow(string? key)
        {
            if (key == null || _viewModel == null) return null;

            var list = SizeMapList.IsVisible ? SizeMapList : ProgramList;
            var index = -1;
            for (var i = 0; i < list.ItemCount; i++)
            {
                var item = list.Items[i];
                var row = item as ApplicationRowViewModel ?? (item as SizeBarViewModel)?.Row;
                if (row?.SameApplicationKey != key) continue;
                index = i;
                break;
            }

            if (index < 0) return null;
            list.ScrollIntoView(index);
            return list.ContainerFromIndex(index);
        }

        private void OnFlowPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // The controls of the new step are shown after the bindings ran, so the focus moves afterwards.
            if (e.PropertyName == nameof(UninstallFlowViewModel.Step))
            {
                Dispatcher.UIThread.Post(MoveFocusForFlowStep, DispatcherPriority.Background);
                Dispatcher.UIThread.Post(() => ScrollBarAutomation.Refresh(this), DispatcherPriority.Background);
            }
        }

        /// <summary>
        ///     Keeps the keyboard focus inside the uninstall flow while it is open: on the button that changes
        ///     nothing. The focus returns to the program list when the flow closes.
        /// </summary>
        private void MoveFocusForFlowStep()
        {
            if (_viewModel == null) return;

            if (!_viewModel.Flow.IsOpen)
            {
                (ListTarget() ?? SearchBox).Focus();
                return;
            }

            var button = _viewModel.Flow.CanClose ? FlowCloseButton : FlowCancelButton;
            if (button.IsEffectivelyVisible && button.IsEffectivelyEnabled) button.Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || e.Key != Key.Escape || _viewModel == null) return;

            // Escape closes a dialog of the list and changes nothing
            if (_viewModel.ActiveDialog is { } listDialog)
            {
                listDialog.CancelCommand.Execute(null);
                e.Handled = true;
                return;
            }

            // Escape closes a dialog of a command. It does not end the wait for a program that runs.
            var dialog = _viewModel.Dialog;
            if (dialog.IsOpen)
            {
                if (dialog.CanClose) dialog.Close();
                else if (!dialog.IsBusy) dialog.Cancel();
                else return;
                e.Handled = true;
                return;
            }

            if (!_viewModel.Flow.IsOpen)
            {
                // Escape stops a search for an application by window, folder or file
                if (_viewModel.IsLookingUp)
                {
                    _viewModel.CancelLookup();
                    e.Handled = true;
                }
                return;
            }

            // Escape closes a step that only shows a choice or a result. It does not stop an uninstall that runs.
            var flow = _viewModel.Flow;
            if (flow.CanClose) flow.Close();
            else if (flow.IsConfirm || flow.IsLeftovers) flow.Cancel();
            else return;
            e.Handled = true;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == WindowStateProperty && change.GetOldValue<WindowState>() == WindowState.Normal
                && change.GetNewValue<WindowState>() != WindowState.Normal)
            {
                SnapshotNormalState();
            }
            else if (change.Property == ClientSizeProperty || change.Property == WindowStateProperty)
            {
                TrackNormalSize();
                if (change.Property == WindowStateProperty) TrackNormalPosition();
            }
        }
        /// <summary>Puts the density level on the application. The views take the sizes with DynamicResource, so no restart is needed.</summary>
        private void ApplyDensity()
        {
            if (_viewModel == null || Application.Current == null) return;
            AppDensity.Apply(Application.Current, _viewModel.Density);
        }

        /// <summary>
        ///     Puts the text size on the application and the style class of the level on the window. The views take the type
        ///     ramp with DynamicResource, so no restart is needed. The class lets the labels of the settings wrap on as many
        ///     lines as the text needs.
        /// </summary>
        private void ApplyTextSize()
        {
            if (_viewModel == null || Application.Current == null) return;
            AppTextSize.Apply(Application.Current, _viewModel.TextSize);
            foreach (var level in Enum.GetValues<TextSizeLevel>())
            {
                var name = AppTextSize.ClassOf(level);
                if (name != null) Classes.Set(name, level == _viewModel.TextSize);
            }
        }

        /// <summary>Puts the icon size of the rows on the application. The rows take the size with DynamicResource, so no restart is needed.</summary>
        private void ApplyIconSize()
        {
            if (_viewModel == null || Application.Current == null) return;
            AppIconSize.Apply(Application.Current, _viewModel.IconSize);
        }

        private void ApplyTheme()
        {
            if (_viewModel == null || Application.Current == null) return;

            // A contrast theme of Windows comes before this choice. See AppTheme.
            AppTheme.Choose(Application.Current, _viewModel.SelectedTheme.Value switch
            {
                ThemeChoice.Light => ThemeVariant.Light,
                ThemeChoice.Dark => ThemeVariant.Dark,
                _ => ThemeVariant.Default
            });
        }

        /// <summary>
        ///     Asks Windows for Mica when the user wants it. Windows gives it or not, and Fluent2Backdrop sets the class
        ///     "mica" on the window only while Windows gives it and no contrast theme is on. Without the class the
        ///     window has the solid background.
        /// </summary>
        private void ApplyMaterial()
        {
            TransparencyLevelHint = _viewModel?.UseMica ?? false
                ? new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.None }
                : new[] { WindowTransparencyLevel.None };
        }

        /// <summary>
        ///     A group header is an item of the list. The class "header" gives it the header style: no focus, no
        ///     pointer input and no row outline. The list reuses a container for another item, so each use sets the class.
        /// </summary>
        private void OnProgramContainerPrepared(object? sender, ContainerPreparedEventArgs e)
        {
            e.Container.Classes.Set("header", e.Container.DataContext is GroupHeaderViewModel);
        }

        /// <summary>The title of a group of the help page is an item with the class "header", as in the program list.</summary>
        private void OnHelpContainerPrepared(object? sender, ContainerPreparedEventArgs e)
        {
            e.Container.Classes.Set("header", e.Container.DataContext is HelpHeader);
        }

        /// <summary>One page of the properties shows at a time. The chip takes the state of its page again after a click.</summary>
        private void OnPageChipCheckedChanged(object? sender, RoutedEventArgs e)
        {
            if (sender is not ToggleButton chip || chip.DataContext is not PropertyPageViewModel page) return;
            if (chip.IsChecked == page.IsActive) return;

            Dispatcher.UIThread.Post(() =>
            {
                if (chip.DataContext is PropertyPageViewModel current)
                    chip.SetCurrentValue(ToggleButton.IsCheckedProperty, current.IsActive);
            });
        }

        /// <summary>
        ///     One quick filter is active at a time, and the view model decides which. A click changes the state of
        ///     the chip before the view model answers, so the chip takes the state of its filter again afterwards.
        ///     A click on the active chip then leaves it on.
        /// </summary>
        private void OnChipCheckedChanged(object? sender, RoutedEventArgs e)
        {
            if (sender is not ToggleButton chip || chip.DataContext is not FilterChipViewModel filter) return;
            if (chip.IsChecked == filter.IsActive) return;

            Dispatcher.UIThread.Post(() =>
            {
                if (chip.DataContext is FilterChipViewModel current)
                    chip.SetCurrentValue(ToggleButton.IsCheckedProperty, current.IsActive);
            });
        }
    }
}
