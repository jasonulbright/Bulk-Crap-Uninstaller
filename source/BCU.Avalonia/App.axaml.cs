using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Fluent2;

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
            // A contrast theme of Windows gives the third variant of the theme. See Themes/Fluent2.
            AppTheme.Start(this);

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                // Transitions only when Windows shows animations. A test session has no desktop lifetime and no transitions.
                Fluent2Motion.Apply(this, typeof(App).Assembly.GetName().Name!);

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
                // The window is gone: the process must end too, also when the message loop or a thread waits
                window.Closed += (_, _) => ShutdownGuard.ForProcess(0).Start();
                _ = viewModel.ReloadAsync();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
