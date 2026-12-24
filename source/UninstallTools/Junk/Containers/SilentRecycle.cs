using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace UninstallTools.Junk.Containers
{
    /// <summary>
    ///     Deletes a file or directory through the shell, to the Recycle Bin, without any dialog.
    ///     The Visual Basic file API always shows error dialogs, which block a console program.
    /// </summary>
    internal static class SilentRecycle
    {
        private const uint FO_DELETE = 3;
        private const ushort FOF_SILENT = 0x4;
        private const ushort FOF_NOCONFIRMATION = 0x10;
        private const ushort FOF_ALLOWUNDO = 0x40;
        private const ushort FOF_NOERRORUI = 0x400;

        // SHFILEOPSTRUCT is packed to one byte on 32-bit Windows and naturally aligned on 64-bit Windows
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ShFileOpStruct64
        {
            public IntPtr hwnd;
            public uint wFunc;
            [MarshalAs(UnmanagedType.LPWStr)] public string pFrom;
            [MarshalAs(UnmanagedType.LPWStr)] public string pTo;
            public ushort fFlags;
            public int fAnyOperationsAborted;
            public IntPtr hNameMappings;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszProgressTitle;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        private struct ShFileOpStruct32
        {
            public IntPtr hwnd;
            public uint wFunc;
            [MarshalAs(UnmanagedType.LPWStr)] public string pFrom;
            [MarshalAs(UnmanagedType.LPWStr)] public string pTo;
            public ushort fFlags;
            public int fAnyOperationsAborted;
            public IntPtr hNameMappings;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszProgressTitle;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW")]
        private static extern int ShFileOperation(ref ShFileOpStruct64 operation);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW")]
        private static extern int ShFileOperation(ref ShFileOpStruct32 operation);

        /// <summary>
        ///     The shell deletes an item permanently, without a warning, when it does not fit into the Recycle Bin
        ///     of its drive or when the bin is turned off. A silent call can not ask, so such an item is refused.
        /// </summary>
        internal static bool CanRecycle(long itemSize, long recycleBinCapacity, bool binDisabled) =>
            !binDisabled && recycleBinCapacity > 0 && itemSize <= recycleBinCapacity;

        /// <summary>
        ///     The shell works with paths of up to MAX_PATH characters. Longer ones can be deleted for good, without
        ///     a trip through the Recycle Bin, so an item holding one is refused.
        /// </summary>
        internal const int ShellPathLimit = 259;

        internal static bool PathTooLongForShell(int longestPathLength) => longestPathLength >= ShellPathLimit;

        private static int LongestPath(string path)
        {
            var longest = path.Length;
            if (!Directory.Exists(path))
                return longest;

            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 };
            foreach (var entry in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
                longest = Math.Max(longest, entry.FullName.Length);
            return longest;
        }

        /// <summary>The policy "Do not move deleted files to the Recycle Bin" is set for the machine or the user.</summary>
        internal static bool RecycleBinOffByPolicy(object machineValue, object userValue) =>
            (machineValue is int machine && machine != 0) || (userValue is int user && user != 0);

        private static bool PolicyTurnsBinOff()
        {
            const string policy = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
            using var machine = Registry.LocalMachine.OpenSubKey(policy);
            using var user = Registry.CurrentUser.OpenSubKey(policy);
            return RecycleBinOffByPolicy(machine?.GetValue("NoRecycleFiles"), user?.GetValue("NoRecycleFiles"));
        }

        private static long SizeOf(string path)
        {
            if (File.Exists(path))
                return new FileInfo(path).Length;

            long total = 0;
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var file in new DirectoryInfo(path).EnumerateFiles("*", options))
            {
                try { total += file.Length; }
                catch (IOException) { }
            }
            return total;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetVolumeNameForVolumeMountPoint(string mountPoint, StringBuilder volumeName, int bufferLength);

        /// <summary>
        ///     Capacity of the Recycle Bin on the drive of the path. The configured size is used when there is
        ///     one, otherwise a fifth of the default share of the drive, which is below the real limit.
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

        /// <param name="allowUndo">True sends the item to the Recycle Bin, false deletes it permanently.</param>
        /// <exception cref="IOException">The shell reported an error or the user-less operation was aborted.</exception>
        public static void Delete(string fullPath, bool allowUndo)
        {
            if (string.IsNullOrWhiteSpace(fullPath) || !Path.IsPathFullyQualified(fullPath))
                throw new ArgumentException("A full path is required", nameof(fullPath));

            if (allowUndo && (File.Exists(fullPath) || Directory.Exists(fullPath)))
            {
                if (PathTooLongForShell(LongestPath(fullPath)))
                    throw new IOException($"\"{fullPath}\" holds a path of {ShellPathLimit} characters or more, which the shell may delete for good instead of recycling. It was not deleted.");
                if (PolicyTurnsBinOff())
                    throw new IOException($"The Recycle Bin is turned off by policy (NoRecycleFiles). \"{fullPath}\" was not deleted.");

                QueryBin(fullPath, out var capacity, out var disabled);
                if (!CanRecycle(SizeOf(fullPath), capacity, disabled))
                    throw new IOException($"\"{fullPath}\" can not be moved to the Recycle Bin (too large, or the bin is off for the drive). It was not deleted.");
            }

            // The list is double-null terminated, the marshaller adds the second terminator
            var from = fullPath + "\0";
            var flags = (ushort)(FOF_SILENT | FOF_NOCONFIRMATION | FOF_NOERRORUI | (allowUndo ? FOF_ALLOWUNDO : 0));

            int result;
            int aborted;
            if (IntPtr.Size == 8)
            {
                var op = new ShFileOpStruct64 { wFunc = FO_DELETE, pFrom = from, fFlags = flags };
                result = ShFileOperation(ref op);
                aborted = op.fAnyOperationsAborted;
            }
            else
            {
                var op = new ShFileOpStruct32 { wFunc = FO_DELETE, pFrom = from, fFlags = flags };
                result = ShFileOperation(ref op);
                aborted = op.fAnyOperationsAborted;
            }

            if (result != 0)
                throw new IOException($"The shell could not delete \"{fullPath}\" (error 0x{result:X})");
            if (aborted != 0)
                throw new IOException($"The deletion of \"{fullPath}\" was aborted");
        }
    }
}
