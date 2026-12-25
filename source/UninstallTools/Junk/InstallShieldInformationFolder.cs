/*
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using Klocman.Tools;

namespace UninstallTools.Junk
{
    /// <summary>
    /// The setup files that InstallShield keeps for one product, in a folder that is named after the uninstall key of
    /// that product: Program Files\InstallShield Installation Information\{product GUID}. The container folder is
    /// shared by all InstallShield products. Pure string rules, no file system access.
    /// </summary>
    public static class InstallShieldInformationFolder
    {
        public const string ContainerName = "InstallShield Installation Information";

        /// <summary>
        /// True if the path is the setup information folder of this application, and not the container, another
        /// product's folder or something inside of one.
        /// </summary>
        public static bool IsOwnedFolder(ApplicationUninstallerEntry entry, string path)
        {
            var owned = GetOwnedFolder(entry, InstallLocationTrustEnvironment.Current);
            return owned != null && PathTools.PathsEqual(owned, path);
        }

        /// <summary>
        /// The setup information folder of the application, or null. The folder is the application's own only if
        /// the uninstaller is directly inside of it, its name is a GUID that equals the name of the uninstall key,
        /// and its parent is the InstallShield container directly below a program folder.
        /// </summary>
        internal static string GetOwnedFolder(ApplicationUninstallerEntry entry, InstallLocationTrustEnvironment env)
        {
            if (entry == null || entry.UninstallerKind != UninstallerType.InstallShield)
                return null;

            var keyName = entry.RegistryKeyName?.Trim();
            if (string.IsNullOrEmpty(keyName) || !Guid.TryParseExact(keyName, "B", out _))
                return null;

            var uninstaller = entry.UninstallerFullFilename?.Trim().Trim('"').Trim();
            if (string.IsNullOrEmpty(uninstaller))
                return null;

            string folder, container, programRoot;
            try
            {
                if (!Path.IsPathFullyQualified(uninstaller))
                    return null;

                folder = Path.GetDirectoryName(Path.GetFullPath(uninstaller));
                container = Path.GetDirectoryName(folder);
                programRoot = Path.GetDirectoryName(container);
            }
            catch (SystemException)
            {
                return null;
            }

            if (folder == null || container == null || programRoot == null)
                return null;

            if (!string.Equals(Path.GetFileName(folder), keyName, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Path.GetFileName(container), ContainerName, StringComparison.OrdinalIgnoreCase)
                || !env.ProgramRoots.Any(x => PathTools.PathsEqual(x, programRoot)))
                return null;

            return folder;
        }
    }
}
