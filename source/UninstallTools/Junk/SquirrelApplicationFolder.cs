/*
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using Klocman.Tools;
using UninstallTools.Factory;

namespace UninstallTools.Junk
{
    /// <summary>
    /// The folder that Squirrel.Windows makes for one application directly below the local application data folder
    /// of the user. It holds Update.exe, the "packages" folder and one "app-version" folder for each installed version.
    /// </summary>
    public static class SquirrelApplicationFolder
    {
        /// <summary>
        /// Folders directly below the local application data folder that Windows or many applications share.
        /// </summary>
        private static readonly string[] SharedFolderNames =
        [
            "Programs", "Packages", "Microsoft", "Temp", "SquirrelTemp", "Apps", "Application Data", "History",
            "Temporary Internet Files", "VirtualStore", "CrashDumps", "D3DSCache", "ConnectedDevicesPlatform",
            "PlaceholderTileLogoFolder", "Publishers", "Comms", "PeerDistRepub", "Package Cache", "Downloaded Installations"
        ];

        private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        /// <summary>
        /// The folder of the application, or null. The folder is the application's own only if the uninstall command
        /// of the entry starts Update.exe directly inside of it, it is directly below the local application data
        /// folder, and it is not a folder that Windows or other applications share.
        /// Pure string rules, no file system access: see <see cref="IsRealFolder" /> and <see cref="HoldsAnotherApplication" />.
        /// </summary>
        internal static string GetOwnedFolder(ApplicationUninstallerEntry entry, InstallLocationTrustEnvironment env, string localAppData = null)
        {
            if (entry == null || entry.UninstallerKind != UninstallerType.Squirrel)
                return null;

            localAppData ??= LocalAppData;
            var command = !string.IsNullOrWhiteSpace(entry.UninstallString) ? entry.UninstallString : entry.QuietUninstallString;
            if (!SquirrelUninstaller.TryGetApplicationFolder(command, localAppData, out var folder))
                return null;

            // A quiet command that names another folder shows that the entry is not understood
            if (!string.IsNullOrWhiteSpace(entry.QuietUninstallString) && !string.IsNullOrWhiteSpace(entry.UninstallString)
                && SquirrelUninstaller.TryGetApplicationFolder(entry.QuietUninstallString, localAppData, out var quietFolder)
                && !PathTools.PathsEqual(folder, quietFolder))
                return null;

            var name = Path.GetFileName(folder);
            if (string.IsNullOrWhiteSpace(name)
                || SharedFolderNames.Contains(name, StringComparer.OrdinalIgnoreCase)
                || env.ForbiddenNames.Contains(name, StringComparer.OrdinalIgnoreCase))
                return null;

            if (InstallLocationTrustClassifier.IsProtectedFolder(folder, env)
                || env.ProgramRoots.Any(x => PathTools.IsPathAtOrInside(folder, x)))
                return null;

            return folder;
        }

        /// <summary>
        /// False if the folder is a junction or symbolic link, or the path leads to another place when links are
        /// followed. Such a folder holds the files of something else. Reads the file system.
        /// </summary>
        internal static bool IsRealFolder(string ownedFolder)
        {
            try
            {
                var parent = Path.GetDirectoryName(ownedFolder);
                if (parent == null)
                    return false;

                if (File.GetAttributes(ownedFolder).HasFlag(FileAttributes.ReparsePoint))
                    return false;

                var resolved = PathResolver.ResolvePath(ownedFolder);
                var resolvedParent = PathResolver.ResolvePath(parent);
                return resolved != null && resolvedParent != null
                       && string.Equals(resolved, Path.Combine(resolvedParent, Path.GetFileName(ownedFolder)), StringComparison.OrdinalIgnoreCase);
            }
            catch (SystemException)
            {
                return false;
            }
        }

        /// <summary>
        /// True if a folder directly inside holds its own Update.exe, which makes it the folder of another Squirrel
        /// application. Also true when the folder cannot be read. The version and package folders of the
        /// application itself are not looked at. Reads the file system.
        /// </summary>
        internal static bool HoldsAnotherApplication(string ownedFolder)
        {
            try
            {
                foreach (var directory in Directory.EnumerateDirectories(ownedFolder))
                {
                    var name = Path.GetFileName(directory);
                    if (name.StartsWith("app-", StringComparison.OrdinalIgnoreCase) || name.Equals("packages", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (File.Exists(Path.Combine(directory, SquirrelUninstaller.UpdateExeName)))
                        return true;
                }

                return false;
            }
            catch (SystemException)
            {
                return true;
            }
        }
    }
}
