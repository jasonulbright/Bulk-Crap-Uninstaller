using System;
using System.Collections.Generic;
using UninstallTools;
using UninstallTools.Factory;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The applications of the last scan as the engine knows them. The source of applications writes it and
    ///     the uninstall service reads it, so that both work on the same scan.
    /// </summary>
    public sealed class EngineSession
    {
        private readonly object _lock = new();
        private Dictionary<string, ApplicationUninstallerEntry> _byId = new(StringComparer.Ordinal);
        private IReadOnlyList<ApplicationUninstallerEntry> _installed = Array.Empty<ApplicationUninstallerEntry>();
        private IReadOnlyList<FactoryFailure> _failures = Array.Empty<FactoryFailure>();
        private readonly Dictionary<string, ApplicationUninstallerEntry> _found = new(StringComparer.Ordinal);
        private int _foundCount;

        /// <summary>Every application of the last scan.</summary>
        public IReadOnlyList<ApplicationUninstallerEntry> Installed
        {
            get { lock (_lock) return _installed; }
        }

        /// <summary>The sources of applications that the last scan could not read.</summary>
        public IReadOnlyList<FactoryFailure> Failures
        {
            get { lock (_lock) return _failures; }
        }

        internal void SetScan(IReadOnlyList<string> ids, IList<ApplicationUninstallerEntry> entries, IEnumerable<FactoryFailure> failures)
        {
            if (ids.Count != entries.Count) throw new ArgumentException("One key is needed for each application.", nameof(ids));

            var byId = new Dictionary<string, ApplicationUninstallerEntry>(entries.Count, StringComparer.Ordinal);
            for (var i = 0; i < entries.Count; i++)
                byId[ids[i]] = entries[i];

            lock (_lock)
            {
                _byId = byId;
                // An application that a lookup found belongs to the scan that was current then
                _found.Clear();
                _installed = new List<ApplicationUninstallerEntry>(entries);
                _failures = new List<FactoryFailure>(failures);
            }
        }

        /// <summary>The application with the key of the last scan. False for a key of an earlier scan.</summary>
        public bool TryGet(string id, out ApplicationUninstallerEntry? entry)
        {
            lock (_lock) return _byId.TryGetValue(id ?? string.Empty, out entry) || _found.TryGetValue(id ?? string.Empty, out entry);
        }

        /// <summary>
        ///     The key of an application of the last scan, or of an application that <see cref="AddFound" /> got.
        ///     Null for an application that the session does not know.
        /// </summary>
        public string? IdOf(ApplicationUninstallerEntry entry)
        {
            lock (_lock)
            {
                foreach (var pair in _byId)
                    if (ReferenceEquals(pair.Value, entry)) return pair.Key;
                foreach (var pair in _found)
                    if (ReferenceEquals(pair.Value, entry)) return pair.Key;
                return null;
            }
        }

        /// <summary>
        ///     Keeps an application that a lookup by folder found and that the scan does not list. It is not a
        ///     part of <see cref="Installed" />. The next scan drops it.
        /// </summary>
        /// <returns>The key of the application.</returns>
        internal string AddFound(ApplicationUninstallerEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            lock (_lock)
            {
                var id = "found-" + (++_foundCount).ToString(System.Globalization.CultureInfo.InvariantCulture);
                _found[id] = entry;
                return id;
            }
        }
    }
}
