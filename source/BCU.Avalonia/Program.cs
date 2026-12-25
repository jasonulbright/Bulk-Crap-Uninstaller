using System;
using System.Linq;
using Avalonia;

namespace BCU.AvaloniaUI
{
    internal static class Program
    {
        /// <summary>Starts the window with built-in sample data. No scan of the computer runs.</summary>
        internal const string SampleDataSwitch = "--sample-data";

        internal static bool UseSampleData { get; private set; }

        [STAThread]
        public static int Main(string[] args)
        {
            UseSampleData = args.Contains(SampleDataSwitch, StringComparer.OrdinalIgnoreCase);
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
