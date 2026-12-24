using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Finds winget.exe without looking in the current directory. BCU runs elevated, so a winget.exe
    ///     in the working folder must never be started.
    ///     The signature of the file is not checked: the per-user file is an app execution alias, which has no
    ///     Authenticode signature of its own.
    /// </summary>
    public static class WingetPathResolver
    {
        public const string FileName = "winget.exe";

        /// <summary>
        ///     Full path of winget.exe, or null if it is not installed.
        /// </summary>
        public static string Resolve()
        {
            return Resolve(
                Environment.GetEnvironmentVariable("LOCALAPPDATA"),
                Environment.GetEnvironmentVariable("PATH"),
                Environment.CurrentDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                File.Exists,
                GetDirectories);
        }

        /// <summary>
        ///     Order: the per-user App Installer alias, the PATH entries (without the current directory and
        ///     without relative entries), the per-machine App Installer package.
        /// </summary>
        internal static string Resolve(string localAppData, string pathVariable, string currentDirectory,
            string programFiles, Func<string, bool> fileExists, Func<string, string, string[]> getDirectories)
        {
            foreach (var candidate in GetCandidates(localAppData, pathVariable, currentDirectory, programFiles, getDirectories))
            {
                if (fileExists(candidate)) return candidate;
            }
            return null;
        }

        private static IEnumerable<string> GetCandidates(string localAppData, string pathVariable,
            string currentDirectory, string programFiles, Func<string, string, string[]> getDirectories)
        {
            if (IsAbsolute(localAppData))
                yield return Path.Combine(localAppData, "Microsoft", "WindowsApps", FileName);

            var current = Normalize(currentDirectory);
            foreach (var entry in (pathVariable ?? "").Split(';'))
            {
                var directory = entry.Trim().Trim('"');
                if (!IsAbsolute(directory)) continue;

                var normalized = Normalize(directory);
                if (normalized == null || string.Equals(normalized, current, StringComparison.OrdinalIgnoreCase)) continue;

                yield return Path.Combine(normalized, FileName);
            }

            if (IsAbsolute(programFiles))
            {
                var packages = getDirectories(Path.Combine(programFiles, "WindowsApps"), "Microsoft.DesktopAppInstaller_*__8wekyb3d8bbwe");
                // Newest version first. Version numbers are compared as numbers, not as text
                foreach (var package in packages
                             .OrderByDescending(GetPackageVersion)
                             .ThenByDescending(x => x, StringComparer.OrdinalIgnoreCase))
                    yield return Path.Combine(package, FileName);
            }
        }

        /// <summary>
        ///     Version part of a folder named Microsoft.DesktopAppInstaller_&lt;version&gt;_&lt;arch&gt;__&lt;publisher id&gt;.
        ///     A name without a readable version sorts last.
        /// </summary>
        private static Version GetPackageVersion(string package)
        {
            var name = Path.GetFileName((package ?? "").TrimEnd('\\', '/'));
            var parts = name.Split('_');
            return parts.Length > 1 && Version.TryParse(parts[1], out var version) ? version : new Version(0, 0);
        }

        private static bool IsAbsolute(string path)
        {
            return !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path);
        }

        private static string Normalize(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                return Path.GetFullPath(path).TrimEnd('\\', '/');
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static string[] GetDirectories(string parent, string pattern)
        {
            try
            {
                return Directory.GetDirectories(parent, pattern);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }
    }
}
