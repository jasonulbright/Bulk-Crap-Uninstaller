using System;
using System.Collections.Generic;
using System.Linq;
using UninstallTools;

namespace BCU_console
{
    /// <summary>Applies the scan options of the command line to the settings that the scan reads.</summary>
    internal static class ScanConfiguration
    {
        /// <param name="sources">Null for the default sources.</param>
        public static void Apply(SourceSelection sources, CliArguments args)
        {
            sources ??= SourceSelection.Default();
            UninstallToolsGlobalConfig.ScanRegistry = sources.Registry;
            UninstallToolsGlobalConfig.ScanDrives = sources.Drives;
            UninstallToolsGlobalConfig.ScanPreDefined = sources.Predefined;
            UninstallToolsGlobalConfig.ScanSteam = sources.Steam;
            UninstallToolsGlobalConfig.ScanStoreApps = sources.Store;
            UninstallToolsGlobalConfig.ScanOculus = sources.Oculus;
            UninstallToolsGlobalConfig.ScanEpic = sources.Epic;
            UninstallToolsGlobalConfig.ScanWinFeatures = sources.Features;
            UninstallToolsGlobalConfig.ScanWinUpdates = sources.Updates;
            UninstallToolsGlobalConfig.ScanChocolatey = sources.Chocolatey;
            UninstallToolsGlobalConfig.ScanScoop = sources.Scoop;

            // The window keeps these off until the user turns them on, so does the console
            UninstallToolsGlobalConfig.ScanWinget = sources.Winget || (args?.Winget ?? false);
            UninstallToolsGlobalConfig.ScanStoreAppComponents = args?.StoreComponents ?? false;
            UninstallToolsGlobalConfig.ExcludedScanDirectories = (args?.ExcludeDirs ?? new List<string>())
                .Select(x => x.Trim().Trim('"').Trim()).Where(x => x.Length > 0).ToArray();
        }
    }

    /// <summary>Which scanners look for applications.</summary>
    internal sealed class SourceSelection
    {
        public static readonly string[] Names =
            { "registry", "drives", "predefined", "steam", "store", "oculus", "epic", "features", "updates", "chocolatey", "scoop", "winget" };

        public bool Registry { get; set; }
        public bool Drives { get; set; }
        public bool Predefined { get; set; }
        public bool Steam { get; set; }
        public bool Store { get; set; }
        public bool Oculus { get; set; }
        public bool Epic { get; set; }
        public bool Features { get; set; }
        public bool Updates { get; set; }
        public bool Chocolatey { get; set; }
        public bool Scoop { get; set; }

        /// <summary>
        ///     Adds the winget package id, source and newest version to the applications that the other sources find.
        ///     It lists no application of its own. Off unless asked for, like the "Scan winget" setting of the window.
        /// </summary>
        public bool Winget { get; set; }

        /// <summary>What the console scanned before this option existed: everything except Windows updates.</summary>
        public static SourceSelection Default() => new()
        {
            Registry = true, Drives = true, Predefined = true, Steam = true, Store = true, Oculus = true, Epic = true,
            Features = true, Updates = false, Chocolatey = true, Scoop = true
        };

        public static SourceSelection All()
        {
            var result = Default();
            result.Updates = true;
            return result;
        }

        /// <summary>
        ///     "registry,steam" scans exactly those sources. "all" and "default" are also accepted, alone.
        ///     "winget" adds to the sources next to it, and alone it means the default sources and winget.
        /// </summary>
        public static bool TryParse(string text, out SourceSelection selection, out string error)
        {
            selection = null;
            error = null;
            var parts = (text ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                error = "--sources needs at least one source name";
                return false;
            }

            if (parts.Length == 1 && parts[0].Equals("default", StringComparison.OrdinalIgnoreCase))
            {
                selection = Default();
                return true;
            }
            if (parts.Length == 1 && parts[0].Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                selection = All();
                return true;
            }

            var result = new SourceSelection();
            var onlyWinget = true;
            foreach (var part in parts)
            {
                switch (part.ToLowerInvariant())
                {
                    case "registry": result.Registry = true; break;
                    case "drives": result.Drives = true; break;
                    case "predefined": result.Predefined = true; break;
                    case "steam": result.Steam = true; break;
                    case "store": result.Store = true; break;
                    case "oculus": result.Oculus = true; break;
                    case "epic": result.Epic = true; break;
                    case "features": result.Features = true; break;
                    case "updates": result.Updates = true; break;
                    case "chocolatey": result.Chocolatey = true; break;
                    case "scoop": result.Scoop = true; break;
                    case "winget": result.Winget = true; continue;
                    default:
                        error = $"Unknown source \"{part}\" in --sources. Valid sources are: {string.Join(", ", Names)}, all, default";
                        return false;
                }
                onlyWinget = false;
            }

            if (onlyWinget)
            {
                result = Default();
                result.Winget = true;
            }
            selection = result;
            return true;
        }

        public IReadOnlyList<string> Enabled() => new[]
        {
            Registry ? "registry" : null, Drives ? "drives" : null, Predefined ? "predefined" : null,
            Steam ? "steam" : null, Store ? "store" : null, Oculus ? "oculus" : null, Epic ? "epic" : null,
            Features ? "features" : null, Updates ? "updates" : null, Chocolatey ? "chocolatey" : null,
            Scoop ? "scoop" : null, Winget ? "winget" : null
        }.Where(x => x != null).ToList();
    }
}
