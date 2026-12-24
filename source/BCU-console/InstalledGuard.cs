using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using UninstallTools;
using UninstallTools.Junk.Containers;

namespace BCU_console
{
    /// <summary>
    ///     Decides whether a name, a folder or a registry key could belong to an application that is still
    ///     installed. When in doubt the answer is yes: a wrong "yes" keeps a leftover, a wrong "no" deletes a live file.
    /// </summary>
    internal static class InstalledGuard
    {
        private const int MinimumNameLength = 3;

        /// <summary>Lower case, trimmed, runs of white space collapsed to one space.</summary>
        public static string NormalizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;
            return string.Join(" ", name.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        }

        /// <summary>Lower case letters and digits only: "Spectra PDF", "spectra-pdf" and "SpectraPDF" are the same.</summary>
        public static string Squash(string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;
            var builder = new StringBuilder(name.Length);
            foreach (var c in name)
            {
                if (char.IsLetterOrDigit(c))
                    builder.Append(char.ToLowerInvariant(c));
            }
            return builder.ToString();
        }

        private static readonly HashSet<string> TrailingTokens = new(StringComparer.Ordinal)
        {
            "x64", "x86", "x32", "amd64", "arm64", "arm", "ia64", "win32", "win64", "64bit", "32bit", "bit",
            "ce", "community", "edition", "pro", "professional", "enterprise", "ultimate", "premium", "free", "lite",
            "portable", "beta", "alpha", "preview", "rc", "lts", "home", "standard", "personal", "trial", "demo",
            "release", "version", "ver", "build", "final", "user", "current", "machine", "en", "us",
            "inc", "ltd", "llc", "gmbh", "corp", "corporation", "co", "company", "limited", "ag", "sa", "bv", "srl"
        };

        private static bool IsVersionToken(string token)
        {
            var i = token[0] == 'v' && token.Length > 1 ? 1 : 0;
            if (!char.IsDigit(token[i]))
                return false;
            while (i < token.Length && char.IsDigit(token[i]))
                i++;
            // One trailing letter, as in "2024a"
            return i >= token.Length - 1;
        }

        /// <summary>
        ///     <see cref="Squash" /> without the version, architecture, edition and company words at the end:
        ///     "DBeaver 26.3.1", "DBeaver CE" and "dbeaver (x64)" are all "dbeaver". The first word always stays.
        /// </summary>
        public static string Canonical(string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;

            var tokens = new List<string>();
            var builder = new StringBuilder();
            foreach (var c in name)
            {
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(char.ToLowerInvariant(c));
                }
                else if (builder.Length > 0)
                {
                    tokens.Add(builder.ToString());
                    builder.Clear();
                }
            }
            if (builder.Length > 0)
                tokens.Add(builder.ToString());

            var count = tokens.Count;
            while (count > 1 && (TrailingTokens.Contains(tokens[count - 1]) || IsVersionToken(tokens[count - 1])))
                count--;
            return string.Concat(tokens.Take(count));
        }

        private static string[] Forms(string name)
        {
            var squashed = Squash(name);
            var canonical = Canonical(name);
            if (squashed.Length == 0)
                return Array.Empty<string>();
            return squashed == canonical ? new[] { squashed } : new[] { squashed, canonical };
        }

