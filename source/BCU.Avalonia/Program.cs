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
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
        }
    }
}
