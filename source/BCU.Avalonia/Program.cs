using System;
using System.Linq;
using Avalonia;

namespace BCU.AvaloniaUI
{
    internal static class Program
    {
        /// <summary>Starts the window with built-in sample data. No scan of the computer runs.</summary>
        internal const string SampleDataSwitch = "--sample-data";

        /// <summary>
        ///     Starts the window with a longer built-in list for a look at the layout. Like the sample data switch,
        ///     it runs no scan of the computer and uses the services that change nothing.
        /// </summary>
        internal const string DemoSwitch = "--demo";

        internal static bool UseSampleData { get; private set; }

        internal static bool UseDemoData { get; private set; }

        /// <summary>True when the window shows built-in data and no service reaches the computer.</summary>
        internal static bool UsesFakeServices => UseSampleData || UseDemoData;

        /// <summary>Reads the switches of the command line. A switch is matched as a whole argument.</summary>
        internal static void ReadSwitches(string[] args)
        {
            UseSampleData = args.Contains(SampleDataSwitch, StringComparer.OrdinalIgnoreCase);
            UseDemoData = args.Contains(DemoSwitch, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>True while an uninstall, a removal of leftovers or a command runs. Set by the application.</summary>
        internal static Func<bool>? WorkRunning { get; set; }

        [STAThread]
        public static int Main(string[] args)
        {
            ReadSwitches(args);
            // The language comes before the first window: the texts of a window are read when it is built.
            Services.UiLanguage.ApplySwitch(args);
            var exitCode = BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

            // The engine runs a scan on foreground threads and takes no cancellation token. Such a thread keeps
            // the process alive after the window closes. The scan only reads, so the process can end at once.
            // The window does not close while an uninstall or a removal of leftovers runs. An uninstaller that
            // was left running after a cancel is a process of its own and goes on.
            // An uninstall or a removal that is still in progress is not cut off: the process waits for it. The
            // window does not close while one runs, so this wait is the last protection if work starts anyway.
            // The wait follows the task of the uninstall service. A flag of the window that stays set with no task
            // does not hold the process. The cap is long, and an end by the cap is written to the trace output.
            Services.ExitWait.Wait(WorkRunning, Services.ExitWait.DefaultCap, Services.ExitWait.DefaultPoll, null,
                line => { System.Diagnostics.Trace.TraceError(line); Console.Error.WriteLine(line); });

            Environment.Exit(exitCode);
            return exitCode;
        }

        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
        }
    }
}
