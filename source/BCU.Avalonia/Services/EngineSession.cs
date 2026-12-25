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
                _installed = new List<ApplicationUninstallerEntry>(entries);
                _failures = new List<FactoryFailure>(failures);
            }
        }

        /// <summary>The application with the key of the last scan. False for a key of an earlier scan.</summary>
        public bool TryGet(string id, out ApplicationUninstallerEntry? entry)
        {
            lock (_lock) return _byId.TryGetValue(id ?? string.Empty, out entry);
        }
    }
}
