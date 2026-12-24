/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Win32;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    /// <summary>
    /// One registry key that holds the uninstall keys of applications, for example the Uninstall key of HKLM.
    /// </summary>
    internal interface IUninstallKeyRoot
    {
        /// <summary>
        /// Full name of the key, for messages.
        /// </summary>
        string Name { get; }

        bool Is64Bit { get; }

        /// <summary>
        /// Open the key for reading. Throws if the key exists but can not be opened.
        /// </summary>
        /// <returns>False if the key does not exist.</returns>
        bool Open();

        string[] GetSubKeyNames();

        /// <summary>
        /// Open the uninstall key of one application. Throws if the key exists but can not be opened.
        /// </summary>
        /// <returns>Null if the key does not exist any more.</returns>
        RegistryKey OpenSubKey(string name);

        void Close();
    }

    internal sealed class RegistryUninstallKeyRoot : IUninstallKeyRoot
    {
        private readonly RegistryKey _hive;
        private readonly string _path;
        private RegistryKey _key;

        public RegistryUninstallKeyRoot(RegistryKey hive, string path, bool is64Bit)
        {
            _hive = hive;
            _path = path;
            Is64Bit = is64Bit;
        }

        public string Name => _hive.Name + "\\" + _path;

        public bool Is64Bit { get; }

        public bool Open()
        {
            _key = _hive.OpenSubKey(_path, false);
            return _key != null;
        }

        public string[] GetSubKeyNames() => _key.GetSubKeyNames();

        public RegistryKey OpenSubKey(string name) => _key.OpenSubKey(name, false);

        public void Close()
        {
            _key?.Close();
            _key = null;
        }
    }

    /// <summary>
    /// What a registry scan for installed applications could not read.
    /// </summary>
    public sealed class RegistryScanSummary
    {
        public static readonly RegistryScanSummary Empty = new(Array.Empty<string>(), 0);

        public RegistryScanSummary(IReadOnlyList<string> failedKeys, int unreadableEntries)
        {
            FailedKeys = failedKeys ?? Array.Empty<string>();
            UnreadableEntries = unreadableEntries;
        }

        /// <summary>
        /// One message for every key with uninstall keys that could not be opened or listed. All applications
        /// that are registered below such a key are missing from the result.
        /// </summary>
        public IReadOnlyList<string> FailedKeys { get; }

        /// <summary>
        /// Number of uninstall keys of single applications that could not be read. Only these applications are
        /// missing from the result.
        /// </summary>
        public int UnreadableEntries { get; }

        /// <summary>
        /// The text about the unreadable uninstall keys of single applications, or null if there are none.
        /// </summary>
        public string UnreadableEntriesWarning => UnreadableEntries <= 0
            ? null
            : string.Format(CultureInfo.CurrentCulture, Localisation.Registry_Scan_EntriesUnreadable, UnreadableEntries);

        /// <summary>
        /// Every problem as text. Empty if the scan was complete.
        /// </summary>
        public IReadOnlyList<string> Messages
        {
            get
            {
                var warning = UnreadableEntriesWarning;
                return warning == null ? FailedKeys : FailedKeys.Append(warning).ToList();
            }
        }
    }
}
