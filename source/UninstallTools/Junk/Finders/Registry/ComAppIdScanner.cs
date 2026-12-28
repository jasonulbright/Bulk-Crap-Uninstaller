/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Klocman.Tools;
using Microsoft.Win32;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;

namespace UninstallTools.Junk.Finders.Registry
{
    /// <summary>
    /// Finds the AppID keys (HKCR\AppID\{GUID} and HKCR\AppID\program.exe) that belong to an application that is gone. An AppID can be
    /// shared by several classes of several programs, so the rules of <see cref="ComAppIdRules"/> keep every key that anything outside
    /// the install location can still use.
    /// </summary>
    public class ComAppIdScanner : JunkCreatorBase
    {
        private static readonly string[] ClassesKeys =
        {
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes\WOW6432Node"
        };

        private static readonly string[] ServerKeyNames = { "LocalServer32", "LocalServer", "InprocServer32", "InprocServer" };

        private List<ComAppIdEntry> _appIds = new();
        private ComAppIdIndex _index = new(Array.Empty<ComClassReference>(), Array.Empty<ComAppIdEntry>());
        private readonly Dictionary<string, bool> _signatureCache = new(StringComparer.OrdinalIgnoreCase);

        public override string CategoryName => Localisation.Junk_Clsid_GroupName; // "COM Objects";

        public override void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            base.Setup(allUninstallers);

            ReadRegistry(out _appIds, out _index);
        }

