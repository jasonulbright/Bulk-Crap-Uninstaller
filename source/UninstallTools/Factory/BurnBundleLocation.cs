using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security;
using System.Text.RegularExpressions;
using Klocman.Tools;
using Microsoft.Win32;
using UninstallTools.Junk;

namespace UninstallTools.Factory
{
    /// <summary>
    /// Finds the install location of a WiX Burn bundle. A bundle, for example the installer of Python, has no
    /// <c>InstallLocation</c> in its uninstall key, and its uninstaller is in the package cache. Its packages have a
    /// location, and Burn records each package as a dependency of the bundle. The location of the bundle is the folder that
    /// holds most of the packages, and only a folder that is the location of a package is used.
    /// The packages are removed together with the bundle, so they are not other applications for the leftover scan of the bundle.
    /// </summary>
    public static class BurnBundleLocation
    {
        private const string DependenciesPath = @"SOFTWARE\Classes\Installer\Dependencies";
        private const string DependentsName = "Dependents";

        // "<drive>:\...\Package Cache\{bundle id}\setup.exe"
        private static readonly Regex PackageCacheCommand = new(
            @"\\Package Cache\\(?<id>\{[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\})\\[^\\""]+\.exe",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// A package that Burn recorded for a bundle.
        /// </summary>
        /// <param name="ProductCode">The product code of the package</param>
        /// <param name="OnlyThisBundle">No other bundle or program depends on the package, so it is removed with the bundle</param>
        internal sealed record PackageLink(Guid ProductCode, bool OnlyThisBundle);

        private sealed class BundlePackages
        {
            public List<(ApplicationUninstallerEntry Package, bool OnlyThisBundle)> Packages { get; } = [];
        }

        private static readonly ConditionalWeakTable<ApplicationUninstallerEntry, BundlePackages> PackagesOfBundle = new();

        /// <summary>
        /// Remember the packages of every bundle and set the install location of the bundles that have none.
        /// Other entries are not changed.
        /// </summary>
        public static void Apply(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            Apply(entries, ReadPackageLinks);
        }

        /// <param name="entries">All entries of the scan</param>
        /// <param name="readPackageLinks">Gives the packages that Burn recorded, for each bundle id</param>
        internal static void Apply(IEnumerable<ApplicationUninstallerEntry> entries, Func<ILookup<Guid, PackageLink>> readPackageLinks)
        {
            var all = entries.Where(x => x != null).ToList();
            var bundles = all.Where(x => TryGetBundleId(x, out _)).ToList();
            if (bundles.Count == 0)
                return;

            var links = readPackageLinks();
            var productEntries = all.Where(x => x.BundleProviderKey != Guid.Empty)
                .ToLookup(x => x.BundleProviderKey);

            foreach (var bundle in bundles)
            {
                TryGetBundleId(bundle, out var bundleId);
                var packages = new BundlePackages();
                foreach (var link in links[bundleId].Where(x => x.ProductCode != bundleId))
                {
                    foreach (var package in productEntries[link.ProductCode].Where(x => !ReferenceEquals(x, bundle)))
                        packages.Packages.Add((package, link.OnlyThisBundle));
                }
                PackagesOfBundle.AddOrUpdate(bundle, packages);

                if (!string.IsNullOrWhiteSpace(bundle.InstallLocation))
                    continue;

                var locations = packages.Packages.Select(x => x.Package.InstallLocation)
                    .Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
                if (GetCommonLocation(locations) is { } location)
                {
                    bundle.InstallLocation = location;
                    bundle.InstallLocationDerived = true;
                }
            }
        }

        /// <summary>
        /// The packages that are removed together with the given bundles, so that they are not installed applications
        /// for the leftover scan of the bundles. A package that other software depends on stays installed.
        /// </summary>
        /// <param name="assumeRemoved">
        /// The bundles are not uninstalled yet (a dry run): the packages that only they depend on are taken as gone.
        /// Otherwise a package is gone only when <see cref="UninstallVerifier.VerifyUninstalled" /> shows it.
        /// </param>
        public static IReadOnlyList<ApplicationUninstallerEntry> GetPackagesRemovedWith(IEnumerable<ApplicationUninstallerEntry> removedBundles,
            bool assumeRemoved, UninstallVerifier verifier = null)
        {
            var result = new List<ApplicationUninstallerEntry>();
            foreach (var bundle in removedBundles)
            {
                if (!PackagesOfBundle.TryGetValue(bundle, out var packages))
                    continue;

                foreach (var (package, onlyThisBundle) in packages.Packages)
                {
                    if (onlyThisBundle && (assumeRemoved || UninstallVerifier.VerifyUninstalled(package, verifier) == null))
                        result.Add(package);
                }
            }
            return result;
        }

        /// <summary>
        /// True for an entry that is registered as a bundle: it starts a program in the folder of the bundle in the package
        /// cache, and the name of its uninstall key is the id of the bundle.
        /// </summary>
        internal static bool TryGetBundleId(ApplicationUninstallerEntry entry, out Guid bundleId)
        {
            bundleId = Guid.Empty;
            if (!entry.IsRegistered || string.IsNullOrWhiteSpace(entry.UninstallString) ||
                !Guid.TryParse(entry.RegistryKeyName, out var keyId))
                return false;

            var match = PackageCacheCommand.Match(entry.UninstallString);
            if (!match.Success || !Guid.TryParse(match.Groups["id"].Value, out var cacheId) || cacheId != keyId)
                return false;

            bundleId = keyId;
            return true;
        }

        /// <summary>
        /// The folder that is the location of a package, and holds more than half of the packages that have a location.
        /// A package of another folder, for example a launcher that several versions share, does not count.
        /// </summary>
        /// <returns>Null if there is no such folder, or it is not an existing folder that can belong to one application.</returns>
        /// <param name="environment">The folders that are never the location of one application. The folders of the running system if null.</param>
        internal static string GetCommonLocation(IReadOnlyCollection<string> packageLocations, InstallLocationTrustEnvironment environment = null)
        {
            var folders = packageLocations.Select(Normalize).Where(x => x != null).ToList();
            if (folders.Count == 0)
                return null;

            var best = folders.Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(candidate => new
                {
                    Folder = candidate,
                    Count = folders.Count(x => IsInsideOrSame(candidate, x))
                })
                .OrderByDescending(x => x.Count).ThenBy(x => x.Folder.Length)
                .First();

            if (best.Count * 2 <= folders.Count || PathTools.IsDriveRoot(best.Folder) || !Directory.Exists(best.Folder))
                return null;

            // A program folder, a profile folder or a folder that holds one is shared by many applications
            if (InstallLocationTrustClassifier.IsProtectedFolder(best.Folder, environment ?? InstallLocationTrustEnvironment.Current))
                return null;

            return best.Folder;
        }

        private static string Normalize(string path)
        {
            try
            {
                var trimmed = path?.Trim().Trim('"').Trim();
                if (string.IsNullOrEmpty(trimmed) || !Path.IsPathFullyQualified(trimmed))
                    return null;

                var full = Path.GetFullPath(trimmed);
                var root = Path.GetPathRoot(full);
                return string.Equals(full, root, StringComparison.OrdinalIgnoreCase) ? full : full.TrimEnd('\\');
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }
        }

        private static bool IsInsideOrSame(string folder, string path)
        {
            return string.Equals(folder, path, StringComparison.OrdinalIgnoreCase) ||
                   path.StartsWith(folder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);
        }

        private static ILookup<Guid, PackageLink> ReadPackageLinks()
        {
            var all = new List<(Guid Bundle, PackageLink Link)>();
            foreach (var (hive, view) in new[]
                     {
                         (RegistryHive.CurrentUser, RegistryView.Default),
                         (RegistryHive.LocalMachine, RegistryView.Registry64),
                         (RegistryHive.LocalMachine, RegistryView.Registry32)
                     })
            {
                all.AddRange(ReadPackageLinks(hive, view, DependenciesPath));
            }
            return MergeLinks(all);
        }

        /// <summary>
        /// One link for each bundle and package. The same dependency can be read from several hives and views. A package
        /// is only of one bundle when no hive names another bundle or program as a dependent.
        /// </summary>
        internal static ILookup<Guid, PackageLink> MergeLinks(IEnumerable<(Guid Bundle, PackageLink Link)> links)
        {
            var list = links.ToList();
            var bundlesOfPackage = list.GroupBy(x => x.Link.ProductCode)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Bundle).Distinct().Count());
            return list.GroupBy(x => (x.Bundle, x.Link.ProductCode))
                .Select(g => (g.Key.Bundle, Link: new PackageLink(g.Key.ProductCode,
                    bundlesOfPackage[g.Key.ProductCode] == 1 && g.All(x => x.Link.OnlyThisBundle))))
                .ToLookup(x => x.Bundle, x => x.Link);
        }

        /// <summary>
        /// Burn writes the key of a package below the dependencies, and the bundles that need the package below the
        /// dependents of that key. A key that is not a product code is not a package of the kind that has a location,
        /// for example the key of the bundle itself.
        /// </summary>
        internal static IReadOnlyList<(Guid Bundle, PackageLink Link)> ReadPackageLinks(RegistryHive hive, RegistryView view, string dependenciesPath)
        {
            var result = new List<(Guid, PackageLink)>();
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var dependencies = baseKey.OpenSubKey(dependenciesPath);
                if (dependencies == null)
                    return result;

                foreach (var name in dependencies.GetSubKeyNames())
                {
                    if (!Guid.TryParse(name, out var packageId))
                        continue;

                    using var dependents = dependencies.OpenSubKey(name + '\\' + DependentsName);
                    if (dependents == null)
                        continue;

                    var names = dependents.GetSubKeyNames();
                    foreach (var dependent in names)
                    {
                        if (Guid.TryParse(dependent, out var bundleId))
                            result.Add((bundleId, new PackageLink(packageId, names.Length == 1)));
                    }
                }
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
            {
                // A key that cannot be read gives no packages, and the bundle keeps no location
            }
            return result;
        }
    }
}
