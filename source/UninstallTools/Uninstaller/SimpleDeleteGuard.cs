using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Factory.InfoAdders;

namespace UninstallTools.Uninstaller
{
    /// <summary>
    ///     Decides if the folder of an application that has no uninstaller can be deleted as a whole.
    ///     Such an application is removed by deleting its install location with everything in it,
    ///     so a location that holds more than the one application must not be deleted.
    /// </summary>
    public static class SimpleDeleteGuard
    {
        public const string NoFullPathReason =
            "The folder of the application is not a full path, so it was not deleted.";

        public const string LocalShareReason =
            "The folder of the application is given as a share of this computer, so the local folder is not known and it was not deleted.";

        public const string StreamReason =
            "The folder of the application is given with the name of a data stream (a colon after the drive letter), so it was not deleted.";

        public const string DriveRootReason =
            "The folder of the application is the root of a drive or of a share, so it was not deleted.";

        public const string SharedFolderReason =
            "The folder of the application is a folder of Windows or of the user that other applications use, so it was not deleted.";

        public const string LinkReason =
            "The folder of the application is a link to another folder (a junction, a symbolic link or another reparse point), so it was not deleted.";

        public const string UnreadableReason =
            "The content of the folder of the application could not be read, so the folder was not checked and not deleted.";

        public const string ContainerReasonFormat =
            "The folder holds other applications ({0}), so it was not deleted. Delete the folder of the single application by hand.";

        // Folders with these names hold parts of the application that owns the parent folder
        private static readonly HashSet<string> PartNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "addons", "cmd", "common", "components", "crashreporter", "data", "dist", "driver", "drivers", "engine",
            "extensions", "helper", "helpers", "installer", "java", "jre", "launcher", "lib", "libs", "locales",
            "modules", "platform", "platforms", "plugins", "python", "redist", "resources", "runtime", "scripts",
            "sdk", "server", "service", "services", "setup", "shared", "support", "system", "tools", "uninstall",
            "uninstaller", "update", "updater", "util", "utils"
        };

        private static readonly Environment.SpecialFolder[] SharedFolders =
        {
            Environment.SpecialFolder.Windows,
            Environment.SpecialFolder.System,
            Environment.SpecialFolder.SystemX86,
            Environment.SpecialFolder.ProgramFiles,
            Environment.SpecialFolder.ProgramFilesX86,
            Environment.SpecialFolder.CommonProgramFiles,
            Environment.SpecialFolder.CommonProgramFilesX86,
            Environment.SpecialFolder.CommonApplicationData,
            Environment.SpecialFolder.UserProfile,
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.DesktopDirectory,
            Environment.SpecialFolder.MyDocuments
        };

        // "Users", "AppData" and a folder that holds the redirected Desktop, such as the OneDrive folder,
        // hold the folders above and nothing of one application
        private static readonly Environment.SpecialFolder[] ParentsOfSharedFolders =
        {
            Environment.SpecialFolder.UserProfile,
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.DesktopDirectory,
            Environment.SpecialFolder.MyDocuments
        };

        /// <summary>
        ///     Why the folder of the entry is not deleted, or null if the entry is not removed by deleting
        ///     its folder or if the folder can be deleted.
        /// </summary>
        public static string GetRefusalReason(ApplicationUninstallerEntry entry)
        {
            // A game of the Epic Games launcher is removed by deleting its folder too, so it is checked here, with
            // the same callers. Its own rules include the rules below.
            if (entry?.UninstallerKind == UninstallerType.EpicGames)
                return EpicGamesRemoval.GetRefusalReason(entry);

            if (entry == null || entry.UninstallerKind != UninstallerType.SimpleDelete)
                return null;

            return GetRefusalReason(entry.InstallLocation);
        }

