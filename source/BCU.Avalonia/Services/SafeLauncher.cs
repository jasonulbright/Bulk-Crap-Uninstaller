using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Checks a folder or a registry key of an application before another program of Windows shows it. The
    ///     values come from the registry and from package data, so they are not trusted: a value never starts
    ///     as a program and never reaches the shell.
    /// </summary>
    internal static class SafeLauncher
    {
        internal const int MaximumRegistryPathLength = 1024;

        private static readonly string[] RegistryRoots =
        {
            "HKEY_LOCAL_MACHINE", "HKEY_CURRENT_USER", "HKEY_USERS", "HKEY_CLASSES_ROOT", "HKEY_CURRENT_CONFIG"
        };

        /// <summary>
        ///     The folder as a full path on a drive with a letter, or null with the reason. A network path and a
        ///     device path are refused: a look at such a path makes Windows sign in to the computer that the
        ///     value names. The folder must exist, so a path of a file is refused.
        /// </summary>
        public static string? CheckFolder(string? folder, Func<string, bool> directoryExists, out string problem)
        {
            problem = Strings.Open_NoFolder;
            if (string.IsNullOrWhiteSpace(folder)) return null;

            problem = Strings.Open_FolderRefused;
            var trimmed = folder.Trim();
            if (trimmed.Any(char.IsControl) || trimmed.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || trimmed.Contains('"')) return null;
            if (!IsDriveLetterPath(trimmed)) return null;

            string full;
            try
            {
                full = Path.GetFullPath(trimmed);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException
                                           or System.Security.SecurityException)
            {
                return null;
            }
            if (!IsDriveLetterPath(full)) return null;

            problem = Strings.Open_FolderMissing;
            if (!directoryExists(full)) return null;

            problem = string.Empty;
            return full;
        }

        private static bool IsDriveLetterPath(string path)
        {
            return path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' &&
                   (path[2] == '\\' || path[2] == '/');
        }

        /// <summary>
        ///     The start data that shows a checked folder: the file manager by its full path in the Windows
        ///     folder, with the folder as its one argument. The shell does not run, so the folder is never
        ///     started as a program or opened by a file association.
        /// </summary>
        public static ProcessStartInfo ExplorerStartInfo(string checkedFolder, string windowsFolder)
        {
            if (string.IsNullOrEmpty(windowsFolder) || !Path.IsPathFullyQualified(windowsFolder))
                throw new IOException(Strings.Open_NoExplorer);

            // A path in quotes must not end with a backslash: the file manager reads \" as a quote character.
            // The root of a drive keeps its backslash and needs no quotes.
            var root = Path.GetPathRoot(checkedFolder);
            var isRoot = string.Equals(root, checkedFolder, StringComparison.OrdinalIgnoreCase);
            var argument = isRoot
                ? checkedFolder
                : "\"" + checkedFolder.TrimEnd('\\', '/') + "\"";

            return new ProcessStartInfo(Path.Combine(windowsFolder, "explorer.exe"), argument) { UseShellExecute = false };
        }

        internal const int MaximumUrlLength = 2048;

        /// <summary>
        ///     The web address as an absolute http or https address, or null with the reason. The value comes from
        ///     the registry of the application. An address of another kind (a file, a program, a script, a
        ///     protocol of another program) is refused, and so is an address with a user name or a control
        ///     character. The shell then opens only a web page in the browser of the user.
        /// </summary>
        public static string? CheckUrl(string? url, out string problem)
        {
            problem = Strings.Open_NoWebsite;
            if (string.IsNullOrWhiteSpace(url)) return null;

            problem = Strings.Open_WebsiteRefused;
            var trimmed = url.Trim();
            if (trimmed.Length > MaximumUrlLength || trimmed.Any(x => char.IsControl(x) || char.IsWhiteSpace(x) || x == '"' || char.GetUnicodeCategory(x) == System.Globalization.UnicodeCategory.Format)) return null;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)) return null;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return null;
            if (string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo)) return null;

            problem = string.Empty;
            return uri.AbsoluteUri;
        }

        /// <summary>
        ///     The start data that opens a checked web address with the shell. The address starts with http or
        ///     https, so the shell gives it to the browser and starts no file.
        /// </summary>
        public static ProcessStartInfo BrowserStartInfo(string checkedUrl)
        {
            if (CheckUrl(checkedUrl, out var problem) == null) throw new IOException(problem);
            return new ProcessStartInfo(checkedUrl) { UseShellExecute = true };
        }

        /// <summary>The registry key when it is below one of the registry roots of Windows, or null with the reason.</summary>
        public static string? CheckRegistryPath(string? registryPath, out string problem)
        {
            problem = Strings.Open_NoRegistryKey;
            if (string.IsNullOrWhiteSpace(registryPath)) return null;

            problem = Strings.Open_RegistryKeyRefused;
            var trimmed = registryPath.Trim().TrimEnd('\\');
            if (trimmed.Length > MaximumRegistryPathLength || trimmed.Any(char.IsControl)) return null;
            if (!RegistryRoots.Any(x => trimmed.StartsWith(x + "\\", StringComparison.OrdinalIgnoreCase))) return null;

            problem = string.Empty;
            return trimmed;
        }
    }
}
