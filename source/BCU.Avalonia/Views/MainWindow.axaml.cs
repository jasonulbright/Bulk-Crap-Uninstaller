using System;
using System.ComponentModel;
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

        private MainWindowViewModel? _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            DataContextChanged += (_, _) => AttachViewModel(DataContext as MainWindowViewModel);
            Closing += OnClosing;
            // Mica when Windows gives it, and the class "mica" on the window while it shows. See Themes/Fluent2.
            Fluent2Backdrop.Apply(this);
            // The first focus is on the list, or on the search box while the list is empty. It is never on a button
            // that uninstalls. The focus outline shows from the first key on, not when the window opens.
            Opened += (_, _) => (ListTarget() ?? SearchBox).Focus();
            AddHandler(KeyDownEvent, OnRegionKey, RoutingStrategies.Tunnel);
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

        private void OnRegionKey(object? sender, KeyEventArgs e)
        {
            // While the uninstall flow is open the focus stays in its dialog
            if (e.Key != Key.F6 || _viewModel == null || _viewModel.Flow.IsOpen) return;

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

        private void ApplyColumnRules()
        {
            var rules = ListColumnRules.ForWidth(ListCard.Bounds.Width);
            ShowPublisherColumn = rules.ShowPublisher;
            ShowVersionColumn = rules.ShowVersion;
            ShowInstalledColumn = rules.ShowInstalled;
        }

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

            _viewModel?.CancelLoad();
            SaveWindowState();
        }

        /// <summary>The size of the window while it was not maximized. A maximized window reports the size of the screen.</summary>
        private Size _normalSize;

        private void TrackNormalSize()
        {
            if (WindowState == WindowState.Normal && ClientSize.Width > 0 && ClientSize.Height > 0)
                _normalSize = ClientSize;
        }

        private void SaveWindowState()
        {
            if (_viewModel == null) return;

            TrackNormalSize();
            var size = _normalSize.Width > 0 ? _normalSize : new Size(Width, Height);
            // A minimized window opens in its normal state the next time
            _viewModel.SetWindowState(size.Width, size.Height, WindowState == WindowState.Maximized);
        }

        /// <summary>Gives the window the saved size. A size below the smallest size of the window is raised to it.</summary>
        private void ApplyWindowState()
        {
            if (_viewModel == null) return;

            if (_viewModel.WindowWidth is { } width && _viewModel.WindowHeight is { } height)
            {
                Width = System.Math.Max(width, MinWidth);
                Height = System.Math.Max(height, MinHeight);
            }
            if (_viewModel.IsWindowMaximized) WindowState = WindowState.Maximized;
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
                _viewModel.PickExportFile = null;
                _viewModel.CopyText = null;
            }
            _viewModel = viewModel;
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;
                _viewModel.Flow.PropertyChanged += OnFlowPropertyChanged;
                _viewModel.CloseRequested += Close;
                _viewModel.PickExportFile = PickExportFileAsync;
                _viewModel.CopyText = CopyTextAsync;
            }

            ApplyTheme();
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

        private Task CopyTextAsync(string text)
        {
            var clipboard = Clipboard ?? throw new System.InvalidOperationException(Strings.Copy_NoClipboard);
            return clipboard.SetTextAsync(text);
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.SelectedTheme)) ApplyTheme();
            else if (e.PropertyName == nameof(MainWindowViewModel.UseMica)) ApplyMaterial();
        }

        private void OnFlowPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // The controls of the new step are shown after the bindings ran, so the focus moves afterwards.
            if (e.PropertyName == nameof(UninstallFlowViewModel.Step))
                Dispatcher.UIThread.Post(MoveFocusForFlowStep, DispatcherPriority.Background);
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
            if (e.Handled || e.Key != Key.Escape || _viewModel == null || !_viewModel.Flow.IsOpen) return;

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

            if (change.Property == ClientSizeProperty || change.Property == WindowStateProperty)
            {
                TrackNormalSize();
            }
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
