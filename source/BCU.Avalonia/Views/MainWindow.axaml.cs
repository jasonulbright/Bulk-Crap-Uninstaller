using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using BCU.AvaloniaUI.ViewModels;

namespace BCU.AvaloniaUI.Views
{
    public partial class MainWindow : Window
    {
        private MainWindowViewModel? _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            DataContextChanged += (_, _) => AttachViewModel(DataContext as MainWindowViewModel);
            Closing += (_, _) => _viewModel?.CancelLoad();
        }

        /// <summary>True when the window draws on the Mica material, false when it draws a solid background.</summary>
        public bool IsMicaActive { get; private set; }

        private void AttachViewModel(MainWindowViewModel? viewModel)
        {
            if (ReferenceEquals(_viewModel, viewModel)) return;

            if (_viewModel != null) _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel = viewModel;
            if (_viewModel != null) _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            ApplyTheme();
            ApplyMaterial();
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.SelectedTheme)) ApplyTheme();
            else if (e.PropertyName == nameof(MainWindowViewModel.UseMica)) ApplyMaterial();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            // The system reports the material that it really gave to the window. It is not Mica before Windows 11.
            if (change.Property == ActualTransparencyLevelProperty) UpdateMaterialClasses();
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
            var wantMica = _viewModel?.UseMica ?? false;
            TransparencyLevelHint = wantMica
                ? new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.None }
                : new[] { WindowTransparencyLevel.None };
            UpdateMaterialClasses();
        }

        private void UpdateMaterialClasses()
        {
            // The system can report a material while the XAML of the window is still loading.
            if (Root == null) return;

            IsMicaActive = (_viewModel?.UseMica ?? false) && ActualTransparencyLevel == WindowTransparencyLevel.Mica;
            Root.Classes.Set("mica", IsMicaActive);
            Root.Classes.Set("solid", !IsMicaActive);
        }
    }
}
