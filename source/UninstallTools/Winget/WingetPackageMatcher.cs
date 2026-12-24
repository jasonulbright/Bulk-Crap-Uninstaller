using System;
using System.Collections.Generic;
using System.Linq;
using Klocman.Tools;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Joins winget packages to uninstaller entries. A package is matched only by an exact product code
    ///     or by an install location that belongs to one entry and one package. Names are never compared.
    /// </summary>
    public static class WingetPackageMatcher
    {
        /// <summary>
        ///     Remove the winget data from the entries. The data comes from the current scan only, so values that
        ///     were restored from an earlier scan must not survive.
        /// </summary>
        public static void Clear(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            foreach (var entry in entries)
            {
                entry.WingetId = null;
                entry.WingetSource = null;
                entry.WingetAvailableVersion = null;
                entry.WingetInstallerType = null;
            }
        }

        /// <returns>Number of entries that were matched.</returns>
        public static int Apply(IEnumerable<ApplicationUninstallerEntry> entries, IEnumerable<WingetPackageInfo> packages)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            if (packages == null) throw new ArgumentNullException(nameof(packages));

            var entryList = entries.ToList();
            var packageList = packages.Where(x => x != null && !string.IsNullOrEmpty(x.Id)).ToList();
            if (entryList.Count == 0 || packageList.Count == 0) return 0;

            var byProductCode = new Dictionary<string, WingetPackageInfo>(StringComparer.OrdinalIgnoreCase);
            var ambiguousCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var package in packageList)
            {
                foreach (var code in package.ProductCodes ?? [])
                {
                    if (string.IsNullOrEmpty(code)) continue;
                    if (byProductCode.TryGetValue(code, out var existing) && !ReferenceEquals(existing, package))
                        ambiguousCodes.Add(code);
                    else
                        byProductCode[code] = package;
                }
            }

            var matched = new HashSet<ApplicationUninstallerEntry>();
            var usedPackages = new HashSet<WingetPackageInfo>();
            foreach (var entry in entryList)
            {
                var key = entry.RegistryKeyName;
                if (string.IsNullOrEmpty(key) || ambiguousCodes.Contains(key)) continue;
                if (!byProductCode.TryGetValue(key, out var package)) continue;

                Assign(entry, package);
                matched.Add(entry);
                usedPackages.Add(package);
            }

            // Packages without a product code, for example portable ones, are found by their install location
            var packagesByLocation = GroupByLocation(packageList.Where(x => !usedPackages.Contains(x)), x => x.InstallLocation);
            var entriesByLocation = GroupByLocation(entryList.Where(x => !matched.Contains(x)), x => x.InstallLocation);
            foreach (var pair in entriesByLocation)
            {
                if (pair.Value.Count != 1) continue;
                if (!packagesByLocation.TryGetValue(pair.Key, out var candidates) || candidates.Count != 1) continue;

                Assign(pair.Value[0], candidates[0]);
                matched.Add(pair.Value[0]);
            }

            return matched.Count;
        }

        private static Dictionary<string, List<T>> GroupByLocation<T>(IEnumerable<T> items, Func<T, string> getLocation)
        {
            var result = new Dictionary<string, List<T>>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items)
            {
                var location = NormalizeLocation(getLocation(item));
                if (location == null) continue;

                if (!result.TryGetValue(location, out var list))
                    result[location] = list = [];
                list.Add(item);
            }
            return result;
        }

        private static string NormalizeLocation(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                // A drive root or a shared folder is never the home of one program
                if (PathTools.IsDriveRoot(path)) return null;
                return PathTools.NormalizePath(path).TrimEnd('\\', '/');
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static void Assign(ApplicationUninstallerEntry entry, WingetPackageInfo package)
        {
            entry.WingetId = package.Id;
            entry.WingetSource = package.Source ?? string.Empty;
            entry.WingetAvailableVersion = package.AvailableVersion ?? string.Empty;
            entry.WingetInstallerType = package.InstallerType ?? string.Empty;
        }
    }
}
