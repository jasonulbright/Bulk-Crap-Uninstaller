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
