/*
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Klocman.Tools;
using UninstallTools.Uninstaller;

namespace UninstallTools.Junk
{
    /// <summary>
    /// The setup files that InstallShield keeps for one product, in a folder that is named after the uninstall key of
    /// that product: Program Files\InstallShield Installation Information\{product GUID}. The container folder is
    /// shared by all InstallShield products.
    /// </summary>
    public static class InstallShieldInformationFolder
    {
        public const string ContainerName = "InstallShield Installation Information";

        // InstallScript launches the product setup through a shared runtime. Only the first setup argument is evidence.
        private static readonly Regex LaunchSetup = new(
            """^\s*(?:RunDll32(?:\.exe)?|"RunDll32(?:\.exe)?")\s+(?:[A-Z]:\\[^\s",]*\\Ctor\.dll|"[A-Z]:\\[^",]*\\Ctor\.dll")\s*,\s*LaunchSetup\s+"(?<setup>[^"]+)"(?:\s|$)""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

        internal static bool ReferencesFolder(string command, string folder)
        {
            if (string.IsNullOrEmpty(command))
                return false;
            if (ProcessPathFilter.CommandLineReferencesFolder(command, folder))
                return true;

            // A short path can veto removal, but cannot establish ownership.
            var launch = LaunchSetup.Match(command);
            if (!launch.Success)
                return false;

            var setup = launch.Groups["setup"].Value;
            if (setup.Length < 3 || !char.IsAsciiLetter(setup[0]) || setup[1] != ':' || setup[2] != '\\')
                return false;

            var resolved = PathResolver.ResolvePath(Path.GetDirectoryName(setup));
            return resolved != null && PathTools.PathsEqual(resolved, PathResolver.ResolvePath(folder));
        }

        /// <summary>
        /// True if the path is the setup information folder of this application, and not the container, another
        /// product's folder or something inside of one.
        /// </summary>
        public static bool IsOwnedFolder(ApplicationUninstallerEntry entry, string path) =>
            IsOwnedFolder(entry, path, InstallLocationTrustEnvironment.Current);

        internal static bool IsOwnedFolder(ApplicationUninstallerEntry entry, string path, InstallLocationTrustEnvironment env)
        {
            var owned = GetOwnedFolder(entry, env);
            return owned != null && PathTools.PathsEqual(owned, path) && IsRealFolder(owned);
        }

        /// <summary>
        /// False if the folder or its container is a junction or symbolic link, or the path leads to another place
        /// when links are followed. Such a folder holds the files of something else. Reads the file system.
        /// </summary>
        internal static bool IsRealFolder(string ownedFolder)
        {
            try
            {
                var container = Path.GetDirectoryName(ownedFolder);
                var programRoot = Path.GetDirectoryName(container);
                if (container == null || programRoot == null)
                    return false;

                if (IsLink(ownedFolder) || IsLink(container))
                    return false;

                var resolved = PathResolver.ResolvePath(ownedFolder);
                var resolvedRoot = PathResolver.ResolvePath(programRoot);
                return resolved != null && resolvedRoot != null
                       && string.Equals(resolved, Path.Combine(resolvedRoot, Path.GetFileName(container), Path.GetFileName(ownedFolder)),
                           StringComparison.OrdinalIgnoreCase);
            }
            catch (SystemException)
            {
                return false;
            }
        }

        private static bool IsLink(string path)
        {
            try
            {
                return File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return false;
            }
        }

        /// <summary>
        /// The setup information folder of the application, or null. The folder is the application's own only if
        /// the uninstaller is directly inside of it, its name is a GUID that equals the name of the uninstall key,
        /// and its parent is the InstallShield container directly below a program folder.
        /// Pure string rules, no file system access: links are checked by <see cref="IsRealFolder" />.
        /// </summary>
        internal static string GetOwnedFolder(ApplicationUninstallerEntry entry, InstallLocationTrustEnvironment env)
        {
            if (entry == null || entry.UninstallerKind != UninstallerType.InstallShield)
                return null;

            var keyName = entry.RegistryKeyName?.Trim();
            if (string.IsNullOrEmpty(keyName) || !Guid.TryParseExact(keyName, "B", out _))
                return null;

            var launch = LaunchSetup.Match(entry.UninstallString ?? string.Empty);
            if (launch.Success)
            {
                var setup = launch.Groups["setup"].Value;
                foreach (var root in env.ProgramRoots)
                {
                    if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
                        continue;

                    var product = Path.Combine(root, ContainerName, keyName);
                    if (string.Equals(setup, Path.Combine(product, "setup.exe"), StringComparison.OrdinalIgnoreCase))
                        return product;
                }

                return null;
            }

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
