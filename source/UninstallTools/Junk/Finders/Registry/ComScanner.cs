/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Klocman.Tools;
using Microsoft.Win32;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    public class ComScanner : JunkCreatorBase
    {
        private static readonly string[] _classesKeys =
        {
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes\WOW6432Node"
        };

        private List<ComEntry> _comEntries;
        private Dictionary<string, string[]> _extensionKeyNames;

        public override string CategoryName => Localisation.Junk_Clsid_GroupName; // "COM Objects";

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            foreach (var comEntry in SelectEntries(target, _comEntries))
            {
                foreach (var interfacePath in comEntry.InterfaceNames)
                {
                    using (var interfaceKey = RegistryTools.OpenRegistryKey(interfacePath, false, true))
                    {
                        if (interfaceKey != null)
                            yield return JunkFromKey(target, interfaceKey);
                    }
                }

                foreach (var classesKeyPath in GetClassesKeysToScan(comEntry))
                {
                    using (var classesKey = RegistryTools.OpenRegistryKey(classesKeyPath, false, true))
                    {
                        if (classesKey == null) continue;

                        foreach (var targetSubKeyPath in new[]
                        {
                            Path.Combine("CLSID", comEntry.Guid),
                            Path.Combine("TypeLib", comEntry.Guid),
                            comEntry.ProgId,
                            comEntry.VersionIndependentProgId
                        })
                        {
                            if (targetSubKeyPath != null)
                            {
                                var result = TryGetFromPath(target, classesKey, targetSubKeyPath);
                                if (result != null) yield return result;
                            }
                        }

                        foreach (var extensionKeyName in GetExtensionNames(classesKeyPath))
                        {
                            using (var extensionKey = classesKey.OpenSubKey(extensionKeyName))
                            {
                                if (extensionKey == null) continue;

                                // Contains subkeys with default values containing class guids of the extensions
                                using (var shellExKey = extensionKey.OpenSubKey("ShellEx"))
                                {
                                    if (shellExKey != null)
                                    {
                                        foreach (var shellSubKeyName in shellExKey.GetSubKeyNames())
                                        {
                                            using (var shellSubKey = shellExKey.OpenSubKey(shellSubKeyName))
                                            {
                                                if (string.Equals(shellSubKey?.GetValue(null, null) as string, comEntry.Guid, StringComparison.OrdinalIgnoreCase))
                                                    yield return JunkFromKey(target, shellSubKey);
                                            }
                                        }
                                    }
                                }

                                // Contains default value pointing to a class guid
                                using (var persistentHandlerKey = extensionKey.OpenSubKey("PersistentHandler"))
                                {
                                    if (string.Equals(persistentHandlerKey?.GetValue(null, null) as string, comEntry.Guid, StringComparison.OrdinalIgnoreCase))
                                        yield return JunkFromKey(target, persistentHandlerKey);
                                }

                                if (comEntry.ProgId != null || comEntry.VersionIndependentProgId != null)
                                {
                                    // Contains values with names corresponding to ProgIDs
                                    using (var openWithProgidsKey = extensionKey.OpenSubKey("OpenWithProgIDs"))
                                    {
                                        if (openWithProgidsKey != null)
                                        {
                                            foreach (var progIdName in openWithProgidsKey.GetValueNames())
                                            {
                                                if (string.Equals(progIdName, comEntry.ProgId, StringComparison.OrdinalIgnoreCase) ||
                                                    string.Equals(progIdName, comEntry.VersionIndependentProgId, StringComparison.OrdinalIgnoreCase))
                                                    yield return JunkFromValue(target, openWithProgidsKey.Name, progIdName);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Only the classes key that the server was read from is searched. The same GUID in another hive (for example the
        /// 32-bit and the 64-bit view) is a different registration, possibly of another installation.
        /// </summary>
        internal static IEnumerable<string> GetClassesKeysToScan(ComEntry entry)
        {
            return string.IsNullOrEmpty(entry.ClassesKeyPath) ? [] : [entry.ClassesKeyPath];
        }

        /// <summary>
        /// Get the entry of the GUID in the classes key, or create it. Entries are never shared between classes keys.
        /// </summary>
        internal static ComEntry GetOrCreateEntry(ICollection<ComEntry> entries, string classesKeyPath, string guid, out bool created)
        {
            var existing = entries.FirstOrDefault(x => string.Equals(x.ClassesKeyPath, classesKeyPath, StringComparison.OrdinalIgnoreCase)
                                                       && string.Equals(x.Guid, guid, StringComparison.OrdinalIgnoreCase));
            created = existing == null;
            return existing ?? new ComEntry(guid, classesKeyPath);
        }

        /// <summary>
        /// Select the COM servers that live inside the install location of the target.
        /// </summary>
        /// <param name="isSystemDirectory">Replaces the file system based system directory check, for tests.</param>
        internal static IEnumerable<ComEntry> SelectEntries(ApplicationUninstallerEntry target, IEnumerable<ComEntry> entries,
            Func<string, bool> isSystemDirectory = null)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                return [];

            if ((isSystemDirectory ?? UninstallToolsGlobalConfig.IsSystemDirectory)(target.InstallLocation))
                return [];

            return entries.Where(x => PathTools.IsPathInsideInstallLocation(target.InstallLocation, x.FullFilename));
        }

        /// <summary>
        /// Get the full path of the server file from the value of a COM registration.
        /// Returns null for a value that must be skipped: a path that is not fully qualified (for example "mscoree.dll",
        /// which Windows finds through the search path and which would otherwise be resolved against the current directory),
        /// or a path in a system location.
        /// </summary>
        internal static string GetServerPath(string registryValue)
        {
            if (string.IsNullOrWhiteSpace(registryValue)) return null;

            try
            {
                var path = Environment.ExpandEnvironmentVariables(registryValue).Trim();

                // A quoted path can be followed by arguments
                if (path.StartsWith('"'))
                {
                    var closingQuote = path.IndexOf('"', 1);
                    if (closingQuote < 0) return null;
                    path = path.Substring(1, closingQuote - 1);
                }

                path = PathTools.NormalizePath(path);
                if (path.Length == 0 || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || path.Contains('"')
                    || !Path.IsPathFullyQualified(path) || UninstallToolsGlobalConfig.IsSystemDirectory(path))
                    return null;

                return path;
            }
            catch (SystemException)
            {
                return null;
            }
        }

        public override void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            base.Setup(allUninstallers);

            _comEntries = new List<ComEntry>();

            _extensionKeyNames = new Dictionary<string, string[]>();

            foreach (var classesKeyPath in _classesKeys)
            {
                using (var classesKey = RegistryTools.OpenRegistryKey(classesKeyPath, false, true))
                {
                    if (classesKey == null) continue;

                    _extensionKeyNames.Add(classesKeyPath, classesKey.GetSubKeyNames().Where(x => x.Length > 0 && x[0] == '.').ToArray());

                    try
                    {
                        GetClsidEntries(_comEntries, classesKey);
                        GetTypeLibEntries(_comEntries, classesKey);
                    }
                    catch (SystemException ex)
                    {
                        Trace.WriteLine(@"Unexpected error while scanning COM entries, the registry might be corrupted. COM junk detection will not work. Error: " + ex);
                    }
                }
            }

            // Gather com interface info
            // https://docs.microsoft.com/en-us/windows/desktop/com/interface-key
            foreach (var classesKeyPath in _classesKeys)
            {
                using (var interfacesKey = RegistryTools.OpenRegistryKey(Path.Combine(classesKeyPath, "Interface"), false, true))
                {
                    if (interfacesKey == null) continue;

                    foreach (var singleInterfaceKey in interfacesKey.GetSubKeyNames())
                    {
                        using (var proxyKey = interfacesKey.OpenSubKey(Path.Combine(singleInterfaceKey, "ProxyStubClsid32")))
                        {
                            var proxyGuid = proxyKey?.GetValue(null, null) as string;
                            if (proxyGuid == null) continue;

                            // Only the class of the same classes key owns the interface
                            var matchClass = _comEntries.FirstOrDefault(x => string.Equals(x.Guid, proxyGuid, StringComparison.OrdinalIgnoreCase)
                                                                             && string.Equals(x.ClassesKeyPath, classesKeyPath, StringComparison.OrdinalIgnoreCase));
                            matchClass?.InterfaceNames.Add(Path.Combine(interfacesKey.Name, singleInterfaceKey));
                        }
                    }
                }
            }
        }

        private static void GetClsidEntries(ICollection<ComEntry> results, RegistryKey classes)
        {
            // https://docs.microsoft.com/en-us/windows/desktop/com/clsid-key-hklm
            using (var clsid = RegistryTools.OpenRegistryKey(Path.Combine(classes.Name, "CLSID"), false, true))
            {
                if (clsid == null) return;

                foreach (var clsidGuid in clsid.GetSubKeyNames())
                {
                    // This catches most system classes, rest is caught by IsSystemDirectory check later
                    if (IsSystemGuid(clsidGuid)) continue;

                    RegistryKey guidKey = null;
                    try
                    {
                        guidKey = clsid.OpenSubKey(clsidGuid);
                        if (guidKey == null) continue;

                        var result = GetOrCreateEntry(results, classes.Name, clsidGuid, out var created);

                        using (var inprocKey = guidKey.OpenSubKey("InprocServer32"))
                        {
                            var path = GetServerPath(inprocKey?.GetValue(null, null) as string);
                            if (path == null) continue;

                            result.FullFilename = path;
                        }

                        using (var progIdKey = guidKey.OpenSubKey("ProgID"))
                        {
                            if (progIdKey != null)
                                result.ProgId = progIdKey.GetValue(null, null) as string;
                        }

                        using (var indepProgIdKey = guidKey.OpenSubKey("VersionIndependentProgID"))
                        {
                            if (indepProgIdKey != null)
                                result.VersionIndependentProgId = indepProgIdKey.GetValue(null, null) as string;
                        }

                        if (created) results.Add(result);
                    }
                    catch (SystemException ex)
                    {
                        Trace.WriteLine($@"Crash while processing COM GUID: {clsidGuid} - {ex}");
                    }
                    finally
                    {
                        guidKey?.Close();
                    }
                }
            }
        }

        private static void GetTypeLibEntries(ICollection<ComEntry> results, RegistryKey classes)
        {
            using (var typeLibKey = RegistryTools.OpenRegistryKey(Path.Combine(classes.Name, "TypeLib"), false, true))
            {
                if (typeLibKey == null) return;

                foreach (var typeLibKeyGuid in typeLibKey.GetSubKeyNames())
                {
                    if (IsSystemGuid(typeLibKeyGuid)) continue;

                    using (var guidKey = typeLibKey.OpenSubKey(typeLibKeyGuid))
                    {
                        var versionKeyName = guidKey?.GetSubKeyNames().FirstOrDefault();
                        if (versionKeyName == null) continue;

                        var result = GetOrCreateEntry(results, classes.Name, typeLibKeyGuid, out var created);

                        foreach (var fileKeyPath in new[] { Path.Combine(versionKeyName, "0\\win32"), Path.Combine(versionKeyName, "0\\win64") })
                        {
                            using (var fileKey = guidKey.OpenSubKey(fileKeyPath))
                            {
                                var path = GetServerPath(fileKey?.GetValue(null, null) as string);
                                if (path == null) continue;

                                result.FullFilename = path;
                                if (created) results.Add(result);
                                break;
                            }
                        }
                    }
                }
            }
        }

        private static bool IsSystemGuid(string guid)
        {
            // Treat missing/invalid GUID text as non-target so callers can safely skip it.
            if (string.IsNullOrEmpty(guid)) return true;
            return guid.Contains("-0000-") || guid[0] != '{';
        }

        /// <summary>
        /// A blank ProgID counts as missing. Opening a subkey with a blank name gives the parent key, so a blank ProgID would offer the
        /// whole classes key as a leftover. A blank value name would also match the default value of an OpenWithProgids key.
        /// </summary>
        internal static string CleanProgId(string progId)
        {
            return string.IsNullOrWhiteSpace(progId?.Trim('\\', ' ')) ? null : progId;
        }

        private RegistryKeyJunk JunkFromKey(ApplicationUninstallerEntry target, RegistryKey targetKey)
        {
            var junk = new RegistryKeyJunk(targetKey.Name, target, this);
            junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            return junk;
        }

        private IJunkResult JunkFromValue(ApplicationUninstallerEntry target, string key, string valueName)
        {
            var junk = new RegistryValueJunk(key, valueName, target, this);
            junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
            return junk;
        }

        private RegistryKeyJunk TryGetFromPath(ApplicationUninstallerEntry target, RegistryKey classesKey, string targetSubKeyPath)
        {
            using (var targetKey = classesKey.OpenSubKey(targetSubKeyPath))
            {
                if (targetKey == null) return null;
                return JunkFromKey(target, targetKey);
            }
        }

        private IEnumerable<string> GetExtensionNames(string classesKey)
        {
            _extensionKeyNames.TryGetValue(classesKey, out var result);
            return result ?? Enumerable.Empty<string>();
        }

        internal sealed class ComEntry
        {
            public readonly string Guid;
            public readonly List<string> InterfaceNames = new();

            /// <summary>The classes key that the entry was read from.</summary>
            public readonly string ClassesKeyPath;

            public string FullFilename;
            //https://docs.microsoft.com/en-us/windows/desktop/com/-progid--key
            private string _progId;
            private string _versionIndependentProgId;

            /// <summary>Null when the registry value is blank.</summary>
            public string ProgId
            {
                get => _progId;
                set => _progId = CleanProgId(value);
            }

            /// <summary>Null when the registry value is blank.</summary>
            public string VersionIndependentProgId
            {
                get => _versionIndependentProgId;
                set => _versionIndependentProgId = CleanProgId(value);
            }

            public ComEntry(string guid, string classesKeyPath = null)
            {
                Guid = guid;
                ClassesKeyPath = classesKeyPath;
            }
        }
    }
}
