using System;
using System.Collections.Generic;
using System.Linq;

namespace UninstallTools.Factory
{
    /// <summary>
    /// Protects the folder of an updater that the products of one vendor share, while such a product is installed.
    /// The updater of several browsers is in "Program Files (x86)\Vendor\Update" and has no uninstall key, while
    /// the browser is in "Program Files\Vendor\Product". The folder scan lists the updater as an application with
    /// no uninstaller, which is removed by deleting its folder. The installed product needs that folder.
    /// The entry stays in the list, because the leftover checks read the list to know which folders, names and
    /// publishers are in use.
    /// </summary>
    public static class SharedUpdaterProtection
    {
        private static readonly string[] UpdaterFolderNames = { "Update", "Updater" };

        /// <summary>
        /// Mark the updater folders of vendors that have a registered application as protected.
        /// </summary>
        public static void MarkProtectedEntries(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            MarkProtectedEntries(entries, UninstallToolsGlobalConfig.GetProgramFilesDirectories(true).Select(x => x.FullName));
        }

        /// <param name="entries">All entries of the scan. Only the unregistered ones can be marked.</param>
        /// <param name="programFilesDirectories">Directories that hold the vendor folders</param>
        internal static void MarkProtectedEntries(IEnumerable<ApplicationUninstallerEntry> entries, IEnumerable<string> programFilesDirectories)
        {
            var all = entries.Where(x => x != null).ToList();
            var roots = programFilesDirectories.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().Replace('/', '\\').TrimEnd('\\'))
                .OrderByDescending(x => x.Length).ToList();

            var vendors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var registered in all.Where(x => x.IsRegistered))
            {
                foreach (var location in new[] { registered.InstallLocation, registered.UninstallerLocation })
                {
                    if (TryGetVendorPath(location, roots, out var vendor, out var below) && !IsUpdaterFolderName(below[0], vendor))
                        vendors.Add(vendor);
                }
            }

            foreach (var entry in all.Where(x => !x.IsRegistered))
            {
                if (TryGetVendorPath(entry.InstallLocation, roots, out var vendor, out var below) &&
                    below.Length == 1 && IsUpdaterFolderName(below[0], vendor) && vendors.Contains(vendor))
                    entry.IsProtected = true;
            }
        }

        private static bool IsUpdaterFolderName(string folderName, string vendor)
        {
            return UpdaterFolderNames.Any(x => folderName.Equals(x, StringComparison.OrdinalIgnoreCase) ||
                                               folderName.Equals(vendor + x, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Split a path below a program files directory into the name of its first folder and the folders below that.
        /// False for a path that is not at least two folders below one of the directories.
        /// </summary>
        private static bool TryGetVendorPath(string path, IEnumerable<string> programFilesRoots, out string vendor, out string[] below)
        {
            vendor = null;
            below = null;
            if (string.IsNullOrWhiteSpace(path))
                return false;

            var trimmed = path.Trim().Trim('"').Replace('/', '\\').TrimEnd('\\');
            foreach (var root in programFilesRoots)
            {
                if (trimmed.Length <= root.Length + 1 || trimmed[root.Length] != '\\' ||
                    !trimmed.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    continue;

                var parts = trimmed.Substring(root.Length + 1).Split('\\', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                    return false;

                vendor = parts[0];
                below = parts.Skip(1).ToArray();
                return true;
            }
            return false;
        }
    }
}
