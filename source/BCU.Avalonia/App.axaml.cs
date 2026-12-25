using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;

namespace BCU.AvaloniaUI
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                IApplicationSource source = Program.UseSampleData
                    ? new FakeApplicationSource()
                    : new EngineApplicationSource();
                var viewModel = new MainWindowViewModel(source);
                desktop.MainWindow = new MainWindow { DataContext = viewModel };
                _ = viewModel.ReloadAsync();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
