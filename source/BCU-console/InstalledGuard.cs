using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using UninstallTools;
using UninstallTools.Junk.Containers;

namespace BCU_console
{
    /// <summary>
    ///     Decides whether a name, a folder or a registry key could belong to an application that is still
    ///     installed. When in doubt the answer is yes: a wrong "yes" keeps a leftover, a wrong "no" deletes a live file.
    /// </summary>
    internal static class InstalledGuard
    {
        private const int MinimumNameLength = 3;

        /// <summary>Lower case, trimmed, runs of white space collapsed to one space.</summary>
        public static string NormalizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;
            return string.Join(" ", name.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        }

        /// <summary>True when the names are equal, or one contains the other.</summary>
        public static bool NamesOverlap(string a, string b)
        {
            a = NormalizeName(a);
            b = NormalizeName(b);
            if (a.Length == 0 || b.Length == 0)
                return false;
            if (a == b)
                return true;
            return (b.Length >= MinimumNameLength && a.Contains(b, StringComparison.Ordinal)) ||
                   (a.Length >= MinimumNameLength && b.Contains(a, StringComparison.Ordinal));
        }

        /// <summary>
        ///     A folder or key name that is, or starts with, the whole name or publisher of an installed
        ///     application ("Scooter Software" for "Scooter Software Inc.", "Beyond Compare 5" for "Beyond Compare 5").
        /// </summary>
        public static bool NameLooksLike(string segment, string installedName)
        {
            segment = NormalizeName(segment);
            installedName = NormalizeName(installedName);
            if (segment.Length < MinimumNameLength || installedName.Length < MinimumNameLength)
                return false;
            return segment == installedName ||
                   installedName.StartsWith(segment + " ", StringComparison.Ordinal) ||
                   segment.StartsWith(installedName + " ", StringComparison.Ordinal);
        }

        /// <summary>The installed application whose name or publisher overlaps the given name or publisher, if any.</summary>
        public static ApplicationUninstallerEntry FindConflictingApplication(string name, string publisher,
            IEnumerable<ApplicationUninstallerEntry> installed)
        {
            foreach (var app in installed)
            {
                foreach (var given in new[] { name, publisher })
                {
                    if (NamesOverlap(given, app.DisplayName) || NamesOverlap(given, app.Publisher))
                        return app;
                }
            }
            return null;
        }

        // --- paths

        private static readonly ConcurrentDictionary<string, string> ResolveCache = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        ///     The real folder behind a path: no extended-length prefix, administrative shares of this
        ///     machine mapped to the drive, short names expanded, and links, junctions and subst drives followed.
        ///     Returns null for an empty or invalid path.
        /// </summary>
        public static string ResolvePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            return ResolveCache.GetOrAdd(path, ResolveUncached);
        }

        private static string ResolveUncached(string path)
        {
            string full;
            try
            {
                full = Path.GetFullPath(StripPrefixes(path.Trim().Trim('"'))).TrimEnd('\\');
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }

            // Follow links through the longest part of the path that exists
            var existing = full;
            var rest = string.Empty;
            while (existing.Length > 3 && !Directory.Exists(existing) && !File.Exists(existing))
            {
                var parent = Path.GetDirectoryName(existing);
                if (string.IsNullOrEmpty(parent))
                    break;
                rest = existing.Substring(parent.TrimEnd('\\').Length) + rest;
                existing = parent;
            }

            var final = FinalPath(existing);
            return (final == null ? full : final.TrimEnd('\\') + rest).TrimEnd('\\');
        }

        /// <summary>Drops \\?\, \\.\ and \\?\UNC\ prefixes and maps \\localhost\C$ and \\&lt;this machine&gt;\C$ to C:\.</summary>
        internal static string StripPrefixes(string path)
        {
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
                path = @"\\" + path.Substring(8);
            else if (path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal))
                path = path.Substring(4);