        /// <summary>
        ///     True when the names are equal, or one contains the other. Case, spacing, punctuation and the
        ///     version, architecture and edition words at the end of a name make no difference.
        /// </summary>
        public static bool NamesOverlap(string a, string b)
        {
            var left = NormalizeName(a);
            var right = NormalizeName(b);
            if (left.Length == 0 || right.Length == 0)
                return false;
            if (left == right)
                return true;
            if ((right.Length >= MinimumNameLength && left.Contains(right, StringComparison.Ordinal)) ||
                (left.Length >= MinimumNameLength && right.Contains(left, StringComparison.Ordinal)))
                return true;

            foreach (var x in Forms(a))
            {
                foreach (var y in Forms(b))
                {
                    if (x == y ||
                        (y.Length >= MinimumNameLength && x.Contains(y, StringComparison.Ordinal)) ||
                        (x.Length >= MinimumNameLength && y.Contains(x, StringComparison.Ordinal)))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        ///     A folder or key name that is, or starts with, the name or publisher of an installed application, or
        ///     the other way round ("Scooter Software" for "Scooter Software Inc.", "DBeaverData" for "DBeaver 26.3.1",
        ///     "spectrapdf" for "Spectra PDF").
        /// </summary>
        public static bool NameLooksLike(string segment, string installedName)
        {
            var left = NormalizeName(segment);
            var right = NormalizeName(installedName);
            if (left.Length < MinimumNameLength || right.Length < MinimumNameLength)
                return false;
            if (left == right ||
                right.StartsWith(left + " ", StringComparison.Ordinal) ||
                left.StartsWith(right + " ", StringComparison.Ordinal))
                return true;

            foreach (var x in Forms(segment))
            {
                foreach (var y in Forms(installedName))
                {
                    if (x.Length >= MinimumNameLength && y.Length >= MinimumNameLength &&
                        (x.StartsWith(y, StringComparison.Ordinal) || y.StartsWith(x, StringComparison.Ordinal)))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        ///     The installed application whose name, publisher or install folder name overlaps the given name or
        ///     publisher, or is tied to it by the matcher of the junk scanners. Null when there is none.
        /// </summary>
        public static ApplicationUninstallerEntry FindConflictingApplication(string name, string publisher,
            IEnumerable<ApplicationUninstallerEntry> installed)
        {
            var apps = installed as IList<ApplicationUninstallerEntry> ?? installed.ToList();
            foreach (var app in apps)
            {
                foreach (var given in new[] { name, publisher })
                {
                    if (NamesOverlap(given, app.DisplayName) || NamesOverlap(given, app.Publisher))
                        return app;
                }
            }

            var index = new InstalledIndex(apps);
            foreach (var given in new[] { name, publisher })
            {
                var owner = index.FindOwner(given, sameFirstWord: false);
                if (owner != null)
                    return owner;
            }
            return null;
        }

        // --- paths

        private static readonly ConcurrentDictionary<string, string> ResolveCache = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        ///     The real folder behind a path: no extended-length prefix, administrative shares of this
        ///     machine mapped to the drive, short names expanded, and links, junctions and subst drives followed.
        ///     Returns null for an empty or invalid path.
        /// </summary>
        public static string ResolvePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            return ResolveCache.GetOrAdd(path, ResolveUncached);
        }

        private static string ResolveUncached(string path)
        {
            string full;
            try
            {
                full = Path.GetFullPath(StripPrefixes(path.Trim().Trim('"'))).TrimEnd('\\');
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }

            // Follow links through the longest part of the path that exists
            var existing = full;
            var rest = string.Empty;
            while (existing.Length > 3 && !Directory.Exists(existing) && !File.Exists(existing))
            {
                var parent = Path.GetDirectoryName(existing);
                if (string.IsNullOrEmpty(parent))
                    break;
                rest = existing.Substring(parent.TrimEnd('\\').Length) + rest;
                existing = parent;
            }

            var final = FinalPath(existing);
            return (final == null ? full : final.TrimEnd('\\') + rest).TrimEnd('\\');
        }

        /// <summary>Drops \\?\, \\.\ and \\?\UNC\ prefixes and maps \\localhost\C$ and \\&lt;this machine&gt;\C$ to C:\.</summary>
        internal static string StripPrefixes(string path)
        {
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
                path = @"\\" + path.Substring(8);
            else if (path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal))
                path = path.Substring(4);

            if (path.StartsWith(@"\\", StringComparison.Ordinal))
            {
                var parts = path.Substring(2).Split('\\', 3);
                if (parts.Length >= 2 && IsThisMachine(parts[0]) && parts[1].Length == 2 && parts[1][1] == '$' && char.IsLetter(parts[1][0]))
                    return parts[1][0] + @":\" + (parts.Length == 3 ? parts[2] : string.Empty);
            }
            return path;
        }

        private static bool IsThisMachine(string host) =>
            host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1" || host == "::1" ||
            host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
            uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder buffer, uint length, uint flags);

        private static string FinalPath(string path)
        {
            try
            {
                // FILE_FLAG_BACKUP_SEMANTICS opens directories, no access rights are requested
                using var handle = CreateFile(path, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero);
                if (handle.IsInvalid)
                    return null;

                var buffer = new StringBuilder(1024);
                var length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);
                if (length == 0 || length >= buffer.Capacity)
                    return null;

                var result = buffer.ToString();
                return StripPrefixes(result);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static bool IsSameOrInside(string path, string folder) =>
            string.Equals(path, folder, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase);

        /// <summary>True when the two folders are the same, or one is inside the other, after resolving links.</summary>
        public static bool Overlaps(string a, string b)
        {
            var left = ResolvePath(a);
            var right = ResolvePath(b);
            return left != null && right != null && (IsSameOrInside(left, right) || IsSameOrInside(right, left));
        }

        private static IReadOnlyList<string> _nameRoots;

        /// <summary>
        ///     Folders whose direct children are named after a vendor or a program: the program folders and
        ///     the application data folders. Tests replace the list.
        /// </summary>
        public static IReadOnlyList<string> NameRoots
        {
            get => _nameRoots ??= DefaultNameRoots();
            set => _nameRoots = value;
        }

        private static IReadOnlyList<string> DefaultNameRoots()
        {
            var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var folders = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                string.IsNullOrEmpty(user) ? null : Path.Combine(user, "AppData", "LocalLow"),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
            };
            return folders.Where(x => !string.IsNullOrEmpty(x)).Select(ResolvePath).Where(x => x != null)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        ///     True when the folder is, or is inside, a folder directly under a name root (Program Files, AppData,
        ///     ProgramData, ...) that is named like an installed application or its publisher.
        /// </summary>
        public static bool IsNamedLikeInstalledApplication(string path, IEnumerable<ApplicationUninstallerEntry> installed,
            out string owner)
        {
            owner = null;
            var resolved = ResolvePath(path);
            if (resolved == null)
                return false;

            foreach (var root in NameRoots)
            {
                if (!resolved.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase))
                    continue;

                var first = resolved.Substring(root.Length + 1).Split('\\')[0];
                foreach (var app in installed)
                {
                    if (NameLooksLike(first, app.DisplayName) || NameLooksLike(first, app.Publisher))
                    {
                        owner = app.DisplayName;
                        return true;
                    }
                }
            }
            return false;
        }

        private static readonly HashSet<string> SharedFolderNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Common Files", "dotnet", "NuGet", "MSBuild", "Reference Assemblies", "ModifiableWindowsApps", "WindowsApps",
            "Internet Explorer", "Uninstall Information", "IIS", "IIS Express", "PowerShell", "Package Cache",
            "Application Verifier", "InstallShield Installation Information", "MSECache", "PackageManagement"
        };

        /// <summary>
        ///     True when the folder is, or is inside, a folder directly under a name root that Windows or a shared
        ///     Microsoft component owns: every "Windows..." and "Microsoft..." folder and a fixed list (dotnet, NuGet,
        ///     MSBuild, Reference Assemblies, ModifiableWindowsApps, ...). No uninstall entry names these folders.
        /// </summary>
        public static bool IsSharedSystemFolder(string path, out string folder)
        {
            folder = null;
            var resolved = ResolvePath(path);
            if (resolved == null)
                return false;

            // The deepest root decides: the Start Menu is inside AppData\Roaming\Microsoft and is not a Microsoft folder
            var root = NameRoots.Where(r => resolved.StartsWith(r + "\\", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.Length).FirstOrDefault();
            if (root == null)
                return false;

            var first = resolved.Substring(root.Length + 1).Split('\\')[0];
            if (!first.StartsWith("Windows", StringComparison.OrdinalIgnoreCase) &&
                !first.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase) &&
                !SharedFolderNames.Contains(first))
                return false;

            folder = first;
            return true;
        }

        // Names of folders and keys that say where an item is, not whose it is
        private static readonly HashSet<string> StructuralNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Users", "Public", "Default", "Desktop", "Documents", "Program Files", "Program Files (x86)", "ProgramData",
            "AppData", "Local", "LocalLow", "Roaming", "Temp", "Tmp", "Start Menu", "Programs", "Startup",
            "HKEY_LOCAL_MACHINE", "HKEY_CURRENT_USER", "HKEY_USERS", "HKEY_CLASSES_ROOT", "HKEY_CURRENT_CONFIG",
            "HKLM", "HKCU", "HKU", "HKCR", "SOFTWARE", "WOW6432Node", "Classes", "SYSTEM", "CurrentControlSet",
            "ControlSet001", "ControlSet002", "Control", "Services", "CurrentVersion", "CLSID", "Interface", "TypeLib"
        };

        private static IReadOnlyList<string> _profileRoots;

        private static IReadOnlyList<string> ProfileRoots => _profileRoots ??= new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.GetEnvironmentVariable("PUBLIC"),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            }.Where(x => !string.IsNullOrEmpty(x)).Select(ResolvePath).Where(x => x != null)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>
        ///     The folder and file names of a path that can name an owner: the part below the deepest name root or
        ///     profile folder, without structural names such as AppData. The last name is also given without its extension.
        /// </summary>
        public static List<string> PathSegments(string path)
        {
            var result = new List<string>();
            var resolved = ResolvePath(path);
            if (resolved == null)
                return result;

            var root = NameRoots.Concat(ProfileRoots)
                .Where(r => resolved.StartsWith(r + "\\", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.Length).FirstOrDefault();
            var rest = root != null ? resolved.Substring(root.Length + 1) : resolved;

            var parts = rest.Split('\\', StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                if ((root == null && i == 0 && part.EndsWith(":", StringComparison.Ordinal)) || StructuralNames.Contains(part))
                    continue;
                result.Add(part);
            }

            if (result.Count > 0)
                AddWithoutExtension(result, result[result.Count - 1]);
            return result;
        }

        private static void AddWithoutExtension(List<string> list, string name)
        {
            var dot = name.LastIndexOf('.');
            if (dot > 0)
                list.Add(name.Substring(0, dot));
        }

        /// <summary>The key names of a registry path that can name an owner: all but the hive and structural keys.</summary>
        public static List<string> KeySegments(string keyPath)
        {
            if (string.IsNullOrWhiteSpace(keyPath))
                return new List<string>();
            return keyPath.Split('\\', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim())
                .Where(x => x.Length > 0 && !StructuralNames.Contains(x)).ToList();
        }

        private static readonly char[] TextSeparators = { '\\', '/', '"', '\'', ',', ';', '|', '=', '<', '>', '(', ')', '[', ']', '\t', '\r', '\n', '\0' };

        /// <summary>
        ///     The names inside free text, such as the data of a registry value or a command line: the parts
        ///     between path separators, quotes and brackets, each also without its extension.
        /// </summary>
        public static List<string> TextSegments(string text)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
                return result;

            foreach (var raw in text.Split(TextSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                var part = raw.Trim();
                if (part.Length == 0 || StructuralNames.Contains(part) || (part.Length == 2 && part[1] == ':'))
                    continue;
                result.Add(part);
                AddWithoutExtension(result, part);
            }
            return result;
        }

        /// <summary>Reads the data of a registry value as text. Tests replace it. Null when the value can not be read.</summary>
        public static Func<RegistryValueJunk, string> ValueData { get; set; } = ReadValueData;

        /// <summary>Returned by <see cref="KeyData" /> for a key with more content than is read. Such a key is kept.</summary>
        public const string TooLarge = "\0too large";

        /// <summary>
        ///     Reads everything in a registry key that can name an owner, as lines of text: the names of its
        ///     values, their text data, and the same for the keys below it with their names (four levels). Tests replace it.
        ///     Null when the key can not be read. A key such as HKLM\SOFTWARE\Khronos belongs to every application
        ///     that has a value or a key in it.
        /// </summary>
        public static Func<RegistryKeyJunk, string> KeyData { get; set; } = ReadKeyData;

        private const int MaximumEntriesRead = 3000;
        private const int KeyDepthRead = 4;

        private static string ReadKeyData(RegistryKeyJunk junk)
        {
            try
            {
                using var key = junk.OpenRegKey();
                if (key == null)
                    return null;

                var builder = new StringBuilder();
                var remaining = MaximumEntriesRead;
                return AppendContent(key, KeyDepthRead, builder, ref remaining) ? builder.ToString() : TooLarge;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
            {
                return TooLarge;
            }
        }

        /// <returns>False when the key has more content than is read.</returns>
        private static bool AppendContent(Microsoft.Win32.RegistryKey key, int depth, StringBuilder builder, ref int remaining)
        {
            foreach (var name in key.GetValueNames())
            {
                if (remaining-- <= 0)
                    return false;
                builder.Append(name).Append('\n');
                var data = key.GetValue(name, null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (data is string text)
                    builder.Append(text).Append('\n');
                else if (data is string[] many)
                    builder.Append(string.Join("\n", many)).Append('\n');
            }

            var subKeys = key.GetSubKeyNames();
            if (subKeys.Length > 0 && depth == 0)
                return false;

            foreach (var name in subKeys)
            {
                if (remaining-- <= 0)
                    return false;
                builder.Append(name).Append('\n');
                using var sub = key.OpenSubKey(name);
                if (sub == null || !AppendContent(sub, depth - 1, builder, ref remaining))
                    return false;
            }
            return true;
        }

        /// <summary>
        ///     True when a registry value can be exported before it is deleted: text values only. Tests replace it.
        ///     A value that does not exist needs no backup.
        /// </summary>
        public static Func<RegistryValueJunk, bool> CanBackUpValue { get; set; } = ValueIsText;

        private static bool ValueIsText(RegistryValueJunk junk)
        {
            try
            {
                using var key = junk.OpenRegKey();
                if (key == null || key.GetValue(junk.ValueName) == null)
                    return true;
                var kind = key.GetValueKind(junk.ValueName);
                return kind is Microsoft.Win32.RegistryValueKind.String or Microsoft.Win32.RegistryValueKind.ExpandString;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
            {
                return false;
            }
        }

        private static IReadOnlyList<string> _programRoots;

        /// <summary>
        ///     The only folders that hold leftovers: Program Files, Program Files (x86), ProgramData, and the
        ///     roaming and local application data of the user. Tests replace the list.
        /// </summary>
        public static IReadOnlyList<string> ProgramRoots
        {
            get => _programRoots ??= new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                }.Where(x => !string.IsNullOrEmpty(x)).Select(ResolvePath).Where(x => x != null)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            set => _programRoots = value;
        }

        // Folders directly under a program root that hold the data of many applications
        private static readonly HashSet<string> ContainerNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Temp", "Tmp", "Programs", "Packages", "Common Files", "Start Menu", "Desktop", "Documents", "Application Data",
            "Local", "LocalLow", "Roaming", "Default", "Public", "Users"
        };

        // Profile folders of browsers, below the local or roaming application data
        private static readonly string[] BrowserProfileFolders =
        {
            @"Google\Chrome\User Data", @"Google\Chrome Beta\User Data", @"Google\Chrome SxS\User Data", @"Chromium\User Data",
            @"Microsoft\Edge\User Data", @"BraveSoftware\Brave-Browser\User Data", @"Vivaldi\User Data",
            @"Opera Software", @"Mozilla\Firefox", @"Mozilla\Thunderbird", @"Thunderbird", @"Waterfox", @"LibreWolf",
            @"Yandex\YandexBrowser\User Data", @"Arc\User Data", @"zen"
        };

        /// <summary>
        ///     True when the path is not a possible leftover by its place alone: not below a program root (a drive
        ///     root, a folder of the user profile outside AppData such as Documents, Desktop, OneDrive or .ssh, any other
        ///     folder), a program root itself, a folder directly under one that many applications share, or the
        ///     profile folder of a browser (or a folder that holds it).
        /// </summary>
        public static bool IsOutsideLeftoverPlaces(string path, out string reason)
        {
            reason = null;
            var resolved = ResolvePath(path);
            if (resolved == null)
            {
                reason = "the path can not be resolved";
                return true;
            }

            var root = ProgramRoots.Where(r => IsSameOrInside(resolved, r)).OrderByDescending(r => r.Length).FirstOrDefault();
            if (root == null)
            {
                reason = "is not below Program Files, ProgramData or the application data folders";
                return true;
            }
            if (resolved.Length == root.Length)
            {
                reason = "is a program root folder";
                return true;
            }

            var relative = resolved.Substring(root.Length + 1);
            if (!relative.Contains('\\') && ContainerNames.Contains(relative))
            {
                reason = $"\"{relative}\" holds the data of many applications";
                return true;
            }

            foreach (var browser in BrowserProfileFolders)
            {
                if (IsSameOrInside(relative, browser) || IsSameOrInside(browser, relative))
                {
                    reason = "is, holds or is inside the profile folder of a browser";
                    return true;
                }
            }
            return false;
        }

        private static IReadOnlyList<string> _packageRoots;

        /// <summary>Folders whose direct children are named after Store package families. Tests replace the list.</summary>
        public static IReadOnlyList<string> PackageRoots
        {
            get => _packageRoots ??= new[] { Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) }
                .Where(x => !string.IsNullOrEmpty(x)).Select(x => ResolvePath(Path.Combine(x, "Packages"))).Where(x => x != null).ToList();
            set => _packageRoots = value;
        }

        /// <summary>The Store package family that the path is the data folder of (or is inside), or null.</summary>
        public static string PackageFamilyOf(string path)
        {
            var resolved = ResolvePath(path);
            if (resolved == null)
                return null;

            foreach (var root in PackageRoots)
            {
                if (resolved.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase))
                    return resolved.Substring(root.Length + 1).Split('\\')[0];
            }
            return null;
        }

