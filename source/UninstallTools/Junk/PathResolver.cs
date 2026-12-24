using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace UninstallTools.Junk
{
    /// <summary>
    ///     Compares paths by the real folder behind them: extended-length prefixes, administrative shares of
    ///     this machine, short names, links, junctions and subst drives are resolved first.
    /// </summary>
    public static class PathResolver
    {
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
        public static string StripPrefixes(string path)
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

        public static bool IsSameOrInside(string path, string folder) =>
            string.Equals(path, folder, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase);

        /// <summary>True when the two folders are the same, or one is inside the other, after resolving links.</summary>
        public static bool Overlaps(string a, string b)
        {
            var left = ResolvePath(a);
            var right = ResolvePath(b);
            return left != null && right != null && (IsSameOrInside(left, right) || IsSameOrInside(right, left));
        }
    }
}
