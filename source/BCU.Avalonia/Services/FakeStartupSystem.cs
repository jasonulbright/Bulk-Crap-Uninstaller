using System;
using System.Collections.Generic;
using System.Linq;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The startup entries for tests, for the designer and for the sample data and demo switches. It reads no
    ///     registry, no task and no service, writes nothing and starts no program. It keeps in a list what it was
    ///     asked to do.
    /// </summary>
    public sealed class FakeStartupSystem : IStartupSystem
    {
        private readonly List<StartupItem> _items;

        public FakeStartupSystem() : this(CreateSampleItems())
        {
        }

        public FakeStartupSystem(IEnumerable<StartupItem> items)
        {
            _items = (items ?? throw new ArgumentNullException(nameof(items))).ToList();
        }

        /// <summary>The ids of the entries that were enabled or disabled, with the state that was asked for.</summary>
        public List<(string Id, bool Enabled)> Changes { get; } = new();

        public List<string> Deleted { get; } = new();
        public List<string> OpenedLocations { get; } = new();
        public List<string> OpenedFolders { get; } = new();
        public int Loads { get; private set; }

        /// <summary>When set, a load fails with this exception.</summary>
        public Exception? LoadFailure { get; set; }

        /// <summary>The ids of the entries that refuse a change, a delete or a look, with the reason.</summary>
        public Dictionary<string, string> Refusals { get; } = new();

        public IReadOnlyList<StartupItem> Load()
        {
            Loads++;
            if (LoadFailure != null) throw LoadFailure;
            return _items.ToList();
        }

        public string? SetEnabled(string id, bool enabled)
        {
            Changes.Add((id, enabled));
            if (Refusals.TryGetValue(id, out var reason)) return reason;

            var index = _items.FindIndex(x => x.Id == id);
            if (index < 0) return Strings.Startup_Gone;
            if (!_items[index].CanChange) return Strings.Startup_ServiceReadOnly;
            _items[index] = _items[index] with { IsDisabled = !enabled };
            return null;
        }

        public string? Delete(string id)
        {
            if (Refusals.TryGetValue(id, out var reason)) return reason;

            var index = _items.FindIndex(x => x.Id == id);
            if (index < 0) return Strings.Startup_Gone;
            if (!_items[index].CanDelete) return Strings.Startup_ServiceReadOnly;
            Deleted.Add(id);
            _items.RemoveAt(index);
            return null;
        }

        public string? OpenLocation(string id)
        {
            if (Refusals.TryGetValue(id, out var reason)) return reason;
            OpenedLocations.Add(id);
            return null;
        }

        public string? OpenFolder(string id)
        {
            if (Refusals.TryGetValue(id, out var reason)) return reason;
            OpenedFolders.Add(id);
            return null;
        }

        /// <summary>Entries of every kind, some of them disabled, for the sample data switch and for the tests.</summary>
        public static List<StartupItem> CreateSampleItems()
        {
            return new List<StartupItem>
            {
                new("s1", "Contoso Sync", StartupKind.Startup, @"""C:\Program Files\Contoso\sync.exe"" /background", @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run",
                    false, true, true, true, true),
                new("s2", "Fabrikam Updater", StartupKind.Startup, @"""C:\Program Files\Fabrikam\update.exe"" --check", @"HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run",
                    true, true, true, true, true),
                new("s3", "Northwind Backup", StartupKind.Task, @"C:\Tools\Northwind\backup.exe", @"Task Scheduler\Northwind Backup",
                    false, true, true, true, true),
                new("s4", "Adatum Toolbar", StartupKind.BrowserHelper, @"C:\Program Files\Adatum\toolbar.dll", @"HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Explorer\Browser Helper Objects",
                    false, true, true, true, true),
                new("s5", "Tailspin Agent", StartupKind.Service, @"""C:\Program Files\Tailspin\agent.exe""", @"Services\TailspinAgent",
                    false, false, false, false, true)
            };
        }
    }
}