        /// <summary>The first word of a name in lower case, or null when it is shorter than two characters or a number.</summary>
        public static string FirstWord(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            var start = 0;
            while (start < name.Length && !char.IsLetterOrDigit(name[start]))
                start++;
            var end = start;
            while (end < name.Length && char.IsLetterOrDigit(name[end]))
                end++;

            var word = name.Substring(start, end - start).ToLowerInvariant();
            return word.Length >= 2 && word.Any(char.IsLetter) ? word : null;
        }

        private static string ReadValueData(RegistryValueJunk junk)
        {
            try
            {
                using var key = junk.OpenRegKey();
                var data = key?.GetValue(junk.ValueName, null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames);
                return data switch
                {
                    null => null,
                    string[] many => string.Join("\n", many),
                    byte[] => null,
                    _ => data.ToString()
                };
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
            {
                return null;
            }
        }

        // --- registry

        /// <summary>
        ///     The part of a registry path below HKLM\SOFTWARE or HKCU\SOFTWARE (and Wow6432Node), split in keys.
        ///     Null for a key outside the software hives.
        /// </summary>
        internal static string[] SoftwareSegments(string keyPath)
        {
            if (string.IsNullOrWhiteSpace(keyPath))
                return null;

            var parts = keyPath.Trim().Trim('\\').Split('\\', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !parts[1].Equals("SOFTWARE", StringComparison.OrdinalIgnoreCase))
                return null;

            var skip = 2;
            if (parts.Length > 2 && parts[2].Equals("WOW6432Node", StringComparison.OrdinalIgnoreCase))
                skip = 3;
            return parts.Skip(skip).ToArray();
        }

        /// <summary>
        ///     True when the key is the vendor key or the product key of an installed application, or inside
        ///     one, or a parent of one (HKLM\SOFTWARE\Scooter Software when Scooter Software has an installed program).
        /// </summary>
        public static bool IsVendorOrProductKey(string keyPath, IEnumerable<ApplicationUninstallerEntry> installed,
            out string owner)
        {
            owner = null;
            var segments = SoftwareSegments(keyPath);
            if (segments == null || segments.Length == 0)
                return false;

            // Vendor\Product is the usual layout, so the first two keys name the application
            var named = segments.Take(2).ToList();
            foreach (var app in installed)
            {
                if (named.Any(s => NameLooksLike(s, app.DisplayName) || NameLooksLike(s, app.Publisher)))
                {
                    owner = app.DisplayName;
                    return true;
                }
            }
            return false;
        }

        public static bool IsRegistryKey(IJunkResult junk, out string key)
        {
            key = (junk as RegistryKeyJunk)?.FullRegKeyPath;
            return key != null;
        }
    }
}
