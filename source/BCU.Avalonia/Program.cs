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

        [STAThread]
        public static int Main(string[] args)
        {
            ReadSwitches(args);
            var exitCode = BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

            // The engine runs a scan on foreground threads and takes no cancellation token. Such a thread keeps
            // the process alive after the window closes. The scan only reads, so the process can end at once.
            // The window does not close while an uninstall or a removal of leftovers runs. An uninstaller that
            // was left running after a cancel is a process of its own and goes on.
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
