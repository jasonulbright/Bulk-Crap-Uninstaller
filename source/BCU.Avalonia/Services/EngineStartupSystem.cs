using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using BCU.AvaloniaUI.Properties;
using UninstallTools.Startup;
using UninstallTools.Startup.Browser;
using UninstallTools.Startup.Normal;
using UninstallTools.Startup.Service;
using UninstallTools.Startup.Task;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The parts of <see cref="EngineStartupSystem" /> that read the computer, change it or start a program.
    ///     A test replaces all of them, so a test never reaches the registry, the task scheduler, the services
    ///     or a startup folder.
    /// </summary>
    internal sealed class StartupSeams
    {
        /// <summary>The entries of every kind, as the Windows Forms startup manager reads them.</summary>
        public Func<IEnumerable<StartupEntryBase>> ReadEntries { get; init; } = StartupManager.GetAllStartupItems;

        /// <summary>Shows the registry key, the task scheduler or the startup folder of an entry.</summary>
        public Action<StartupEntryBase> ShowEntryLocation { get; init; } = entry => StartupManager.OpenStartupEntryLocations(new[] { entry });

        /// <summary>
        ///     Reads the state of an entry. For a service this asks WMI, so a test replaces it. It throws when the
        ///     state cannot be read: the engine gives "enabled" for a task whose state is not readable, and this
        ///     read does not.
        /// </summary>
        public Func<StartupEntryBase, bool> ReadDisabled { get; init; } = ReadState;

        /// <summary>True when the entry is still in its place after a delete.</summary>
        public Func<StartupEntryBase, bool> StillExists { get; init; } = entry => entry.StillExists();

        private static bool ReadState(StartupEntryBase entry)
        {
            if (entry is TaskEntry task)
                return task.TryReadDisabled() ?? throw new InvalidOperationException(Strings.Startup_StateNotReadable);
            return entry.Disabled;
        }

        public Func<string, bool> DirectoryExists { get; init; } = Directory.Exists;

        public string WindowsFolder { get; init; } = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        public Action<ProcessStartInfo> StartProcess { get; init; } = info =>
        {
            using var process = Process.Start(info);
        };
    }

    /// <summary>
    ///     The startup entries of this computer, read and changed with the code of the engine that the Windows
    ///     Forms startup manager uses. The entries of a Windows service are listed only: the window does not
    ///     disable or delete a service.
    /// </summary>
    public sealed class EngineStartupSystem : IStartupSystem
    {
        private readonly StartupSeams _seams;
        private readonly object _gate = new();
        private Dictionary<string, StartupEntryBase> _entries = new();

        public EngineStartupSystem() : this(null)
        {
        }

        internal EngineStartupSystem(StartupSeams? seams)
        {
            _seams = seams ?? new StartupSeams();
        }

        public IReadOnlyList<StartupItem> Load()
        {
            var read = _seams.ReadEntries().Where(x => x != null).ToList();
            var entries = new Dictionary<string, StartupEntryBase>(read.Count);
            var items = new List<StartupItem>(read.Count);
            foreach (var entry in read)
            {
                var id = "e" + (entries.Count + 1).ToString(CultureInfo.InvariantCulture);
                entries.Add(id, entry);
                items.Add(ToItem(id, entry));
            }

            lock (_gate) _entries = entries;
            return items;
        }

        private static StartupKind KindOf(StartupEntryBase entry)
        {
            return entry switch
            {
                TaskEntry => StartupKind.Task,
                BrowserHelperEntry => StartupKind.BrowserHelper,
                ServiceEntry => StartupKind.Service,
                _ => StartupKind.Startup
            };
        }

        private StartupItem ToItem(string id, StartupEntryBase entry)
        {
            var kind = KindOf(entry);
            var service = kind == StartupKind.Service;
            var name = FirstText(entry.ProgramName, entry.EntryLongName, entry.Command);
            var location = FirstText(entry.FullLongName, entry.ParentLongName, entry.ParentShortName);

            // A state that cannot be read is not shown as enabled: the item says that the state is unknown
            var disabled = false;
            var unknown = false;
            try
            {
                disabled = _seams.ReadDisabled(entry);
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                unknown = true;
            }

            return new StartupItem(id, name, kind, entry.Command ?? string.Empty, location, disabled,
                CanChange: !service, CanDelete: !service,
                // A service has no place that the engine shows: its long name is a name and not a path
                CanOpenLocation: !service,
                CanOpenFolder: !string.IsNullOrWhiteSpace(entry.CommandFilePath), StateUnknown: unknown);
        }

        private static string FirstText(params string?[] values)
        {
            return values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? string.Empty;
        }

        private StartupEntryBase? Find(string id)
        {
            lock (_gate) return id != null && _entries.TryGetValue(id, out var entry) ? entry : null;
        }

        public string? SetEnabled(string id, bool enabled)
        {
            var entry = Find(id);
            if (entry == null) return Strings.Startup_Gone;
            if (entry is ServiceEntry) return Strings.Startup_ServiceReadOnly;

            try
            {
                entry.Disabled = !enabled;
                // A task keeps some failures to itself, so its state is read from the task scheduler again.
                // For the other kinds the state is the one that the entry holds after the change.
                return _seams.ReadDisabled(entry) == !enabled ? null : Strings.Startup_NotChanged;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                return Describe(ex);
            }
        }

        public string? Delete(string id)
        {
            var entry = Find(id);
            if (entry == null) return Strings.Startup_Gone;
            if (entry is ServiceEntry) return Strings.Startup_ServiceReadOnly;

            try
            {
                entry.Delete();
                // The entry must be gone: a delete that returns and leaves the entry is a failure
                return _seams.StillExists(entry) ? Strings.Startup_NotDeleted : null;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                return Describe(ex);
            }
        }

        public string? OpenLocation(string id)
        {
            var entry = Find(id);
            if (entry == null) return Strings.Startup_Gone;
            if (entry is ServiceEntry) return Strings.Startup_NoLocation;

            try
            {
                _seams.ShowEntryLocation(entry);
                return null;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                return Describe(ex);
            }
        }

        public string? OpenFolder(string id)
        {
            var entry = Find(id);
            if (entry == null) return Strings.Startup_Gone;

            // The path comes from the registry, a link or a task, so it is checked before the file manager shows it
            string? folder;
            try
            {
                folder = string.IsNullOrWhiteSpace(entry.CommandFilePath) ? null : Path.GetDirectoryName(entry.CommandFilePath);
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                folder = null;
            }

            var checkedFolder = SafeLauncher.CheckFolder(folder, _seams.DirectoryExists, out var problem);
            if (checkedFolder == null) return problem;

            try
            {
                _seams.StartProcess(SafeLauncher.ExplorerStartInfo(checkedFolder, _seams.WindowsFolder));
                return null;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                return Describe(ex);
            }
        }

        /// <summary>
        ///     The engine code of the entries throws many kinds of exception (a missing key, a bad value, a null
        ///     reference in a task). The Windows Forms window catches Exception around each call, and so does this
        ///     adapter. An exception that no code can handle goes on.
        /// </summary>
        private static bool IsFatal(Exception ex)
        {
            return ex is OutOfMemoryException or StackOverflowException or System.Threading.ThreadAbortException
                or AccessViolationException or AppDomainUnloadedException;
        }

        private static string Describe(Exception ex)
        {
            return ex is UnauthorizedAccessException or System.Security.SecurityException
                ? Strings.Startup_AccessDenied + " " + ex.Message
                : ex.Message;
        }
    }
}
