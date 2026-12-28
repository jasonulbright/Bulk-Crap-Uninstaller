using System;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     A settings store for tests, for the designer and for the sample data switch. It writes no file.
    /// </summary>
    public sealed class InMemorySettingsStore : ISettingsStore
    {
        public InMemorySettingsStore(AppSettings? settings = null)
        {
            Settings = settings ?? new AppSettings();
        }

        /// <summary>The settings that <see cref="Load" /> returns and that the last <see cref="Save" /> wrote.</summary>
        public AppSettings Settings { get; set; }

        public int SaveCount { get; private set; }

        /// <summary>What <see cref="IsFirstRun" /> answers. A test sets it to act out the first run of the program.</summary>
        public bool IsFirstRun { get; set; }

        /// <summary>When true, <see cref="Save" /> keeps nothing and returns false, as a drive that is full does.</summary>
        public bool FailSaves { get; set; }

        public AppSettings Load() => Settings.Sanitized();

        public bool Save(AppSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (FailSaves) return false;

            Settings = settings;
            SaveCount++;
            return true;
        }
    }
}
