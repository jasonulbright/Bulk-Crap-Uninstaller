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

        // The checks that keep an item from being deleted for good live in RecycleBinGuard, which the graphical path uses too
        internal static bool CanRecycle(long itemSize, long recycleBinCapacity, bool binDisabled) =>
            RecycleBinGuard.CanRecycle(itemSize, recycleBinCapacity, binDisabled);

        internal const int ShellPathLimit = RecycleBinGuard.ShellPathLimit;

        internal static bool PathTooLongForShell(int longestPathLength) => RecycleBinGuard.PathTooLongForShell(longestPathLength);

        internal static bool RecycleBinOffByPolicy(object machineValue, object userValue) =>
            RecycleBinGuard.RecycleBinOffByPolicy(machineValue, userValue);

        /// <param name="allowUndo">True sends the item to the Recycle Bin, false deletes it permanently.</param>
        /// <exception cref="IOException">The shell reported an error or the user-less operation was aborted.</exception>
        public static void Delete(string fullPath, bool allowUndo)
        {
            if (string.IsNullOrWhiteSpace(fullPath) || !Path.IsPathFullyQualified(fullPath))
                throw new ArgumentException("A full path is required", nameof(fullPath));

            if (allowUndo)
                RecycleBinGuard.EnsureCanRecycle(fullPath);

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
