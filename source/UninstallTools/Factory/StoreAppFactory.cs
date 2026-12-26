/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using Klocman.Native;
using StoreApps;
using Klocman.Tools;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    public class StoreAppFactory : IIndependantUninstallerFactory
    {
        private static string HelperPath { get; } = Path.Combine(UninstallToolsGlobalConfig.AssemblyLocation, @"StoreAppHelper.exe");
        private static bool IsHelperAvailable() => File.Exists(HelperPath);

        public static string GetPowerShellRemoveCommand(string fullName)
        {
            return $"Remove-AppxPackage -package {fullName} -confirm:$false";
        }

        /// <summary>
        /// Convert supplied store app entries to power shell uninstall commands. Non-store app entries are ignored.
        /// A package name with a line break would be more than one line of the script, so its command is not written:
        /// a comment line names the application in its place.
        /// </summary>
        public static string[] ToPowerShellRemoveCommands(IEnumerable<ApplicationUninstallerEntry> appEntries)
        {
            return appEntries.Where(x => x.UninstallerKind == UninstallerType.StoreApp)
                .Select(x => UninstallScriptExport.PowerShellLineOrSkip(GetPowerShellRemoveCommand(x.Comment), x.Comment, x.DisplayName))
                .ToArray();
        }

        /// <summary>
        /// Problems found during the last scan, for example a timeout. Empty if the last scan was complete.
        /// </summary>
        public static IReadOnlyList<string> LastScanMessages { get; private set; } = Array.Empty<string>();

        public IList<ApplicationUninstallerEntry> GetUninstallerEntries(
            ListGenerationProgress.ListGenerationCallback progressCallback)
        {
            var results = new List<ApplicationUninstallerEntry>();
            if (!IsHelperAvailable())
            {
                ApplicationUninstallerFactory.ReportSourceFailure(nameof(StoreAppFactory), "StoreAppHelper.exe is missing, Store apps are not listed");
                return results;
            }

            var scan = StoreAppScan.Scan(UninstallToolsGlobalConfig.ScanStoreAppsAllUsers, UninstallToolsGlobalConfig.ScanStoreAppComponents, args => FactoryTools.RunHelper(HelperPath, args, FactoryTools.DefaultHelperTimeout));
            LastScanMessages = scan.Messages;
            if (scan.Incomplete != null)
                ApplicationUninstallerFactory.ReportSourceFailure(nameof(StoreAppFactory), "The list of Store apps is incomplete: " + scan.Incomplete);

            var windowsPath = WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_WINDOWS);

            var includeComponents = UninstallToolsGlobalConfig.ScanStoreAppComponents;
            foreach (var package in scan.Packages.Where(p => IsListed(p, includeComponents)))
            {
                var blockedBecause = RemovalPlanner.Plan(package.FullName, RemovalScope.AllUsers, scan.Packages, null).Reason;
                var result = CreateEntry(package, HelperPath, windowsPath, Directory.Exists, blockedBecause);
                result.StorePackage = package;
                if (result.InstallDate == default && result.InstallLocation != null)
                    result.InstallDate = Directory.GetCreationTime(result.InstallLocation);

                if (File.Exists(package.LogoPath))
                {
                    try
                    {
                        result.DisplayIcon = package.LogoPath;
                        result.IconBitmap = DrawingTools.IconFromImage(new Bitmap(package.LogoPath));
                    }
                    catch
                    {
                        result.DisplayIcon = null;
                        result.IconBitmap = null;
                    }
                }

                results.Add(result);
            }

            return results;
        }

        /// <summary>
        /// Command line that removes one package. The helper refuses packages that must not be removed.
        /// </summary>
        internal static string BuildRemoveCommand(string helperPath, string fullName, RemovalScope scope, bool deprovision = false)
        {
            var command = $"\"{helperPath}\" remove --full-name \"{fullName}\" --scope {(scope == RemovalScope.AllUsers ? "all" : "user")}";
            return deprovision && scope == RemovalScope.AllUsers ? command + " --deprovision" : command;
        }

        /// <summary>
        /// Make the entry remove the package with the given scope. Does nothing for other entries.
        /// </summary>
        /// <param name="deprovision">Also stop Windows from installing the app for new users. Only used for all
        /// users and for packages that Windows provisions.</param>
        public static void SetRemovalScope(ApplicationUninstallerEntry entry, RemovalScope scope, bool deprovision = false)
        {
            if (entry.UninstallerKind != UninstallerType.StoreApp) return;
            var command = BuildRemoveCommand(HelperPath, entry.Comment, scope,
                deprovision && entry.StorePackage?.IsProvisioned == true);
            entry.UninstallString = command;
            entry.QuietUninstallString = command;
        }

        /// <summary>
        /// Main packages, and the other kinds if asked for, that Windows reports as usable. Packages that are disabled or not
        /// available are skipped.
        /// </summary>
        internal static bool IsListed(PackageRecord package, bool includeComponents = false)
        {
            return (includeComponents || package.Kind == PackageKind.Main) && !package.IsDisabled && !package.IsNotAvailable;
        }

        /// <summary>
        /// Create an entry from package data. The disk is only touched through <paramref name="directoryExists"/>.
        /// A package whose folder is missing is still listed, without an install location, so that a broken
        /// registration can be removed.
        /// </summary>
        /// <param name="blockedBecause">Result of the removal planner for the package. If null, only the reasons that
        /// depend on the package itself are checked.</param>
        internal static ApplicationUninstallerEntry CreateEntry(PackageRecord package, string helperPath, string windowsPath,
            Func<string, bool> directoryExists, BlockReason? blockedBecause = null)
        {
            var fullName = package.FullName;
            var separatorIndex = fullName.IndexOf("_", StringComparison.Ordinal);
            var uninstallStr = BuildRemoveCommand(helperPath, fullName, RemovalScope.CurrentUser);
            var isProtected = (blockedBecause ?? RemovalPlanner.GetFixedBlock(package)) != BlockReason.None;
            var hasFolder = !string.IsNullOrEmpty(package.InstallPath) && directoryExists(package.InstallPath);
            if (!hasFolder)
                Trace.WriteLine($"Store app {fullName} has no install folder on disk");

            var result = new ApplicationUninstallerEntry
            {
                Comment = fullName,
                CacheIdOverride = fullName,
                RatingId = separatorIndex >= 0 ? fullName.Substring(0, separatorIndex) : fullName,
                UninstallString = uninstallStr,
                QuietUninstallString = uninstallStr,
                RawDisplayName = string.IsNullOrEmpty(package.DisplayName) ? fullName : package.DisplayName,
                DisplayVersion = string.IsNullOrEmpty(package.Version) ? null : package.Version,
                Publisher = package.PublisherDisplayName,
                IsValid = true,
                UninstallerKind = UninstallerType.StoreApp,
                InstallLocation = hasFolder ? package.InstallPath : null,
                IsProtected = isProtected,
                SystemComponent = isProtected
            };

            if (package.InstalledDate.HasValue)
                result.InstallDate = package.InstalledDate.Value.LocalDateTime;

            if (hasFolder && result.InstallLocation.StartsWith(windowsPath, StringComparison.InvariantCultureIgnoreCase))
                result.SystemComponent = true;

            return result;
        }

        public bool IsEnabled() => UninstallToolsGlobalConfig.ScanStoreApps;
        public string DisplayName => Localisation.Progress_AppStores_WinStore;
    }
}