            if (path.StartsWith(@"\\", StringComparison.Ordinal))
            {
                var parts = path.Substring(2).Split('\\', 3);
                if (parts.Length >= 2 && IsThisMachine(parts[0]) && parts[1].Length == 2 && parts[1][1] == '$' && char.IsLetter(parts[1][0]))
                    return parts[1][0] + @":\" + (parts.Length == 3 ? parts[2] : string.Empty);
            }
            return path;
        }

        private static bool IsThisMachine(string host) =>
            host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1" || host == "::1" ||
            host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
            uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder buffer, uint length, uint flags);

        private static string FinalPath(string path)
        {
            try
            {
                // FILE_FLAG_BACKUP_SEMANTICS opens directories, no access rights are requested
                using var handle = CreateFile(path, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero);
                if (handle.IsInvalid)
                    return null;

                var buffer = new StringBuilder(1024);
                var length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);
                if (length == 0 || length >= buffer.Capacity)
                    return null;

                var result = buffer.ToString();
                return StripPrefixes(result);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static bool IsSameOrInside(string path, string folder) =>
            string.Equals(path, folder, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase);

        /// <summary>True when the two folders are the same, or one is inside the other, after resolving links.</summary>
        public static bool Overlaps(string a, string b)
        {
            var left = ResolvePath(a);
            var right = ResolvePath(b);
            return left != null && right != null && (IsSameOrInside(left, right) || IsSameOrInside(right, left));
        }

        private static IReadOnlyList<string> _nameRoots;

        /// <summary>
        ///     Folders whose direct children are named after a vendor or a program: the program folders and
        ///     the application data folders. Tests replace the list.
        /// </summary>
        public static IReadOnlyList<string> NameRoots
        {
            get => _nameRoots ??= DefaultNameRoots();
            set => _nameRoots = value;
        }

        private static IReadOnlyList<string> DefaultNameRoots()
        {
            var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var folders = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                string.IsNullOrEmpty(user) ? null : Path.Combine(user, "AppData", "LocalLow"),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
            };
            return folders.Where(x => !string.IsNullOrEmpty(x)).Select(ResolvePath).Where(x => x != null)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        ///     True when the folder is, or is inside, a folder directly under a name root (Program Files, AppData,
        ///     ProgramData, ...) that is named like an installed application or its publisher.
        /// </summary>
        public static bool IsNamedLikeInstalledApplication(string path, IEnumerable<ApplicationUninstallerEntry> installed,
            out string owner)
        {
            owner = null;
            var resolved = ResolvePath(path);
            if (resolved == null)
                return false;

            foreach (var root in NameRoots)
            {
                if (!resolved.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase))
                    continue;

                var first = resolved.Substring(root.Length + 1).Split('\\')[0];
                foreach (var app in installed)
                {
                    if (NameLooksLike(first, app.DisplayName) || NameLooksLike(first, app.Publisher))
                    {
                        owner = app.DisplayName;
                        return true;
                    }
                }
            }
            return false;
        }

        // --- registry

        /// <summary>
        ///     The part of a registry path below HKLM\SOFTWARE or HKCU\SOFTWARE (and Wow6432Node), split in keys.
        ///     Null for a key outside the software hives.
        /// </summary>
        internal static string[] SoftwareSegments(string keyPath)
        {
            if (string.IsNullOrWhiteSpace(keyPath))
                return null;

            var parts = keyPath.Trim().Trim('\\').Split('\\', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !parts[1].Equals("SOFTWARE", StringComparison.OrdinalIgnoreCase))
                return null;

            var skip = 2;
            if (parts.Length > 2 && parts[2].Equals("WOW6432Node", StringComparison.OrdinalIgnoreCase))
                skip = 3;
            return parts.Skip(skip).ToArray();
        }

        /// <summary>
        ///     True when the key is the vendor key or the product key of an installed application, or inside
        ///     one, or a parent of one (HKLM\SOFTWARE\Scooter Software when Scooter Software has an installed program).
        /// </summary>
        public static bool IsVendorOrProductKey(string keyPath, IEnumerable<ApplicationUninstallerEntry> installed,
            out string owner)
        {
            owner = null;
            var segments = SoftwareSegments(keyPath);
            if (segments == null || segments.Length == 0)
                return false;

            // Vendor\Product is the usual layout, so the first two keys name the application
            var named = segments.Take(2).ToList();
            foreach (var app in installed)
            {
                if (named.Any(s => NameLooksLike(s, app.DisplayName) || NameLooksLike(s, app.Publisher)))
                {
                    owner = app.DisplayName;
                    return true;
                }
            }
            return false;
        }

        public static bool IsRegistryKey(IJunkResult junk, out string key)
        {
            key = (junk as RegistryKeyJunk)?.FullRegKeyPath;
            return key != null;
        }
    }
}
