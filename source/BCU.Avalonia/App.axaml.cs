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
                IListFilterService listFilters;
                IApplicationActions actions;
                IWindowPicker windowPicker;
                IStartupSystem startupSystem;
                if (Program.UsesFakeServices)
                {
                    // The built-in data never reaches the engine: the uninstall of such an application is acted out.
                    // It also writes no settings file.
                    var data = Program.UseDemoData ? FakeApplicationSource.CreateDemoData() : FakeApplicationSource.CreateSampleData();
                    source = new FakeApplicationSource(data);
                    uninstallService = new FakeUninstallService();
                    settings = new InMemorySettingsStore();
                    tools = new FakeApplicationTools();
                    // The filters test the built-in data with the code of the engine. They read nothing from the computer.
                    listFilters = new UninstallListFilterService();
                    // No program starts, no script is written and the list of windows is a fixed list
                    actions = new FakeApplicationActions { Known = data };
                    windowPicker = new FakeWindowPicker();
                    // The built-in startup entries are a fixed list. Nothing of the computer is read or changed.
                    startupSystem = new FakeStartupSystem();
                }
                else
                {
                    var session = new EngineSession();
                    source = new EngineApplicationSource(true, session);
                    uninstallService = new EngineUninstallService(session);
                    settings = new JsonSettingsStore();
                    tools = new EngineApplicationTools(session);
                    listFilters = new UninstallListFilterService(session);
                    actions = new EngineApplicationActions(session);
                    windowPicker = new SystemWindowPicker();
                    startupSystem = new EngineStartupSystem();
                }

                var filePicker = new WindowFilePicker();
                var viewModel = new MainWindowViewModel(source, uninstallService, settings, tools, actions, windowPicker, listFilters, filePicker, startupSystem);
                // The Hunter reads the window under the crosshair with the calls of Windows, also with the built-in data
                viewModel.ConfigureHunter(new SystemHunterNative());
                var window = new MainWindow { DataContext = viewModel };
                filePicker.Owner = window;
                if (Program.UseDemoData)
                    window.Title = string.Format(CultureInfo.CurrentCulture, Strings.App_TitleDemo, Strings.App_Title);
                desktop.MainWindow = window;
                // The window is gone: the process must end too, also when the message loop or a thread waits
                Program.WorkRunning = () => window.IsWorkRunning;
                window.ClosingGuardFactory = busy => ShutdownGuard.ForProcess(0, ShutdownGuard.ClosingGrace, busy);
                window.Closed += (_, _) => ShutdownGuard.ForProcess(0, ShutdownGuard.DefaultGrace, () => window.IsWorkRunning).Start();
                _ = viewModel.ReloadAsync();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
