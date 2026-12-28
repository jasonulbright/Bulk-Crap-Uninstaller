using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>What a target of the Hunter is, before any application is looked for.</summary>
    public enum HunterTargetKind
    {
        /// <summary>A program file or a folder. The lookup can start.</summary>
        Program = 0,

        /// <summary>No window is at the place.</summary>
        NoWindow,

        /// <summary>A window of this program. It is never a target.</summary>
        OwnProgram,

        /// <summary>The desktop, the task bar, the file manager or another part of the Windows shell.</summary>
        SystemShell,

        /// <summary>Windows did not give the program file of the window (for example a program with higher rights).</summary>
        Unreadable,

        /// <summary>A call of Windows failed.</summary>
        Failed
    }

    /// <summary>
    ///     The result of the first step of the Hunter: what the user pointed at.
    /// </summary>
    /// <param name="Paths">The program files or folders to look up. Empty unless the kind is <see cref="HunterTargetKind.Program" />.</param>
    /// <param name="Label">The name that the messages use for the target: the program file name, the window title or the dropped name.</param>
    /// <param name="Message">The text for the user when the kind is not <see cref="HunterTargetKind.Program" />.</param>
    public sealed record HunterTarget(HunterTargetKind Kind, IReadOnlyList<string> Paths, string Label, string Message)
    {
        /// <summary>The count of dropped items that the Hunter left out: a shortcut that could not be read, or an item past the limit.</summary>
        public int Skipped { get; init; }

        public bool IsProgram => Kind == HunterTargetKind.Program;
    }

    /// <summary>
    ///     Turns a window, a point or dropped files into a target. The chain for a window is window handle, process,
    ///     program file. It ignores the windows of this program and the windows of the Windows shell, with a message
    ///     for each. It never opens, stops or changes the program of the target.
    /// </summary>
    public sealed class HunterTargetResolver
    {
        /// <summary>Window classes of the desktop and of the task bar. They belong to the shell whatever the program file is.</summary>
        private static readonly string[] ShellClasses =
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland",
            "XamlExplorerHostIslandWindow", "Windows.UI.Core.CoreWindow"
        };

        /// <summary>Programs of the Windows shell. A window of one of them is not an application.</summary>
        private static readonly string[] ShellPrograms =
        {
            "explorer.exe", "sihost.exe", "dwm.exe", "ShellExperienceHost.exe", "StartMenuExperienceHost.exe", "SearchHost.exe",
            "SearchUI.exe", "TextInputHost.exe", "LockApp.exe", "ShellHost.exe", "ApplicationFrameHost.exe", "csrss.exe", "winlogon.exe"
        };

        private readonly IHunterNative _native;
        private readonly int _ownProcessId;
        private readonly string _ownProgramFolder;
        private readonly string _windowsFolder;

        public HunterTargetResolver(IHunterNative native, int ownProcessId, string ownProgramFolder, string windowsFolder)
        {
            _native = native ?? throw new ArgumentNullException(nameof(native));
            _ownProcessId = ownProcessId;
            _ownProgramFolder = ownProgramFolder ?? string.Empty;
            _windowsFolder = windowsFolder ?? string.Empty;
        }

        /// <summary>Reads a shortcut. The value is the target of the shortcut, or null. A test sets its own.</summary>
        public Func<string, string?> ResolveShortcut { get; init; } = path => Klocman.Tools.WindowsTools.ResolveShortcut(path);

        /// <summary>The most dropped items that the Hunter reads. The items after this count are skipped.</summary>
        public const int DropLimit = 64;

        public Func<string, bool> FileExists { get; init; } = File.Exists;

        public Func<string, bool> DirectoryExists { get; init; } = Directory.Exists;

        /// <summary>The window at a point of the screen, in device pixels.</summary>
        public HunterTarget FromPoint(int x, int y)
        {
            HunterWindowInfo? window;
            try
            {
                window = _native.WindowAt(x, y);
            }
            catch (Exception ex) when (ex is HunterNativeException or System.ComponentModel.Win32Exception)
            {
                return Fail(string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Failed, ex.Message));
            }

            return window == null ? new HunterTarget(HunterTargetKind.NoWindow, Array.Empty<string>(), string.Empty, Strings.Hunter_NoWindow) : FromWindow(window);
        }

        /// <summary>A window that is known: the handle, the process and the program file are already read.</summary>
        public HunterTarget FromWindow(HunterWindowInfo window)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));

            var title = string.IsNullOrWhiteSpace(window.Title) ? string.Empty : window.Title.Trim();
            if (window.ProcessId == _ownProcessId)
                return Ignored(HunterTargetKind.OwnProgram, title, Strings.Hunter_OwnWindow);

            // The frame of a Store application, with no window of the real application in it: this is not a shell window
            if (window.IsUnresolvedStoreWindow)
                return Ignored(HunterTargetKind.Unreadable, title, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_StoreWindow, string.IsNullOrEmpty(title) ? window.ClassName : title));

            if (string.IsNullOrWhiteSpace(window.ImagePath))
            {
                var reason = string.IsNullOrWhiteSpace(window.ImageError) ? string.Empty : window.ImageError!;
                // A window of the desktop or of the task bar belongs to the shell even when its file cannot be read
                if (ShellClasses.Contains(window.ClassName, StringComparer.Ordinal))
                    return Ignored(HunterTargetKind.SystemShell, title, Strings.Hunter_ShellWindow);
                return Ignored(HunterTargetKind.Unreadable, title, string.Format(CultureInfo.CurrentCulture, Strings.Hunter_Unreadable,
                    string.IsNullOrEmpty(title) ? window.ClassName : title, reason));
            }

            return FromProgramFile(window.ImagePath!, window.ClassName, title);
        }

        /// <summary>A program file, for example one that the user picked from the list of windows.</summary>
        public HunterTarget FromProgramFile(string file, string className = "", string title = "")
        {
            if (string.IsNullOrWhiteSpace(file)) return Fail(Strings.Hunter_NoTarget);

            var name = SafeFileName(file);
            if (IsOwn(file)) return Ignored(HunterTargetKind.OwnProgram, name, Strings.Hunter_OwnWindow);
            if (ShellClasses.Contains(className, StringComparer.Ordinal) || IsShellProgram(file))
                return Ignored(HunterTargetKind.SystemShell, name, Strings.Hunter_ShellWindow);

            return new HunterTarget(HunterTargetKind.Program, new[] { file }, string.IsNullOrEmpty(name) ? title : name, string.Empty);
        }

        /// <summary>
        ///     Files and folders that the user dropped on the Hunter. A shortcut stands for its target. The Hunter reads
        ///     at most <see cref="DropLimit" /> items. A shortcut that cannot be read is skipped, and the other items
        ///     continue. The call reads files, so a caller starts it away from the thread of the window.
        /// </summary>
        public HunterTarget FromPaths(IReadOnlyList<string> paths, CancellationToken cancellationToken = default)
        {
            if (paths == null || paths.Count == 0) return Fail(Strings.Hunter_NoTarget);

            var result = new List<string>();
            string? firstOwn = null;
            string? firstShell = null;
            string? firstProblem = null;
            var skipped = 0;
            var items = paths.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
            if (items.Count > DropLimit)
            {
                skipped += items.Count - DropLimit;
                items = items.Take(DropLimit).ToList();
            }

            foreach (var dropped in items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = dropped.Trim().Trim('"');
                if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && FileExists(path))
                {
                    try
                    {
                        var target = ResolveShortcut(path);
                        if (string.IsNullOrWhiteSpace(target))
                        {
                            skipped++;
                            firstProblem ??= string.Format(CultureInfo.CurrentCulture, Strings.Hunter_ShortcutNoTarget, SafeFileName(path));
                            continue;
                        }

                        path = target!;
                    }
                    catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or IOException or UnauthorizedAccessException or InvalidCastException)
                    {
                        skipped++;
                        firstProblem ??= string.Format(CultureInfo.CurrentCulture, Strings.Hunter_ShortcutFailed, SafeFileName(path), ex.Message);
                        continue;
                    }
                }

                if (IsOwn(path)) firstOwn ??= path;
                else if (IsShellProgram(path)) firstShell ??= path;
                else result.Add(path);
            }

            if (result.Count == 0)
            {
                if (firstOwn != null) return Ignored(HunterTargetKind.OwnProgram, SafeFileName(firstOwn), Strings.Hunter_OwnWindow);
                if (firstShell != null) return Ignored(HunterTargetKind.SystemShell, SafeFileName(firstShell), Strings.Hunter_ShellWindow);
                return Fail(firstProblem ?? Strings.Hunter_NoTarget);
            }

            return new HunterTarget(HunterTargetKind.Program, result, SafeFileName(result[0]), string.Empty) { Skipped = skipped };
        }

        private bool IsOwn(string path)
        {
            if (_ownProgramFolder.Length == 0) return false;
            try
            {
                var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_ownProgramFolder));
                var full = Path.GetFullPath(path);
                return full.Equals(folder, StringComparison.OrdinalIgnoreCase)
                       || full.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }

        private bool IsShellProgram(string file)
        {
            if (_windowsFolder.Length == 0) return false;
            try
            {
                var full = Path.GetFullPath(file);
                var windows = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_windowsFolder));
                if (!full.StartsWith(windows + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return false;
                // The shell programs are files of the Windows folder, and the Windows shell packages are in SystemApps
                return ShellPrograms.Contains(Path.GetFileName(full), StringComparer.OrdinalIgnoreCase)
                       || full.StartsWith(Path.Combine(windows, "SystemApps") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }

        private static string SafeFileName(string path)
        {
            try
            {
                var name = Path.GetFileName(path.TrimEnd('\\', '/'));
                return string.IsNullOrEmpty(name) ? path : name;
            }
            catch (ArgumentException)
            {
                return path;
            }
        }

        private static HunterTarget Ignored(HunterTargetKind kind, string label, string message)
        {
            return new HunterTarget(kind, Array.Empty<string>(), label, message);
        }

        private static HunterTarget Fail(string message)
        {
            return new HunterTarget(HunterTargetKind.Failed, Array.Empty<string>(), string.Empty, message);
        }
    }
}
