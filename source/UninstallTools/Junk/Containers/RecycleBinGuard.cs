using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace UninstallTools.Junk.Containers
{
    /// <summary>
    ///     The shell deletes an item for good, without a warning, when it does not fit into the Recycle Bin of its drive,
    ///     when the drive has no bin, when the bin is turned off, or when a path in the item is too long for the shell.
    ///     Junk is only deleted through the bin, so such an item is refused instead.
    /// </summary>
    internal static class RecycleBinGuard
    {
        /// <summary>
        ///     The shell works with paths of up to MAX_PATH characters.
        /// </summary>
        internal const int ShellPathLimit = 259;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetVolumeNameForVolumeMountPoint(string mountPoint, StringBuilder volumeName, int bufferLength);

        internal static bool CanRecycle(long itemSize, long recycleBinCapacity, bool binDisabled) =>
            !binDisabled && recycleBinCapacity > 0 && itemSize <= recycleBinCapacity;

        internal static bool PathTooLongForShell(int longestPathLength) => longestPathLength >= ShellPathLimit;

        /// <summary>The policy "Do not move deleted files to the Recycle Bin" is set for the machine or the user.</summary>
        internal static bool RecycleBinOffByPolicy(object machineValue, object userValue) =>
            (machineValue is int machine && machine != 0) || (userValue is int user && user != 0);

        /// <summary>
        ///     Get the reason why the item would not be recycled, or null if it can be sent to the Recycle Bin.
        /// </summary>
        internal static string GetRefusalReason(string path, long itemSize, int longestPathLength, bool policyOff, long binCapacity, bool binDisabled,
            RecycleBatch batch = null)
        {
            if (PathTooLongForShell(longestPathLength))
                return $"it holds a path of {ShellPathLimit} characters or more, which the shell may delete for good instead of recycling";
            if (policyOff)
                return "the Recycle Bin is turned off by policy";
            if (!CanRecycle(itemSize, binCapacity, binDisabled))
                return "it can not be moved to the Recycle Bin (too large, or the drive has no bin or the bin is off)";
            if (batch != null && !batch.TryAdd(Path.GetPathRoot(path), itemSize, binCapacity))
                return "together with the items already deleted in this run it would exceed the capacity of the Recycle Bin, and the shell would delete earlier items for good";
            return null;
        }

        /// <exception cref="IOException">The item would be deleted permanently.</exception>
        public static void EnsureCanRecycle(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath) || !Path.IsPathFullyQualified(fullPath)
                || !(File.Exists(fullPath) || Directory.Exists(fullPath)))
                return;

            QueryBin(fullPath, out var capacity, out var disabled);
            var reason = GetRefusalReason(fullPath, SizeOf(fullPath, capacity), LongestPathOf(fullPath), PolicyTurnsBinOff(), capacity, disabled,
                RecycleBatch.Current);
            if (reason != null)
                throw new IOException($"\"{fullPath}\" was not deleted: {reason}. Remove it by hand if that is intended.");
        }

        internal static int LongestPathOf(string path)
        {
            var longest = path.Length;
            if (!Directory.Exists(path))
                return longest;

            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var entry in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
                longest = Math.Max(longest, entry.FullName.Length);
            return longest;
        }

        private static bool PolicyTurnsBinOff()
        {
            const string policy = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
            using var machine = Registry.LocalMachine.OpenSubKey(policy);
            using var user = Registry.CurrentUser.OpenSubKey(policy);
            return RecycleBinOffByPolicy(machine?.GetValue("NoRecycleFiles"), user?.GetValue("NoRecycleFiles"));
        }

        /// <summary>
        ///     Size of the item. A directory is counted only until it is larger than the limit, then the count stops.
        /// </summary>
        private static long SizeOf(string path, long limit)
        {
            if (File.Exists(path))
                return new FileInfo(path).Length;

            long total = 0;
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var file in new DirectoryInfo(path).EnumerateFiles("*", options))
            {
                try { total += file.Length; }
                catch (IOException) { }

                if (total > limit)
                    break;
            }
            return total;
        }

        /// <summary>
        ///     Capacity of the Recycle Bin on the drive of the path. The configured size is used when there is
        ///     one, otherwise a twentieth of the drive, which is below the real default limit.
        /// </summary>
        private static void QueryBin(string path, out long capacity, out bool disabled)
        {
            capacity = 0;
            disabled = false;

            var root = Path.GetPathRoot(path);
            var drive = DriveInfo.GetDrives().FirstOrDefault(d => string.Equals(d.Name, root, StringComparison.OrdinalIgnoreCase));
            if (drive == null || drive.DriveType != DriveType.Fixed)
            {
                // Network and removable drives have no Recycle Bin
                disabled = true;
                return;
            }

            var guid = new StringBuilder(64);
            if (GetVolumeNameForVolumeMountPoint(root, guid, guid.Capacity))
            {
                var name = guid.ToString().TrimEnd('\\').Replace(@"\\?\Volume", string.Empty);
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\" + name);
                if (key?.GetValue("NukeOnDelete") is int nuke && nuke != 0)
                {
                    disabled = true;
                    return;
                }
                if (key?.GetValue("MaxCapacity") is int megabytes && megabytes > 0)
                {
                    capacity = megabytes * 1024L * 1024L;
                    return;
                }
            }

            capacity = drive.TotalSize / 20;
        }
    }
}
