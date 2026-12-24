using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UninstallTools.Factory;
using UninstallTools.Properties;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Gets the package data from WingetHelper.exe, which uses the Windows Package Manager COM API.
    ///     The output of "winget list" is never parsed because its layout depends on the language and the window width.
    /// </summary>
    public class WingetHelperCatalog : IWingetCatalog
    {
        private static readonly TimeSpan InstalledTimeout = TimeSpan.FromSeconds(30);

        // The source data needs the network, so allow more time than for the local query
        private static readonly TimeSpan SourcesTimeout = TimeSpan.FromMinutes(2);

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

        /// <summary>
        ///     The installed packages first, then the source data. If the source data is slow or fails, the
        ///     installed packages are still returned, without package ids.
        /// </summary>
        public IReadOnlyList<WingetPackageInfo> GetInstalledPackages()
        {
            var messages = new List<string>();
            LastMessages = messages;
            if (!File.Exists(_helperPath))
            {
                messages.Add(Localisation.Winget_Scan_HelperMissing);
                return [];
            }

            var queryOutput = Run("/query", InstalledTimeout);
            var packages = WingetHelperProtocol.Parse(queryOutput, out var errors);
            LogErrors(errors);
            if (queryOutput == null || (packages.Count == 0 && errors.Count > 0))
                messages.Add(Localisation.Winget_Scan_QueryFailed);
            if (packages.Count == 0) return packages;

            var sourcesOutput = Run("/sources", SourcesTimeout);
            var sources = WingetHelperProtocol.ParseSources(sourcesOutput, out errors);
            LogErrors(errors);
            if (sourcesOutput == null || (sources.Count == 0 && errors.Count > 0))
                messages.Add(Localisation.Winget_Scan_SourcesFailed);

            var byLocalId = new Dictionary<string, WingetSourceInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in sources)
                byLocalId[source.LocalId] = source;

            foreach (var package in packages)
            {
                if (!string.IsNullOrEmpty(package.LocalId) && byLocalId.TryGetValue(package.LocalId, out var source))
                    package.ApplySource(source);
            }
            return packages;
        }

        /// <inheritdoc />
        public IReadOnlyList<string> LastMessages { get; private set; } = [];

        private string Run(string args, TimeSpan timeout)
        {
            try
            {
                return _runHelper(_helperPath, args, timeout);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                Trace.WriteLine("Failed to run the winget helper: " + ex.Message);
                return null;
            }
        }

        private static void LogErrors(IEnumerable<string> errors)
        {
            foreach (var error in errors)
                Trace.WriteLine("Winget helper: " + error);
        }
    }
}
