using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.Styling;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.ViewModels;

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
            Opened += (_, _) => WatchContrast();
            Closed += (_, _) => UnwatchContrast();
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

        /// <summary>True while the system asks for more contrast (a contrast theme of Windows).</summary>
        public bool IsHighContrast { get; private set; }

        private void ApplyColumnRules()
        {
            var rules = ListColumnRules.ForWidth(ClientSize.Width);
            ShowPublisherColumn = rules.ShowPublisher;
            ShowVersionColumn = rules.ShowVersion;
            ShowInstalledColumn = rules.ShowInstalled;
        }

        private void WatchContrast()
        {
            if (PlatformSettings == null) return;

            PlatformSettings.ColorValuesChanged += OnColorValuesChanged;
            ApplyContrast(PlatformSettings.GetColorValues().ContrastPreference == ColorContrastPreference.High);
        }

        private void UnwatchContrast()
        {
            if (PlatformSettings != null) PlatformSettings.ColorValuesChanged -= OnColorValuesChanged;
        }

        private void OnColorValuesChanged(object? sender, PlatformColorValues e)
        {
            ApplyContrast(e.ContrastPreference == ColorContrastPreference.High);
        }

        /// <summary>
        ///     A contrast theme takes the window material away and gives each outline the color of the text. The
        ///     translucent layers of Mica have no fixed contrast to the text.
        /// </summary>
        internal void ApplyContrast(bool highContrast)
        {
            IsHighContrast = highContrast;
            ApplyMaterial();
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

        /// <summary>True when the window draws on the Mica material, false when it draws a solid background.</summary>
        public bool IsMicaActive { get; private set; }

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
                ProgramList.Focus();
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

            // The system reports the material that it really gave to the window. It is not Mica before Windows 11.
            if (change.Property == ActualTransparencyLevelProperty) UpdateMaterialClasses();
            else if (change.Property == ClientSizeProperty || change.Property == WindowStateProperty)
            {
                TrackNormalSize();
                if (change.Property == ClientSizeProperty) ApplyColumnRules();
            }
        }

        private void ApplyTheme()
        {
            if (_viewModel == null || Application.Current == null) return;

            Application.Current.RequestedThemeVariant = _viewModel.SelectedTheme.Value switch
            {
                ThemeChoice.Light => ThemeVariant.Light,
                ThemeChoice.Dark => ThemeVariant.Dark,
                _ => ThemeVariant.Default
            };
        }

        private void ApplyMaterial()
        {
            var wantMica = (_viewModel?.UseMica ?? false) && !IsHighContrast;
            TransparencyLevelHint = wantMica
                ? new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.None }
                : new[] { WindowTransparencyLevel.None };
            UpdateMaterialClasses();
        }

        private void UpdateMaterialClasses()
        {
            // The system can report a material while the XAML of the window is still loading.
            if (Root == null) return;

            IsMicaActive = (_viewModel?.UseMica ?? false) && !IsHighContrast
                           && ActualTransparencyLevel == WindowTransparencyLevel.Mica;
            Root.Classes.Set("mica", IsMicaActive);
            Root.Classes.Set("solid", !IsMicaActive);
            Root.Classes.Set("contrast", IsHighContrast);
        }
    }
}