        /// <summary>
        ///     Why the folder is not deleted as one application, or null if it can be deleted.
        ///     Never throws. A folder that does not exist gives null, because there is nothing to lose.
        /// </summary>
        public static string GetRefusalReason(string installLocation)
        {
            try
            {
                var location = RemoveDevicePrefix(installLocation?.Trim().Trim('"').Trim().Replace('/', '\\'));
                if (string.IsNullOrEmpty(location))
                    return NoFullPathReason;

                // A share of this computer is another name of a local folder
                if (TryGetLocalShare(location, out var localPath))
                {
                    if (localPath == null)
                        return LocalShareReason;
                    location = localPath;
                }

                // A colon after the drive letter names a data stream of the folder, not another folder
                if (location.IndexOf(':', location.Length > 1 && location[1] == ':' ? 2 : 0) >= 0)
                    return StreamReason;

                // First, because "C:" and "\\" are roots that are not full paths
                if (PathTools.IsDriveRoot(location))
                    return DriveRootReason;

                if (!Path.IsPathFullyQualified(location))
                    return NoFullPathReason;

                // The program that deletes the folder resolves "." and "..", short names and links.
                // Every form of the path that it can end at is compared, not the text of the entry.
                var fullPath = TrimSeparators(TrimSegments(Path.GetFullPath(location)));
                var longPath = GetLongPath(fullPath);
                var forms = new[] { fullPath, longPath, GetLongPath(ResolveLinks(longPath)) };

                if (forms.Any(PathTools.IsDriveRoot))
                    return DriveRootReason;

                var sharedFolders = SharedFolders.Select(Environment.GetFolderPath)
                    .Concat(ParentsOfSharedFolders.Select(x => Path.GetDirectoryName(Environment.GetFolderPath(x))))
                    .Where(x => !string.IsNullOrEmpty(x))
                    .Select(x => GetLongPath(TrimSeparators(Path.GetFullPath(x))))
                    .ToList();
                if (forms.Any(x => sharedFolders.Contains(x, StringComparer.OrdinalIgnoreCase)))
                    return SharedFolderReason;

                var directory = new DirectoryInfo(longPath);
                if (!directory.Exists)
                    return null;

                if (directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    return LinkReason;

                var subdirectories = directory.GetDirectories();
                var applications = subdirectories.Where(x => IsFolderOfOtherApplication(x, directory.Name))
                    .Select(x => x.Name).ToList();

                // An application in the PortableApps layout keeps itself in "App" and "Data". One more
                // application beside these two is then enough to show that the folder is shared.
                var isPortableLayout = HasPortableLayout(subdirectories);
                if (applications.Count >= 2 || (isPortableLayout && applications.Count >= 1))
                {
                    const int shown = 3;
                    var names = string.Join(", ", applications.Take(shown));
                    if (applications.Count > shown)
                        names += ", ...";
                    return string.Format(ContainerReasonFormat, names);
                }

                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException
                                           or ArgumentException or NotSupportedException)
            {
                return UnreadableReason;
            }
        }

        /// <summary>Windows ignores dots and spaces at the end of a folder name: "Folder. ." is "Folder".</summary>
        private static string TrimSegments(string path)
        {
            var root = Path.GetPathRoot(path) ?? string.Empty;
            var segments = path.Substring(root.Length).Split('\\', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.TrimEnd('.', ' ')).Where(x => x.Length > 0);
            return Path.Combine(root, string.Join("\\", segments));
        }

        private static string TrimSeparators(string path)
        {
            return PathTools.IsDriveRoot(path) ? path : path.TrimEnd('\\', '/');
        }

        /// <summary>"\\?\C:\Folder" and "\\.\C:\Folder" name the same folder as "C:\Folder".</summary>
        private static string RemoveDevicePrefix(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;

            foreach (var prefix in new[] { @"\\?\UNC\", @"\\.\UNC\", @"\??\UNC\" })
            {
                if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return @"\\" + path.Substring(prefix.Length);
            }

            foreach (var prefix in new[] { @"\\?\", @"\\.\", @"\??\" })
            {
                if (path.StartsWith(prefix, StringComparison.Ordinal))
                    return path.Substring(prefix.Length);
            }

            return path;
        }

        /// <summary>
        ///     True for a share path whose server is this computer. The local path is set for an
        ///     administrative share of a drive ("\\\\localhost\\C$\\Folder" is "C:\\Folder"), and null for another share.
        /// </summary>
        private static bool TryGetLocalShare(string path, out string localPath)
        {
            localPath = null;
            if (!path.StartsWith(@"\\", StringComparison.Ordinal))
                return false;

            var parts = path.Substring(2).Split('\\', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !IsThisComputer(parts[0]))
                return false;

            if (parts.Length >= 2 && parts[1].Length == 2 && char.IsLetter(parts[1][0]) && parts[1][1] == '$')
                localPath = parts[1][0] + ":\\" + string.Join("\\", parts.Skip(2));
            return true;
        }

        private static bool IsThisComputer(string server)
        {
            var name = server.Trim().TrimEnd('.');
            if (name == "." || name.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("::1", StringComparison.Ordinal) || name.Equals("[::1]", StringComparison.Ordinal) ||
                name.Equals("--1.ipv6-literal.net", StringComparison.OrdinalIgnoreCase) ||
                name.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase))
                return true;

            if (IPAddress.TryParse(name, out var address) && IPAddress.IsLoopback(address))
                return true;

            try
            {
                var properties = IPGlobalProperties.GetIPGlobalProperties();
                var hostName = properties.HostName;
                var fullName = string.IsNullOrEmpty(properties.DomainName) ? hostName : hostName + "." + properties.DomainName;
                return name.Equals(hostName, StringComparison.OrdinalIgnoreCase) ||
                       name.Equals(fullName, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException)
            {
                return false;
            }
        }

        /// <summary>Replaces 8.3 short names with the long names. A path that does not exist stays as it is.</summary>
        private static string GetLongPath(string path)
        {
            try
            {
                var buffer = new StringBuilder(1024);
                var length = GetLongPathName(path, buffer, (uint)buffer.Capacity);
                if (length > buffer.Capacity)
                {
                    buffer = new StringBuilder((int)length + 1);
                    length = GetLongPathName(path, buffer, (uint)buffer.Capacity);
                }

                return length > 0 && length <= buffer.Capacity ? TrimSeparators(buffer.ToString()) : path;
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                return path;
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetLongPathName(string lpszShortPath, StringBuilder lpszLongPath, uint cchBuffer);

        /// <summary>
        ///     The path with every junction and symbolic link on the way replaced by its target.
        /// </summary>
        private static string ResolveLinks(string path)
        {
            var root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root))
                return path;

            var current = root;
            foreach (var segment in path.Substring(root.Length).Split('\\', StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, segment);
                try
                {
                    var directory = new DirectoryInfo(current);
                    if (directory.Exists && directory.LinkTarget != null &&
                        directory.ResolveLinkTarget(true) is { } target)
                        current = TrimSeparators(target.FullName);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                    // The segment stays as it is. The other forms of the path are still compared.
                }
            }

            return current;
        }

        private static bool HasPortableLayout(IEnumerable<DirectoryInfo> subdirectories)
        {
            var names = subdirectories.Select(x => x.Name).ToList();
            return names.Contains("App", StringComparer.OrdinalIgnoreCase) &&
                   names.Contains("Data", StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsFolderOfOtherApplication(DirectoryInfo directory, string parentName)
        {
            var name = directory.Name;
            if (PartNames.Contains(name))
                return false;

            // "Editor32" and "Editor.Updater" in the folder "Editor" are parts of that application
            if (name.Length > parentName.Length && name.StartsWith(parentName, StringComparison.OrdinalIgnoreCase))
            {
                var rest = name.Substring(parentName.Length).TrimStart(' ', '.', '-', '_');
                if (PartNames.Contains(rest) ||
                    AppExecutablesSearcher.BinaryDirectoryNames.Contains(rest, StringComparer.OrdinalIgnoreCase))
                    return false;
            }

            // The same rule that the folder scan uses: "bin" and "x64" are parts, "WinMergePortable" is not
            if (name.StartsWithAny(AppExecutablesSearcher.BinaryDirectoryNames, StringComparison.OrdinalIgnoreCase) &&
                !AppExecutablesSearcher.IsSeparateApplicationName(name))
                return false;

            try
            {
                if (directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    return false;

                return directory.EnumerateFiles("*.exe", SearchOption.TopDirectoryOnly).Any() ||
                       HasPortableLayout(directory.GetDirectories());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                return false;
            }
        }
    }
}
