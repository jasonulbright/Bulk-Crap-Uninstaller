using System;
using System.Globalization;
using System.IO;
using System.Linq;
using StoreApps;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    /// <summary>
    ///     Texts and paths that describe a Store package in the application list.
    /// </summary>
    public static class StoreAppDisplay
    {
        private const string InstalledState = "Installed";

        /// <summary>
        ///     Who has the package installed, seen from the given user. Empty if the scan could not tell.
        /// </summary>
        /// <param name="package">Package to describe. Null gives an empty text.</param>
        /// <param name="currentUserSid">SID of the user that looks at the list.</param>
        public static string GetScopeText(PackageRecord package, string currentUserSid)
        {
            if (package?.Users == null || package.Users.Count == 0) return string.Empty;

            var installedFor = package.Users
                .Where(x => string.Equals(x.State, InstalledState, StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Sid)
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string text;
            if (installedFor.Count == 0)
            {
                text = Localisation.StoreApps_Scope_NotInstalled;
            }
            else if (installedFor.Contains(currentUserSid ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            {
                text = installedFor.Count == 1
                    ? Localisation.StoreApps_Scope_ThisUser
                    : string.Format(CultureInfo.CurrentCulture, Localisation.StoreApps_Scope_ThisUserAndOthers, installedFor.Count - 1);
            }
            else
            {
                text = string.Format(CultureInfo.CurrentCulture, Localisation.StoreApps_Scope_OtherUsers, installedFor.Count);
            }

            return package.IsProvisioned
                ? string.Format(CultureInfo.CurrentCulture, Localisation.StoreApps_Scope_Provisioned, text)
                : text;
        }

        /// <summary>
        ///     Role of the package, for example app or framework. Empty for a null package.
        /// </summary>
        public static string GetPackageTypeText(PackageRecord package)
        {
            if (package == null) return string.Empty;

            string text;
            switch (package.Kind)
            {
                case PackageKind.Framework: text = Localisation.StoreApps_Type_Framework; break;
                case PackageKind.Resource: text = Localisation.StoreApps_Type_Resource; break;
                case PackageKind.Optional: text = Localisation.StoreApps_Type_Optional; break;
                case PackageKind.Bundle: text = Localisation.StoreApps_Type_Bundle; break;
                default: text = Localisation.StoreApps_Type_Main; break;
            }

            return package.IsDevelopmentMode
                ? string.Format(CultureInfo.CurrentCulture, Localisation.StoreApps_Type_DevelopmentMode, text)
                : text;
        }

        /// <summary>
        ///     Folder that holds the data of the package for one user: a folder with the package family name
        ///     directly inside the Packages folder of the user's local application data.
        /// </summary>
        /// <returns>Null if the family name is missing or is not a plain folder name.</returns>
        public static string GetDataFolder(PackageRecord package, string localApplicationData)
        {
            var family = package?.FamilyName;
            if (string.IsNullOrWhiteSpace(family) || string.IsNullOrWhiteSpace(localApplicationData)) return null;

            // The name becomes one path segment. Anything that could leave the Packages folder is refused.
            if (family.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || family.Trim('.', ' ').Length == 0)
                return null;

            return Path.Combine(localApplicationData, "Packages", family);
        }
    }
}
