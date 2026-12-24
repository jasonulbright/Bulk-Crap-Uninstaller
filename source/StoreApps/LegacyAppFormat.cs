using System.Collections.Generic;
using System.Linq;
using Klocman;

namespace StoreApps
{
    /// <summary>
    /// The original line based helper output: one "Name: value" line per field, an empty line between apps.
    /// Kept so that older and newer builds of the main application and the helper can be mixed.
    /// </summary>
    public static class LegacyAppFormat
    {
        /// <summary>
        /// Packages that the original output listed: usable main packages whose manifest could be read.
        /// </summary>
        public static IEnumerable<PackageRecord> SelectListed(IEnumerable<PackageRecord> packages)
        {
            return packages.Where(p => p.Kind == PackageKind.Main && !p.IsDisabled && !p.IsNotAvailable && p.HasManifest);
        }

        /// <summary>
        /// Rebuild a package from the fields of one entry of the line based output.
        /// Returns null if the entry has no full name.
        /// </summary>
        public static PackageRecord Parse(IReadOnlyDictionary<string, string> fields)
        {
            if (!fields.TryGetValue("FullName", out var fullName) || string.IsNullOrEmpty(fullName))
                return null;

            string Get(string key) => fields.TryGetValue(key, out var value) ? value : null;

            var isProtected = bool.TryParse(Get("IsProtected"), out var parsed) && parsed;
            var installLocation = Get("InstalledLocation");
            return new PackageRecord
            {
                FullName = fullName,
                Name = fullName.Contains('_') ? fullName[..fullName.IndexOf('_')] : fullName,
                DisplayName = Get("DisplayName"),
                PublisherDisplayName = Get("PublisherDisplayName"),
                LogoPath = Get("Logo"),
                InstallPath = string.IsNullOrEmpty(installLocation) ? null : installLocation,
                Signature = isProtected ? PackageSignature.System : PackageSignature.Unknown
            };
        }

        public static string Format(PackageRecord package)
        {
            var fields = new List<KeyValuePair<string, object>>
            {
                new("FullName", package.FullName),
                new("DisplayName", package.DisplayName),
                new("PublisherDisplayName", package.PublisherDisplayName ?? ""),
                new("Logo", package.LogoPath),
                new("InstalledLocation", package.InstallPath),
                new("IsProtected", package.Signature == PackageSignature.System)
            };
            return HelperTools.KeyValueListToConsoleOutput(fields);
        }
    }
}
