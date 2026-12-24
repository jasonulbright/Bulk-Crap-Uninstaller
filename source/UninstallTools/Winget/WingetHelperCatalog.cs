using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UninstallTools.Factory;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Gets the package data from WingetHelper.exe, which uses the Windows Package Manager COM API.
    ///     The output of "winget list" is never parsed because its layout depends on the language and the window width.
    /// </summary>
    public class WingetHelperCatalog : IWingetCatalog
    {
        // Matching the packages with the sources needs the network, so allow more time than for a local query
        private static readonly TimeSpan HelperTimeout = TimeSpan.FromMinutes(2);

        private readonly string _helperPath;
        private readonly Func<string, string, TimeSpan, string> _runHelper;

        public WingetHelperCatalog() : this(DefaultHelperPath, FactoryTools.StartHelperAndReadOutput)
        {
        }

        internal WingetHelperCatalog(string helperPath, Func<string, string, TimeSpan, string> runHelper)
        {
            _helperPath = helperPath;
            _runHelper = runHelper;
        }

        public static string DefaultHelperPath { get; } = Path.Combine(UninstallToolsGlobalConfig.AssemblyLocation, "WingetHelper", "WingetHelper.exe");

        public IReadOnlyList<WingetPackageInfo> GetInstalledPackages()
        {
            if (!File.Exists(_helperPath)) return [];

            string output;
            try
            {
                output = _runHelper(_helperPath, "/query /available", HelperTimeout);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                Trace.WriteLine("Failed to run the winget helper: " + ex.Message);
                return [];
            }

            var packages = WingetHelperProtocol.Parse(output, out var errors);
            foreach (var error in errors)
                Trace.WriteLine("Winget helper: " + error);
            return packages;
        }
    }
}
