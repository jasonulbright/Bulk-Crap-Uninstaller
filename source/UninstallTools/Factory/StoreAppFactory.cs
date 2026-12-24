/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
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
        /// </summary>
        public static string[] ToPowerShellRemoveCommands(IEnumerable<ApplicationUninstallerEntry> appEntries)
        {
            return appEntries.Where(x => x.UninstallerKind == UninstallerType.StoreApp)
                .Select(x => GetPowerShellRemoveCommand(x.Comment))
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
            if (!IsHelperAvailable()) return results;

            var scan = StoreAppScan.Scan(args => FactoryTools.RunHelper(HelperPath, args, FactoryTools.DefaultHelperTimeout));
            LastScanMessages = scan.Messages;

            var windowsPath = WindowsTools.GetEnvironmentPath(CSIDL.CSIDL_WINDOWS);

            foreach (var package in scan.Packages)
            {
                if (string.IsNullOrEmpty(package.InstallPath) || !Directory.Exists(package.InstallPath)) continue;

                var result = CreateEntry(package, HelperPath, windowsPath);
                result.InstallDate = Directory.GetCreationTime(package.InstallPath);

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
        /// Create an entry from package data without reading the disk.
        /// </summary>
        internal static ApplicationUninstallerEntry CreateEntry(PackageRecord package, string helperPath, string windowsPath)
        {
            var fullName = package.FullName;
            var separatorIndex = fullName.IndexOf("_", StringComparison.Ordinal);
            var uninstallStr = $"\"{helperPath}\" /uninstall \"{fullName}\"";
            var isProtected = package.Signature == PackageSignature.System;
            var result = new ApplicationUninstallerEntry
            {
                Comment = fullName,
                CacheIdOverride = fullName,
                RatingId = separatorIndex >= 0 ? fullName.Substring(0, separatorIndex) : fullName,
                UninstallString = uninstallStr,
                QuietUninstallString = uninstallStr,
                RawDisplayName = string.IsNullOrEmpty(package.DisplayName) ? fullName : package.DisplayName,
                Publisher = package.PublisherDisplayName,
                IsValid = true,
                UninstallerKind = UninstallerType.StoreApp,
                InstallLocation = package.InstallPath,
                IsProtected = isProtected,
                SystemComponent = isProtected
            };

            if (result.InstallLocation.StartsWith(windowsPath, StringComparison.InvariantCultureIgnoreCase))
                result.SystemComponent = true;

            return result;
        }

        public bool IsEnabled() => UninstallToolsGlobalConfig.ScanStoreApps;
        public string DisplayName => Localisation.Progress_AppStores_WinStore;
    }
}