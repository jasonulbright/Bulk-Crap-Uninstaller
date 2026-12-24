/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Drawing;
using BrightIdeasSoftware;
using BulkCrapUninstaller.Properties;
using Klocman.Resources;
using UninstallTools;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    internal static class ApplicationListConstants
    {
        public static ApplicationListColors Colors => ApplicationListColors.Get(Settings.Default.MiscColorblind, DarkModeColors.UsesDarkColors);

        /// <summary>
        /// The treemap draws on its own black background and shows no text, so it keeps the light colors.
        /// </summary>
        public static ApplicationListColors TreemapColors => ApplicationListColors.Get(Settings.Default.MiscColorblind, false);

        /// <summary>
        /// Get the text color for a row with the given background color.
        /// Empty means that the row keeps the default text color.
        /// </summary>
        public static Color GetRowTextColor(Color rowBackColor, bool darkList)
        {
            if (!darkList || rowBackColor.IsEmpty) return Color.Empty;
            return DarkModeColors.ReadableTextColor(rowBackColor);
        }

        public static string GetApplicationCertificateText(ApplicationUninstallerEntry entry)
        {
            if (entry == null) return Localisable.Empty;

            if (!Settings.Default.AdvancedTestCertificates)
                return CommonStrings.Unknown;

            var result = entry.IsCertificateValid(true);
            if (!result.HasValue)
                return Localisable.CertificateColumn_NotFound;
            
            return result.Value ? Localisable.CertificateColumn_Verified : Localisable.CertificateColumn_Unverified;
        }

        public static object GetApplicationIntegrityText(ApplicationUninstallerEntry entry)
        {
            if (entry == null) return Localisable.Empty;

            var missingRegistry = entry.IsOrphaned || !entry.IsRegistered;
            var missingUninstaller = !entry.IsValid;

            if (missingRegistry && missingUninstaller)
                return new[] { Localisable.IntegrityColumn_Invalid, Localisable.IntegrityColumn_Unregistered };

            if (missingRegistry)
                return Localisable.IntegrityColumn_Unregistered;

            if (missingUninstaller)
                return Localisable.IntegrityColumn_Invalid;

            return Localisable.IntegrityColumn_Good;
        }

        public static Color GetApplicationBackColor(ApplicationUninstallerEntry entry)
        {
            if (Settings.Default.AdvancedHighlightSpecial)
            {
                if (entry.UninstallerKind == UninstallerType.WindowsFeature)
                    return Colors.WindowsFeatureColor;

                if (entry.UninstallerKind == UninstallerType.StoreApp)
                    return Colors.WindowsStoreAppColor;

                if (entry.IsOrphaned)
                    return Colors.UnregisteredColor;
            }

            if (!entry.IsValid && Settings.Default.AdvancedTestInvalid)
                return Colors.InvalidColor;

            if (Settings.Default.AdvancedTestCertificates)
            {
                var result = entry.IsCertificateValid(true);
                if (result.HasValue)
                    return result.Value
                        ? Colors.VerifiedColor
                        : Colors.UnverifiedColor;
            }

            return Color.Empty;
        }

        public static Color GetApplicationTreemapColor(ApplicationUninstallerEntry entry)
        {
            if (entry.UninstallerKind == UninstallerType.WindowsFeature)
                return TreemapColors.WindowsFeatureColor;

            if (entry.UninstallerKind == UninstallerType.StoreApp)
                return TreemapColors.WindowsStoreAppColor;

            if (entry.IsOrphaned)
                return TreemapColors.UnregisteredColor;

            if (!entry.IsValid)
                return TreemapColors.InvalidColor;

            if (Settings.Default.AdvancedTestCertificates)
            {
                var result = entry.IsCertificateValid(true);
                if (result.HasValue)
                    return result.Value
                        ? TreemapColors.VerifiedColor
                        : TreemapColors.UnverifiedColor;
            }

            return Color.White;
        }
    }
}
