using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     A top level window that the Hunter found: its handle, the process that owns it and the program file of
    ///     that process. <see cref="ImagePath" /> is null when Windows did not give the file, and then
    ///     <see cref="ImageError" /> says why.
    /// </summary>
    public sealed record HunterWindowInfo(nint Handle, int ProcessId, string Title, string ClassName, string? ImagePath, string? ImageError)
    {
        /// <summary>
        ///     The window is the frame of a Windows Store application, and no window of the real application was found
        ///     in it. The file of the process is then the file of the frame, which is not the application.
        /// </summary>
        public bool IsUnresolvedStoreWindow { get; init; }
    }

    /// <summary>A call of Windows failed. The message is the reason, in words that a person can read.</summary>
    public sealed class HunterNativeException : Exception
    {
        public HunterNativeException(string message) : base(message)
        {
        }

        public HunterNativeException(string message, Exception inner) : base(message, inner)
        {
        }
    }

    /// <summary>
    ///     The calls of Windows that the Hunter needs. They only read. A test uses a fake. The Hunter never
    ///     sends a message to a window of another program, never opens a process for more than the query of its
    ///     file name, and never injects code.
    /// </summary>
    public interface IHunterNative
    {
        /// <summary>
        ///     The top level window under a point of the screen, in device pixels. Null when no window is there.
        ///     A child window (a button, an edit box) gives its top level window.
        /// </summary>
        /// <exception cref="HunterNativeException">Windows did not answer.</exception>
        HunterWindowInfo? WindowAt(int x, int y);

        /// <summary>The same description for a window handle. Null when the window is gone.</summary>
        /// <exception cref="HunterNativeException">Windows did not answer.</exception>
        HunterWindowInfo? Describe(nint handle);
    }

    /// <summary>
    ///     The Windows calls of the Hunter: WindowFromPoint, GetAncestor, GetWindowThreadProcessId and
    ///     QueryFullProcessImageName. Each call has a fixed buffer and no wait. The text of a window is read with
    ///     GetWindowText, which does not send a message to a window that hangs.
    /// </summary>
    public sealed class SystemHunterNative : IHunterNative
    {
        private const uint GetAncestorRoot = 2;
        private const uint ProcessQueryLimitedInformation = 0x1000;
        private const int TextLimit = 512;
        private const int ClassLimit = 256;
        private const int PathStart = 260;
        private const int PathLimit = 32768;
        private const int ErrorInsufficientBuffer = 122;

        /// <summary>The most child windows that are looked at to find the program of a Store application. This bounds the work.</summary>
        internal const int ChildLimit = 512;

        /// <summary>The window class of the frame that hosts the window of a Store application.</summary>
        internal const string StoreFrameClass = "ApplicationFrameWindow";

        public HunterWindowInfo? WindowAt(int x, int y)
        {
            nint handle;
            try
            {
                handle = WindowFromPoint(new Point { X = x, Y = y });
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                throw new HunterNativeException(ex.Message, ex);
            }

            return handle == 0 ? null : Describe(handle);
        }

        public HunterWindowInfo? Describe(nint handle)
        {
            try
            {
                if (handle == 0 || !IsWindow(handle)) return null;

                var root = GetAncestor(handle, GetAncestorRoot);
                if (root == 0) root = handle;

                if (GetWindowThreadProcessId(root, out var processId) == 0 || processId == 0)
                {
                    // The last error can be 0 when the window closed between the calls
                    var code = Marshal.GetLastWin32Error();
                    throw new HunterNativeException(code == 0 ? Strings.Hunter_NoProcess : NativeText(code));
                }

                var className = ReadClass(root);
                var title = ReadTitle(root);
                var owner = (int)processId;
                var unresolved = false;
                // A Store application shows its window in a frame of Windows. The program of the application owns a child window.
                if (string.Equals(className, StoreFrameClass, StringComparison.Ordinal))
                {
                    owner = FindStoreProcess(root, owner);
                    unresolved = owner == (int)processId;
                }

                var path = ReadImagePath(owner, out var error);
                return new HunterWindowInfo(root, owner, title, className, path, error) { IsUnresolvedStoreWindow = unresolved };
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                throw new HunterNativeException(ex.Message, ex);
            }
        }

        private static string ReadClass(nint window)
        {
            var buffer = new StringBuilder(ClassLimit);
            var length = GetClassName(window, buffer, buffer.Capacity);
            return length > 0 ? buffer.ToString(0, Math.Min(length, buffer.Length)) : string.Empty;
        }

        private static string ReadTitle(nint window)
        {
            var buffer = new StringBuilder(TextLimit);
            var length = GetWindowText(window, buffer, buffer.Capacity);
            return length > 0 ? buffer.ToString(0, Math.Min(length, buffer.Length)) : string.Empty;
        }

        private static int FindStoreProcess(nint frame, int frameProcess)
        {
            var found = frameProcess;
            var seen = 0;
            EnumChildWindows(frame, (child, _) =>
            {
                if (++seen > ChildLimit) return false;
                if (GetWindowThreadProcessId(child, out var childProcess) == 0 || childProcess == 0 || (int)childProcess == frameProcess) return true;
                found = (int)childProcess;
                return false;
            }, 0);
            return found;
        }

        private static string? ReadImagePath(int processId, out string? error)
        {
            error = null;
            var process = OpenProcess(ProcessQueryLimitedInformation, false, (uint)processId);
            if (process == 0)
            {
                error = NativeText(Marshal.GetLastWin32Error());
                return null;
            }

            try
            {
                // Most paths are short, so the buffer starts small and grows only when Windows says it is too small
                for (var capacity = PathStart; capacity <= PathLimit; capacity *= 2)
                {
                    var buffer = new StringBuilder(capacity);
                    var size = (uint)buffer.Capacity;
                    if (QueryFullProcessImageName(process, 0, buffer, ref size))
                        return buffer.ToString(0, (int)Math.Min(size, (uint)buffer.Length));

                    var code = Marshal.GetLastWin32Error();
                    if (code != ErrorInsufficientBuffer)
                    {
                        error = NativeText(code);
                        return null;
                    }
                }

                error = NativeText(ErrorInsufficientBuffer);
                return null;
            }
            finally
            {
                CloseHandle(process);
            }
        }

        private static string NativeText(int code) => new Win32Exception(code).Message;

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X;
            public int Y;
        }

        private delegate bool EnumChildProc(nint window, nint parameter);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern nint WindowFromPoint(Point point);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern nint GetAncestor(nint window, uint flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindow(nint window);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, EntryPoint = "GetClassNameW")]
        private static extern int GetClassName(nint window, StringBuilder text, int count);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, EntryPoint = "GetWindowTextW")]
        private static extern int GetWindowText(nint window, StringBuilder text, int count);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumChildWindows(nint parent, EnumChildProc callback, nint parameter);

        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true, EntryPoint = "QueryFullProcessImageNameW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(nint process, uint flags, StringBuilder text, ref uint size);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
    }
}
