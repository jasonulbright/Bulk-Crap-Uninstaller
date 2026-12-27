using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace UninstallTools
{
    /// <summary>
    ///     Where an estimate of the last use of an application came from. The order is the order of trust: a path match in the
    ///     UserAssist list is the strongest, the last access time of the file is the weakest.
    /// </summary>
    public enum LastUsedSource
    {
        /// <summary>No source had a date. The estimate is empty.</summary>
        None = 0,

        /// <summary>The UserAssist list of the current user, matched by the full path of a program file (or by the package family of a Store app).</summary>
        UserAssistPath = 1,

        /// <summary>The UserAssist list of the current user, matched by the file name of the main program file only.</summary>
        UserAssistName = 2,

        /// <summary>The Prefetch folder of Windows, matched by the file name of the main program file. It needs administrator rights.</summary>
        Prefetch = 3,

        /// <summary>The last access time of the main program file, used only when the file system keeps it.</summary>
        AccessTime = 4
    }

    /// <summary>One file of the Prefetch folder: its name and the time it was last written (about the last start of the program).</summary>
    internal sealed record PrefetchFile(string FileName, DateTime LastWriteUtc);

    /// <summary>
    ///     What the estimate of the last use reads from the system. Each member only reads. The real implementation is
    ///     <see cref="SystemLastUsedReader" />; a test gives a fake, so that no test reads the registry or the disk of the user.
    /// </summary>
    internal interface ILastUsedSystem
    {
        /// <summary>
        ///     The values of the UserAssist keys of the current user: the name as the registry keeps it (written in ROT13) and the
        ///     data. At most <paramref name="maximum" /> values are read.
        /// </summary>
        IEnumerable<KeyValuePair<string, byte[]>> ReadUserAssist(int maximum);

        /// <summary>The files of the Prefetch folder, or null when the folder can not be read (it needs administrator rights).</summary>
        IEnumerable<PrefetchFile> ReadPrefetch(int maximum);

        /// <summary>True when the file system keeps the last access time, false when it does not, and null when the setting is not known.</summary>
        bool? KeepsLastAccessTime();

        /// <summary>The last access time of a file in UTC, or null when the file does not exist or can not be read.</summary>
        DateTime? GetLastAccessTimeUtc(string path);

        /// <summary>The folder that a known folder id names (a folder as UserAssist writes it), or null when it is not known.</summary>
        string ExpandKnownFolder(Guid id);

        /// <summary>The time this process started, in UTC. A last access time after it can be a read of this program.</summary>
        DateTime ProcessStartUtc { get; }

        /// <summary>The current time in UTC.</summary>
        DateTime UtcNow { get; }
    }

    /// <summary>
    ///     Reads from the system what <see cref="LastUsedEstimator" /> needs. It reads the UserAssist keys of the current user, the
    ///     Prefetch folder (when it can), the setting NtfsDisableLastAccessUpdate and the last access time of one file. It never writes
    ///     and it starts nothing.
    /// </summary>
    internal sealed class SystemLastUsedReader : ILastUsedSystem
    {
        private const string UserAssistKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist";
        private const string FileSystemKey = @"SYSTEM\CurrentControlSet\Control\FileSystem";

        public IEnumerable<KeyValuePair<string, byte[]>> ReadUserAssist(int maximum)
        {
            using (var root = Registry.CurrentUser.OpenSubKey(UserAssistKey, false))
            {
                if (root == null) yield break;
                var count = 0;
                foreach (var guid in root.GetSubKeyNames())
                {
                    using (var key = root.OpenSubKey(guid + @"\Count", false))
                    {
                        if (key == null) continue;
                        foreach (var name in key.GetValueNames())
                        {
                            if (count >= maximum) yield break;
                            // The name of a value is limited by the registry, and a value of another kind is not a record
                            if (name.Length == 0 || name.Length > 2048) continue;
                            if (key.GetValueKind(name) != RegistryValueKind.Binary) continue;
                            if (!(key.GetValue(name) is byte[] data) || data.Length > 4096) continue;
                            count++;
                            yield return new KeyValuePair<string, byte[]>(name, data);
                        }
                    }
                }
            }
        }

        public IEnumerable<PrefetchFile> ReadPrefetch(int maximum)
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch");
            var result = new List<PrefetchFile>();
            try
            {
                if (!Directory.Exists(folder)) return null;
                foreach (var info in new DirectoryInfo(folder).EnumerateFiles("*.pf", SearchOption.TopDirectoryOnly))
                {
                    if (result.Count >= maximum) break;
                    result.Add(new PrefetchFile(info.Name, info.LastWriteTimeUtc));
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is System.Security.SecurityException)
            {
                // The folder needs administrator rights. Without them the source is skipped.
                return null;
            }

            return result;
        }

        public bool? KeepsLastAccessTime()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(FileSystemKey, false))
                {
                    if (key == null) return null;
                    var value = key.GetValue("NtfsDisableLastAccessUpdate");
                    if (!(value is int number)) return null;
                    // Bit 0 is set when the updates are off. Windows sets and clears it at start, also for the system managed setting.
                    return (number & 1) == 0;
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                Trace.WriteLine("Last access setting not read: " + ex.Message);
                return null;
            }
        }

        public DateTime? GetLastAccessTimeUtc(string path)
        {
            try
            {
                var info = new FileInfo(path);
                return info.Exists ? info.LastAccessTimeUtc : (DateTime?)null;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is ArgumentException || ex is NotSupportedException
                                        || ex is System.Security.SecurityException)
            {
                return null;
            }
        }

        public string ExpandKnownFolder(Guid id)
        {
            try
            {
                return KnownFolders.GetKnownFolderPath(id);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is ArgumentException)
            {
                return null;
            }
        }

        public DateTime ProcessStartUtc
        {
            get
            {
                try
                {
                    using (var process = Process.GetCurrentProcess())
                        return process.StartTime.ToUniversalTime();
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception || ex is NotSupportedException)
                {
                    // Without the start time every last access time is suspect: use the oldest time that blocks all of them
                    return DateTime.MinValue;
                }
            }
        }

        public DateTime UtcNow => DateTime.UtcNow;
    }

    /// <summary>
    ///     A best effort estimate of when an application was last used. Windows has no reliable record of it, so the estimate is
    ///     built only from sources that exist without administrator rights and without starting anything, and it says which
    ///     source it used:
    ///     <list type="number">
    ///         <item>
    ///             The UserAssist list of the current user (the value names are written in ROT13, the data holds the FILETIME of the
    ///             last start from the shell), matched by the full path of the main program file.
    ///         </item>
    ///         <item>
    ///             Only when no path matched: the UserAssist list and the Prefetch folder (readable with administrator rights only,
    ///             skipped silently otherwise), matched by the file name of the main program file. A name that many programs use
    ///             (setup, update, launcher) is never matched.
    ///         </item>
    ///         <item>
    ///             Only when nothing matched: the last access time of the main program file, when the setting
    ///             NtfsDisableLastAccessUpdate says that the file system keeps it. A time after the start of this process is dropped,
    ///             because the scan itself reads the files.
    ///         </item>
    ///     </list>
    ///     The date of the last write of the files of the folder of the program is never used: it says when the program was
    ///     installed or updated. The estimate can be wrong or missing. An application with no source has no estimate. Every read is
    ///     read only, the work is limited (see the constants), a failure is traced and ignored, and the caller runs it off the user
    ///     interface thread.
    /// </summary>
    public static class LastUsedEstimator
    {
        /// <summary>The most UserAssist values that are read.</summary>
        internal const int MaximumUserAssistValues = 20000;

        /// <summary>The most files of the Prefetch folder that are read.</summary>
        internal const int MaximumPrefetchFiles = 4096;

        /// <summary>The most program files of one application that are tried.</summary>
        internal const int MaximumCandidates = 8;

        /// <summary>The time that the work of one call may take. The applications after it keep no estimate.</summary>
        internal static readonly TimeSpan DefaultBudget = TimeSpan.FromSeconds(10);

        /// <summary>The offset of the FILETIME of the last start in a UserAssist record of Windows 7 and later (72 bytes).</summary>
        internal const int UserAssistTimeOffset = 60;

        /// <summary>The oldest date that counts as a real date. Earlier values are zero or damaged data.</summary>
        internal static readonly DateTime EarliestDate = new DateTime(1996, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly string[] GenericNames =
        {
            "setup", "install", "installer", "uninstall", "uninst", "update", "updater", "launcher", "helper", "service", "agent",
            "cmd", "powershell", "rundll32", "msiexec", "explorer", "java", "javaw", "python", "pythonw", "node", "dotnet",
            "regsvr32", "wscript", "cscript", "conhost", "svchost"
        };

        /// <summary>Estimates the last use of each application with the system of this computer and sets the internal properties.</summary>
        public static void EstimateAll(IEnumerable<ApplicationUninstallerEntry> entries, CancellationToken cancellationToken = default)
        {
            Estimate(entries, new SystemLastUsedReader(), DefaultBudget, cancellationToken);
        }

        internal static void Estimate(IEnumerable<ApplicationUninstallerEntry> entries, ILastUsedSystem system, TimeSpan budget,
            CancellationToken cancellationToken = default)
        {
            if (entries == null) return;
            var list = entries.Where(x => x != null).ToList();
            if (list.Count == 0) return;

            var watch = Stopwatch.StartNew();
            var data = new Sources(system);
            foreach (var entry in list)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // The applications after the budget keep no estimate: a missing value is truthful, a late one is not worth a long wait
                if (watch.Elapsed > budget) break;
                try
                {
                    var result = EstimateOne(entry, data, system);
                    entry.LastUsedEstimate = result.Item1;
                    entry.LastUsedSource = result.Item2;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException
                                            || ex is NotSupportedException || ex is System.Security.SecurityException || ex is InvalidOperationException)
                {
                    Trace.WriteLine("Last use not estimated for " + entry.DisplayName + ": " + ex.Message);
                    entry.LastUsedEstimate = null;
                    entry.LastUsedSource = LastUsedSource.None;
                }
            }
        }

        /// <summary>The program files of an application that can tell when it was used: the icon file, then the likely main files.</summary>
        internal static List<string> CandidateFiles(ApplicationUninstallerEntry entry)
        {
            var result = new List<string>();

            void Add(string path)
            {
                if (string.IsNullOrWhiteSpace(path) || result.Count >= MaximumCandidates) return;
                var full = NormalizePath(path);
                if (full == null || !full.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return;
                if (result.Any(x => string.Equals(x, full, StringComparison.OrdinalIgnoreCase))) return;
                // The uninstaller says when the program was removed or repaired, not when it was used
                if (!string.IsNullOrEmpty(entry.UninstallerFullFilename) && string.Equals(NormalizePath(entry.UninstallerFullFilename), full, StringComparison.OrdinalIgnoreCase)) return;
                result.Add(full);
            }

            Add(entry.DisplayIcon);
            foreach (var file in entry.SortedExecutables ?? new string[0]) Add(file);
            return result;
        }

        private static (DateTime?, LastUsedSource) EstimateOne(ApplicationUninstallerEntry entry, Sources data, ILastUsedSystem system)
        {
            // A: a match by full path (or by the package family of a Store app)
            DateTime? best = null;
            if (!string.IsNullOrEmpty(entry.StoreAppFamilyName) && data.ByPackage.TryGetValue(entry.StoreAppFamilyName, out var package))
                best = package;

            var candidates = CandidateFiles(entry);
            foreach (var file in candidates)
                if (data.ByPath.TryGetValue(file, out var date) && (best == null || date > best)) best = date;
            if (best != null) return (best, LastUsedSource.UserAssistPath);

            // B: a match by the file name of the main file
            var primary = candidates.FirstOrDefault();
            var name = primary == null ? null : Path.GetFileName(primary);
            if (name != null && !IsGenericName(name))
            {
                DateTime? byName = null;
                var source = LastUsedSource.None;
                if (data.ByName.TryGetValue(name, out var assist)) { byName = assist; source = LastUsedSource.UserAssistName; }
                if (data.Prefetch.TryGetValue(name, out var prefetch) && (byName == null || prefetch > byName)) { byName = prefetch; source = LastUsedSource.Prefetch; }
                if (byName != null) return (byName, source);
            }

            // C: the last access time of the main file, when the file system keeps it
            if (primary != null && data.KeepsAccessTime == true)
            {
                var access = system.GetLastAccessTimeUtc(primary);
                // A time after the start of this process can be a read of the scan (the certificate check reads the file)
                if (access != null && access.Value >= EarliestDate && access.Value < data.ProcessStart && access.Value <= data.Now)
                    return (access.Value, LastUsedSource.AccessTime);
            }

            return (null, LastUsedSource.None);
        }

        internal static bool IsGenericName(string fileName)
        {
            var stem = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
            return GenericNames.Contains(stem) || stem.StartsWith("unins", StringComparison.Ordinal) || stem.StartsWith("uninstall", StringComparison.Ordinal);
        }

        internal static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                path = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
                return Path.IsPathRooted(path) && path.Length > 2 && path[1] == ':' ? Path.GetFullPath(path) : null;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                return null;
            }
        }

        /// <summary>The name of a UserAssist value: the letters are rotated by 13 places. The same rotation writes and reads it.</summary>
        internal static string Rot13(string text)
        {
            var builder = new StringBuilder(text.Length);
            foreach (var c in text)
            {
                if (c >= 'a' && c <= 'z') builder.Append((char)('a' + (c - 'a' + 13) % 26));
                else if (c >= 'A' && c <= 'Z') builder.Append((char)('A' + (c - 'A' + 13) % 26));
                else builder.Append(c);
            }

            return builder.ToString();
        }

        /// <summary>The time of the last start in a UserAssist record, or null when the record has none or the time is not a plausible date.</summary>
        internal static DateTime? ReadUserAssistTime(byte[] data, DateTime now)
        {
            if (data == null || data.Length < UserAssistTimeOffset + 8) return null;
            var ticks = BitConverter.ToInt64(data, UserAssistTimeOffset);
            if (ticks <= 0) return null;
            try
            {
                var time = DateTime.FromFileTimeUtc(ticks);
                return time >= EarliestDate && time <= now.AddDays(1) ? time : (DateTime?)null;
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        /// <summary>The sources, read once for all applications.</summary>
        private sealed class Sources
        {
            public readonly Dictionary<string, DateTime> ByPath = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, DateTime> ByName = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, DateTime> ByPackage = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, DateTime> Prefetch = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            public readonly bool? KeepsAccessTime;
            public readonly DateTime ProcessStart;
            public readonly DateTime Now;

            private static void Newest(Dictionary<string, DateTime> map, string key, DateTime value)
            {
                if (!map.TryGetValue(key, out var old) || value > old) map[key] = value;
            }

            public Sources(ILastUsedSystem system)
            {
                Now = system.UtcNow;
                ProcessStart = system.ProcessStartUtc;
                try
                {
                    foreach (var pair in system.ReadUserAssist(MaximumUserAssistValues) ?? Enumerable.Empty<KeyValuePair<string, byte[]>>())
                    {
                        var time = ReadUserAssistTime(pair.Value, Now);
                        if (time == null) continue;
                        var name = Rot13(pair.Key);
                        // A start of a shortcut or of an item that is not a file says nothing about a program file
                        if (name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) continue;

                        var bang = name.IndexOf('!');
                        if (bang > 0 && !name.Contains("\\"))
                        {
                            // The id of a Store app: the package family, a "!", and the id of the application
                            Newest(ByPackage, name.Substring(0, bang), time.Value);
                            continue;
                        }

                        var path = ResolveUserAssistPath(name, system);
                        if (path != null)
                        {
                            Newest(ByPath, path, time.Value);
                            Newest(ByName, Path.GetFileName(path), time.Value);
                        }
                    }
                }
                catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException || ex is InvalidOperationException)
                {
                    Trace.WriteLine("UserAssist not read: " + ex.Message);
                }

                try
                {
                    // Null: the folder needs administrator rights, so this source is skipped without a message
                    foreach (var file in system.ReadPrefetch(MaximumPrefetchFiles) ?? Enumerable.Empty<PrefetchFile>())
                    {
                        // The name is the file name of the program, a dash, the hash of the path, and ".pf"
                        var dash = file.FileName.LastIndexOf('-');
                        if (dash <= 0 || file.LastWriteUtc < EarliestDate || file.LastWriteUtc > Now.AddDays(1)) continue;
                        Newest(Prefetch, file.FileName.Substring(0, dash), file.LastWriteUtc);
                    }
                }
                catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException || ex is InvalidOperationException)
                {
                    Trace.WriteLine("Prefetch not read: " + ex.Message);
                }

                try
                {
                    KeepsAccessTime = system.KeepsLastAccessTime();
                }
                catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException)
                {
                    Trace.WriteLine("Last access setting not read: " + ex.Message);
                }
            }
        }

        /// <summary>
        ///     The full path of a UserAssist name: a path with a drive, or a known folder id and the rest of the path
        ///     (<c>{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\notepad.exe</c>). Null for any other form.
        /// </summary>
        internal static string ResolveUserAssistPath(string name, ILastUsedSystem system)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name[0] == '{')
            {
                var close = name.IndexOf('}');
                if (close < 0 || close + 2 > name.Length || name[close + 1] != '\\') return null;
                if (!Guid.TryParse(name.Substring(0, close + 1), out var id)) return null;
                var folder = system.ExpandKnownFolder(id);
                if (string.IsNullOrEmpty(folder)) return null;
                name = Path.Combine(folder, name.Substring(close + 2));
            }

            var full = NormalizePath(name);
            return full != null && full.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? full : null;
        }

        /// <summary>The text of an estimate for the JSON output of the console: ISO 8601 in UTC, or null.</summary>
        internal static string ToIso(DateTime? value)
        {
            return value == null ? null : value.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }
    }
}
