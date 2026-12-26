using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using BCU.AvaloniaUI.Properties;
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
                if (Program.UsesFakeServices)
                {
                    // The built-in data never reaches the engine: the uninstall of such an application is acted out.
                    // It also writes no settings file.
                    source = Program.UseDemoData
                        ? new FakeApplicationSource(FakeApplicationSource.CreateDemoData())
                        : new FakeApplicationSource();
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
                var window = new MainWindow { DataContext = viewModel };
                if (Program.UseDemoData)
                    window.Title = string.Format(CultureInfo.CurrentCulture, Strings.App_TitleDemo, Strings.App_Title);
                desktop.MainWindow = window;
                _ = viewModel.ReloadAsync();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
