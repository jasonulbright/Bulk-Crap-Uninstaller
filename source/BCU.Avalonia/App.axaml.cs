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
                IApplicationSource source;
                IUninstallService uninstallService;
                ISettingsStore settings;
                IApplicationTools tools;
                if (Program.UseSampleData)
                {
                    // The sample data never reaches the engine: the uninstall of a sample application is acted out.
                    // It also writes no settings file.
                    source = new FakeApplicationSource();
                    uninstallService = new FakeUninstallService();
                    settings = new InMemorySettingsStore();
                    tools = new FakeApplicationTools();
                }
                else
                {
                    var session = new EngineSession();
                    source = new EngineApplicationSource(true, session);
                    uninstallService = new EngineUninstallService(session);
                    settings = new JsonSettingsStore();
                    tools = new EngineApplicationTools(session);
                }

                var viewModel = new MainWindowViewModel(source, uninstallService, settings, tools);
                desktop.MainWindow = new MainWindow { DataContext = viewModel };
                _ = viewModel.ReloadAsync();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