        /// <summary>Setup that reads the classes keys through the reader. For tests.</summary>
        internal void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers, ComClassesReader reader)
        {
            base.Setup(allUninstallers);

            ReadRegistry(reader, out _appIds, out _index);
        }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            // An application that is still installed owns its AppID keys
            if (TargetIsInstalled(target))
                yield break;

            var location = GetLocationToSearch(target, GetOtherInstallLocations(target), UninstallToolsGlobalConfig.IsSystemDirectory);
            if (location == null)
                yield break;

            foreach (var junk in CreateJunk(target, location, _appIds, _index, GetServiceImagePath, IsSignedByMicrosoftCached))
                yield return junk;
        }

        /// <summary>
        /// The AppID keys of the list that are leftovers of the application, with their confidence.
        /// </summary>
        internal IEnumerable<IJunkResult> CreateJunk(ApplicationUninstallerEntry target, string location, IEnumerable<ComAppIdEntry> appIds,
            ComAppIdIndex index, Func<string, string> getServiceImagePath, Func<string, bool> isSignedByMicrosoft)
        {
            foreach (var entry in appIds)
            {
                var verdict = ComAppIdRules.Evaluate(entry, location, index, getServiceImagePath, isSignedByMicrosoft);
                if (!verdict.IsLeftover)
                {
                    Trace.WriteLine($"AppID kept, {verdict.Reason}: {entry.FullKeyPath}");
                    continue;
                }

                var junk = new ComAppIdJunk(entry.FullKeyPath, location, target, this, () => TargetIsInstalled(target));
                junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                if (verdict.ByFileNameOnly)
                    junk.Confidence.Add(ConfidenceRecords.ComAppIdByFileNameOnly);
                yield return junk;
            }
        }

        /// <summary>
        /// The install location in which the AppID keys of the application are searched, or null if nothing is searched: the location is not
        /// strongly tied to the application, it is a Windows folder, the publisher is Microsoft, or it holds or sits inside the folder of
        /// another installed application.
        /// </summary>
        internal static string GetLocationToSearch(ApplicationUninstallerEntry target, IEnumerable<string> otherInstallLocations,
            Func<string, bool> isSystemDirectory)
        {
            if (target.GetInstallLocationTrust() != InstallLocationTrust.Strong) return null;

            var location = target.InstallLocation;
            if (!PathTools.IsUsableInstallLocation(location) || isSystemDirectory(location)) return null;

            if (IsPublishedByMicrosoft(target.Publisher)) return null;

            foreach (var other in otherInstallLocations)
            {
                if (string.IsNullOrWhiteSpace(other)) continue;
                if (PathTools.IsPathAtOrInside(other, location) || PathTools.IsPathAtOrInside(location, other))
                    return null;
            }

            return location.Trim().Trim('"').Trim();
        }

        private static bool IsPublishedByMicrosoft(string publisher) =>
            !string.IsNullOrWhiteSpace(publisher) && publisher.TrimStart().StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase);

        /// <summary>The time for which the result of one read of the registry is used again by <see cref="GetReasonToKeep"/>.</summary>
        internal static readonly TimeSpan SnapshotLifetime = TimeSpan.FromSeconds(2);

        private static readonly object SnapshotLock = new();
        private static Snapshot _snapshot;

        private sealed class Snapshot
        {
            public List<ComAppIdEntry> AppIds;
            public ComAppIdIndex Index;
            public long Tick;
        }

        /// <summary>
        /// Drop the read of the registry that the delete-time check holds. The next check reads the registry again.
        /// </summary>
        internal static void InvalidateSnapshot()
        {
            lock (SnapshotLock) _snapshot = null;
        }

        /// <summary>
        /// The registry as it is now. Deleting many keys in one batch shares one read, which is used for a short time only, so a class that
        /// another program registers after the scan is still found. An incomplete read is never kept.
        /// </summary>
        private static Snapshot GetSnapshot(Func<ComClassesReader> createReader)
        {
            lock (SnapshotLock)
            {
                var now = Environment.TickCount64;
                if (_snapshot != null && now - _snapshot.Tick >= 0 && now - _snapshot.Tick < SnapshotLifetime.TotalMilliseconds)
                    return _snapshot;

                using var reader = createReader();
                ReadRegistry(reader, out var appIds, out var index);
                var snapshot = new Snapshot { AppIds = appIds, Index = index, Tick = Environment.TickCount64 };
                _snapshot = index.IsIncomplete ? null : snapshot;
                return snapshot;
            }
        }

        /// <summary>
        /// Read the registry again (see <see cref="GetSnapshot"/>) and decide whether the AppID key can still be deleted for the install
        /// location. Returns null if it can, the reason to keep it otherwise. Only a key that does not exist can be "deleted" without a
        /// check, it is already gone. A key that exists but cannot be evaluated is kept.
        /// </summary>
        internal static string GetReasonToKeep(string fullKeyPath, string installLocation, Func<ComClassesReader> createReader = null) =>
            GetReasonToKeep(fullKeyPath, installLocation, createReader ?? (() => new RegistryClassesReader()), IsSignedByMicrosoft, GetServiceImagePath);

        internal static string GetReasonToKeep(string fullKeyPath, string installLocation, Func<ComClassesReader> createReader,
            Func<string, bool> isSignedByMicrosoft, Func<string, string> getServiceImagePath)
        {
            if (string.IsNullOrWhiteSpace(fullKeyPath)) return "the path is empty";

            var path = fullKeyPath.TrimEnd('\\');
            var snapshot = GetSnapshot(createReader);
            var entry = snapshot.AppIds.FirstOrDefault(x => string.Equals(x.FullKeyPath, path, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
                return "it could not be evaluated again, because it was not found by the new read of the registry";

            var verdict = ComAppIdRules.Evaluate(entry, installLocation, snapshot.Index, getServiceImagePath, isSignedByMicrosoft);
            return verdict.IsLeftover ? null : verdict.Reason;
        }

        /// <summary>
        /// Read every AppID key and every class of the four classes keys. The classes are read for the AppID value and the server
        /// files only, so the memory that is held depends on the number of classes that name an AppID or start a program.
        /// </summary>
        internal static void ReadRegistry(out List<ComAppIdEntry> appIds, out ComAppIdIndex index)
        {
            using var reader = new RegistryClassesReader();
            ReadRegistry(reader, out appIds, out index);
        }

        /// <summary>
        /// Read the registry through the reader. A part that cannot be read makes the index incomplete: the key or the class that failed
        /// could be the one that shows that an AppID is shared.
        /// </summary>
        internal static void ReadRegistry(ComClassesReader reader, out List<ComAppIdEntry> appIds, out ComAppIdIndex index)
        {
            appIds = new List<ComAppIdEntry>();
            var allKeys = new List<ComAppIdEntry>();
            var classes = new List<ComClassReference>();
            var incomplete = false;
            var offeredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var classesKeyPath in ClassesKeys)
            {
                try
                {
                    // A key that does not exist is skipped. A key that cannot be opened throws, and the index is then incomplete.
                    if (!reader.Open(classesKeyPath)) continue;

                    // On Windows 7 and later the AppID key of the 32-bit view of the machine hive is a link to the AppID key of the 64-bit
                    // view. The link cannot be told from a key of its own, so the AppID keys of every classes key are read, and a name that was
                    // read before in the same hive is not offered again. The classes are not shared: each view has its own CLSID key.
                    incomplete |= !ReadAppIds(reader, classesKeyPath, appIds, allKeys, offeredNames);
                    incomplete |= !ReadClasses(reader, classesKeyPath, classes);
                }
                catch (SystemException ex)
                {
                    Trace.WriteLine($@"Unexpected error while scanning AppID keys of {classesKeyPath}, the registry might be corrupted. Error: {ex}");
                    incomplete = true;
                }
            }

            index = new ComAppIdIndex(classes, appIds, allKeys, incomplete);
        }

        /// <summary>
        /// Every key below AppID is read for the value "AppID", which links it to another key. Only the keys that are safe to
        /// delete are offered. Returns false if a key could not be read.
        /// </summary>
        private static bool ReadAppIds(ComClassesReader reader, string classesKeyPath, ICollection<ComAppIdEntry> offered,
            ICollection<ComAppIdEntry> all, ISet<string> offeredNames)
        {
            var hive = classesKeyPath.StartsWith("HKEY_CURRENT_USER", StringComparison.OrdinalIgnoreCase) ? "user|" : "machine|";
            var complete = true;
            IEnumerable<string> names;
            try
            {
                names = reader.GetAppIdNames(classesKeyPath)?.ToList();
            }
            catch (SystemException ex)
            {
                Trace.WriteLine($@"Cannot list the AppID keys of {classesKeyPath}: {ex.Message}");
                return false;
            }
            if (names == null) return true;

            foreach (var name in names)
            {
                try
                {
                    var entry = reader.ReadAppId(classesKeyPath, name);
                    if (entry == null) continue;

                    all.Add(entry);
                    if ((ComAppIdRules.IsGuidName(name) || ComAppIdRules.IsExecutableName(name)) && offeredNames.Add(hive + name))
                        offered.Add(entry);
                }
                catch (SystemException ex)
                {
                    Trace.WriteLine($@"Cannot read the AppID key {name}: {ex.Message}");
                    complete = false;
                }
            }
            return complete;
        }

        private static bool ReadClasses(ComClassesReader reader, string classesKeyPath, ICollection<ComClassReference> results)
        {
            var complete = true;
            IEnumerable<string> guids;
            try
            {
                guids = reader.GetClassNames(classesKeyPath)?.ToList();
            }
            catch (SystemException ex)
            {
                Trace.WriteLine($@"Cannot list the classes of {classesKeyPath}: {ex.Message}");
                return false;
            }
            if (guids == null) return true;

            foreach (var guid in guids)
            {
                try
                {
                    var reference = reader.ReadClass(classesKeyPath, guid);
                    if (reference != null && (!string.IsNullOrEmpty(reference.AppId) || reference.ProgramValues.Count > 0))
                        results.Add(reference);
                }
                catch (SystemException ex)
                {
                    Trace.WriteLine($@"Cannot read the class {guid}: {ex.Message}");
                    complete = false;
                }
            }
            return complete;
        }

        /// <summary>
        /// Where the scanner reads the classes keys from. The registry in production, a fake in the tests. A method throws a
        /// <see cref="SystemException"/> when it cannot read.
        /// </summary>
        internal abstract class ComClassesReader : IDisposable
        {
            public virtual void Dispose()
            {
            }

            /// <summary>Open the classes key for the next calls. False if it does not exist. Throws if it exists and cannot be opened.</summary>
            public abstract bool Open(string classesKeyPath);

            /// <summary>The names of the keys below AppID, or null if there is no AppID key.</summary>
            public abstract IEnumerable<string> GetAppIdNames(string classesKeyPath);

            /// <summary>The values of one key below AppID that the rules use, or null if the key is gone.</summary>
            public abstract ComAppIdEntry ReadAppId(string classesKeyPath, string name);

            /// <summary>The names of the keys below CLSID, or null if there is no CLSID key.</summary>
            public abstract IEnumerable<string> GetClassNames(string classesKeyPath);

            /// <summary>The AppID value and the servers of one class, or null if the class is gone.</summary>
            public abstract ComClassReference ReadClass(string classesKeyPath, string guid);
        }

        private sealed class RegistryClassesReader : ComClassesReader
        {
            private string _classesKeyPath;
            private RegistryKey _classesKey, _appIdKey, _clsidKey;

            public override bool Open(string classesKeyPath)
            {
                Dispose();
                _classesKeyPath = classesKeyPath;
                _classesKey = RegistryTools.OpenRegistryKey(classesKeyPath, false, false);
                if (_classesKey == null) return false;
                _appIdKey = _classesKey.OpenSubKey("AppID");
                _clsidKey = _classesKey.OpenSubKey("CLSID");
                return true;
            }

            public override void Dispose()
            {
                _appIdKey?.Dispose();
                _clsidKey?.Dispose();
                _classesKey?.Dispose();
                _appIdKey = _clsidKey = _classesKey = null;
            }

            public override IEnumerable<string> GetAppIdNames(string classesKeyPath) => _appIdKey?.GetSubKeyNames();

            public override ComAppIdEntry ReadAppId(string classesKeyPath, string name)
            {
                using var key = _appIdKey?.OpenSubKey(name);
                if (key == null) return null;

                return new ComAppIdEntry
                {
                    ClassesKeyPath = _classesKeyPath,
                    Name = name,
                    DllSurrogate = ReadText(key, "DllSurrogate"),
                    LocalService = ReadText(key, "LocalService"),
                    ServiceParameters = ReadText(key, "ServiceParameters"),
                    RunAs = ReadText(key, "RunAs"),
                    LinkedAppId = ReadText(key, "AppID")
                };
            }

            public override IEnumerable<string> GetClassNames(string classesKeyPath) => _clsidKey?.GetSubKeyNames();

            public override ComClassReference ReadClass(string classesKeyPath, string guid)
            {
                using var key = _clsidKey?.OpenSubKey(guid);
                if (key == null) return null;

                var reference = new ComClassReference
                {
                    ClassesKeyPath = _classesKeyPath,
                    Guid = guid,
                    AppId = ReadText(key, "AppID")
                };

                foreach (var serverKeyName in ServerKeyNames)
                {
                    // The servers of a class that names no AppID matter only when they are programs
                    var isProgramKey = serverKeyName.StartsWith("LocalServer", StringComparison.Ordinal);
                    if (!isProgramKey && string.IsNullOrEmpty(reference.AppId)) continue;

                    using var serverKey = key.OpenSubKey(serverKeyName);
                    if (serverKey == null) continue;
                    var value = ReadText(serverKey, null);

                    // A key with no usable default value is recorded as an empty server, which no rule accepts
                    if (!string.IsNullOrEmpty(reference.AppId))
                        reference.ServerValues.Add(value ?? string.Empty);
                    if (isProgramKey && !string.IsNullOrWhiteSpace(value))
                        reference.ProgramValues.Add(value);
                }

                return reference;
            }
        }

        private static string ReadText(RegistryKey key, string valueName)
        {
            var value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            return value as string;
        }

        private static string GetServiceImagePath(string serviceName)
        {
            try
            {
                using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName);
                return key?.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            }
            catch (SystemException)
            {
                return null;
            }
        }

        private bool IsSignedByMicrosoftCached(string path)
        {
            if (!_signatureCache.TryGetValue(path, out var result))
                _signatureCache[path] = result = IsSignedByMicrosoft(path);
            return result;
        }

        /// <summary>
        /// True if the file exists and is signed by Microsoft or names Microsoft as its company. A file that is gone has no signature, which is
        /// the usual case after an uninstall, so the check protects a file of Microsoft that is still there.
        /// </summary>
        internal static bool IsSignedByMicrosoft(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;

                try
                {
#pragma warning disable SYSLIB0057 // The loader that replaces it does not read the signature of a program file
                    var subject = X509Certificate.CreateFromSignedFile(path)?.Subject;
#pragma warning restore SYSLIB0057
                    if (subject != null && subject.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
                catch (SystemException)
                {
                    // Not signed
                }

                var company = FileVersionInfo.GetVersionInfo(path).CompanyName;
                return company != null && company.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase);
            }
            catch (SystemException)
            {
                return false;
            }
        }
    }
}
