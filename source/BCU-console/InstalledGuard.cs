using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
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
        ///     True for a word that says what kind of thing an item is and names no product: "app", "apps",
        ///     "program", "data", "update" and the other words of <see cref="ConfidenceGenerators.IsGenericName" />.
        ///     Many applications have a folder, a file or a value with such a name, and many product names start
        ///     with one ("App Resolver", "Data Lifeguard"). A version at the end makes no difference: "app-1.2.3"
        ///     is the version folder of every Squirrel application.
        /// </summary>
        public static bool IsGenericWord(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            var words = name.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                .SelectMany(x => x.Split('_', '-', '.')).Where(x => x.Length > 0).Select(x => x.ToLowerInvariant()).ToList();
            var count = words.Count;
            while (count > 1 && words[count - 1].All(char.IsLetterOrDigit) && IsVersionToken(words[count - 1]))
                count--;
            return ConfidenceGenerators.IsGenericName(string.Join(" ", words.Take(count)));
        }

        /// <summary>
        ///     A folder or key name that is, or starts with, the name or publisher of an installed application, or
        ///     the other way round ("Scooter Software" for "Scooter Software Inc.", "DBeaverData" for "DBeaver 26.3.1",
        ///     "spectrapdf" for "Spectra PDF"). A generic word (<see cref="IsGenericWord" />) is the name of an
        ///     installed application only when the two names are equal without case, spaces and punctuation: "app" is
        ///     not "App Resolver", and "Launcher_3" is "Launcher 3".
        /// </summary>
        public static bool NameLooksLike(string segment, string installedName)
        {
            var left = NormalizeName(segment);
            var right = NormalizeName(installedName);
            if (left.Length < MinimumNameLength || right.Length < MinimumNameLength)
                return false;
            // Case and the separators of a name make no difference: "Launcher_3" is the folder of "Launcher 3"
            if (IsGenericWord(segment))
                return left == right || Squash(segment) == Squash(installedName);
            if (left == right ||
                right.StartsWith(left + " ", StringComparison.Ordinal) ||
                left.StartsWith(right + " ", StringComparison.Ordinal))
                return true;

            foreach (var x in Forms(segment))
            {
                foreach (var y in Forms(installedName))
                {
                    if (x.Length < MinimumNameLength || y.Length < MinimumNameLength)
                        continue;
                    // The installed name may be longer and start with the name of the item ("VisualStudio" for
                    // "Visual Studio Code", "7zip" for "7-Zip ZS"). That direction protects, so it stays.
                    // The name of the item may be longer than the installed name only when the rest is a generic
                    // word ("DBeaverData" for "DBeaver"): "GitHubDesktop" is not "Git"
                    if (x == y || y.StartsWith(x, StringComparison.Ordinal) || IsNameWithGenericEnd(x, y))
                        return true;
                }
            }
            return false;
        }

        /// <summary>True when the name is the other name followed by a generic word: "dbeaverdata" and "dbeaver".</summary>
        private static bool IsNameWithGenericEnd(string name, string start)
        {
            if (name.Length <= start.Length || !name.StartsWith(start, StringComparison.Ordinal))
                return false;
            // A version number is a generic end too: "python313" is the folder of "Python 3.12"
            var rest = name.Substring(start.Length);
            return rest.All(char.IsDigit) || ConfidenceGenerators.IsGenericName(rest);
        }

        /// <summary>The words of a name: runs of letters and digits, in lower case.</summary>
        internal static List<string> Words(string name)
        {
            var words = new List<string>();
            if (string.IsNullOrEmpty(name))
                return words;

            var builder = new StringBuilder();
            foreach (var c in name)
            {
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(char.ToLowerInvariant(c));
                }
                else if (builder.Length > 0)
                {
                    words.Add(builder.ToString());
                    builder.Clear();
                }
            }
            if (builder.Length > 0)
                words.Add(builder.ToString());
            return words;
        }

        /// <summary>
        ///     True when the text holds the words of the name next to each other and whole: "com.spectrapdf.app" and
        ///     "SpectraPDF.ExplorerCommands" hold "spectrapdf", and "my-spectra-pdf" holds it in two words.
        ///     "githubdesktop" does not hold "git", and "windowsnotepad" does not hold "notepad".
        /// </summary>
        internal static bool HoldsWords(string text, string squashedName) => HoldsWords(Words(text), squashedName);

        /// <summary>The same check for the words of a text that the caller made once.</summary>
        internal static bool HoldsWords(IReadOnlyList<string> words, string squashedName)
        {
            if (string.IsNullOrEmpty(squashedName))
                return false;

            for (var first = 0; first < words.Count; first++)
            {
                var joined = new StringBuilder();
                for (var last = first; last < words.Count && joined.Length < squashedName.Length; last++)
                {
                    joined.Append(words[last]);
                    if (joined.Length == squashedName.Length && joined.ToString() == squashedName)
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        ///     True when the text starts with the words of the name: "Notepad++ (64-bit)" starts with "notepad", and
        ///     "Windows Notepad" does not.
        /// </summary>
        internal static bool StartsWithWords(string text, string squashedName) => StartsWithWords(Words(text), squashedName);

        /// <summary>The same check for the words of a text that the caller made once.</summary>
        internal static bool StartsWithWords(IReadOnlyList<string> words, string squashedName)
        {
            if (string.IsNullOrEmpty(squashedName))
                return false;

            var joined = new StringBuilder();
            foreach (var word in words)
            {
                joined.Append(word);
                if (joined.Length >= squashedName.Length)
                    return joined.ToString() == squashedName;
            }
            return false;
        }

        /// <summary>
        ///     True when the words of an installed name hold the squashed name of an item as a whole group of words,
        ///     and the group is the start of the name ("Notepad++ (64-bit)" for "notepad"), or more words follow it
        ///     ("Mozilla Firefox ESR" for "Firefox", "Adobe Acrobat Reader DC" for "Acrobat Reader", "Microsoft Edge
        ///     WebView2 Runtime" for "WebView2"), or only the publisher comes before it ("Mozilla Firefox" for
        ///     "Firefox"). The last words of a name behind other words do not count: "Easy Access Keyboard Shortcuts"
        ///     is not "ShortCuts", and "Windows Notepad" is not "Notepad++".
        /// </summary>
        internal static bool HoldsWordGroup(IReadOnlyList<string> installedWords, string squashedItem, string canonicalPublisher)
        {
            if (string.IsNullOrEmpty(squashedItem) || installedWords.Count == 0)
                return false;
            // One short word inside a longer name is too weak a link
            if (installedWords.Count < 2 && squashedItem.Length < 6)
                return false;

            for (var first = 0; first < installedWords.Count; first++)
            {
                var joined = new StringBuilder();
                for (var last = first; last < installedWords.Count && joined.Length < squashedItem.Length; last++)
                {
                    joined.Append(installedWords[last]);
                    if (joined.Length != squashedItem.Length || joined.ToString() != squashedItem)
                        continue;
                    if (first == 0 || last < installedWords.Count - 1)
                        return true;
                    // The group ends the name: the words before it must be the publisher
                    return !string.IsNullOrEmpty(canonicalPublisher) &&
                           string.Concat(installedWords.Take(first)) == canonicalPublisher;
                }
            }
            return false;
        }

        private const string PlatformVendor = "microsoft";

        /// <summary>
        ///     True for a name that is only the vendor of Windows: "Microsoft", "Microsoft Corporation". Every
        ///     computer has applications of this publisher, and Windows keeps the items of all applications in
        ///     folders and keys with this name ("SOFTWARE\Microsoft", "AppData\Roaming\Microsoft"). So the word
        ///     alone names no application: "Microsoft Visual Studio Code" is not "Microsoft Edge".
        /// </summary>
        public static bool IsPlatformVendorName(string name) => Canonical(name) == PlatformVendor;

        /// <summary>
        ///     The installed application whose name, publisher or install folder name overlaps the given name or
        ///     publisher, or is tied to it by the matcher of the junk scanners. Null when there is none.
        ///     A publisher that is only the vendor of Windows ties nothing: see <see cref="IsPlatformVendorName" />.
        ///     A given name that is only that vendor still matches every application of the vendor.
        /// </summary>
        public static ApplicationUninstallerEntry FindConflictingApplication(string name, string publisher,
            IEnumerable<ApplicationUninstallerEntry> installed)
        {
            var apps = installed as IList<ApplicationUninstallerEntry> ?? installed.ToList();
            var givenNames = IsPlatformVendorName(publisher) ? new[] { name } : new[] { name, publisher };
            foreach (var app in apps)
            {
                foreach (var given in givenNames)
                {
                    if (NamesOverlap(given, app.DisplayName))
                        return app;
                    if ((!IsPlatformVendorName(app.Publisher) || IsPlatformVendorName(given)) && NamesOverlap(given, app.Publisher))
                        return app;
                }
            }

            var index = new InstalledIndex(apps);
            foreach (var given in givenNames)
            {
                var owner = index.FindOwner(given, sameFirstWord: false);
                if (owner != null)
                    return owner;
            }
            return null;
        }

        // Path comparison lives in UninstallTools.Junk.PathResolver

        public static string ResolvePath(string path) => PathResolver.ResolvePath(path);

        internal static string StripPrefixes(string path) => PathResolver.StripPrefixes(path);

        private static bool IsSameOrInside(string path, string folder) => PathResolver.IsSameOrInside(path, folder);

        /// <summary>True when the two folders are the same, or one is inside the other, after resolving links.</summary>
        public static bool Overlaps(string a, string b) => PathResolver.Overlaps(a, b);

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

            // The deepest root decides: the Start Menu is inside AppData\Roaming\Microsoft, and a shortcut in it
            // is not an item of an application or a publisher named Microsoft
            var root = NameRoots.Where(r => resolved.StartsWith(r + "\\", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.Length).FirstOrDefault();
            if (root == null)
                return false;

            var first = resolved.Substring(root.Length + 1).Split('\\')[0];
            foreach (var app in installed)
            {
                if (NameLooksLike(first, app.DisplayName) || NameLooksLike(first, app.Publisher))
                {
                    owner = app.DisplayName;
                    return true;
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

        /// <summary>
        ///     The names in free text. A text that is a path inside the install folder of the application gives the
        ///     names of <see cref="PathSegmentsBelowInstallParent" />: the Installer\Folders value of
        ///     "...\Programs\Python\Python313\" is not a name of the installed "Python Launcher".
        /// </summary>
        internal static List<string> TextSegmentsBelowInstallParent(string text, ApplicationUninstallerEntry app,
            IEnumerable<ApplicationUninstallerEntry> installed = null)
        {
            var trimmed = text?.Trim().Trim('"');
            if (app != null && !string.IsNullOrEmpty(trimmed) && trimmed.Length > 3 && Path.IsPathFullyQualified(trimmed))
            {
                var segments = PathSegmentsBelowInstallParent(trimmed, app, installed);
                if (segments.Count > 0)
                    return segments;
            }
            return TextSegments(text);
        }

        /// <summary>The key names of a registry path that can name an owner: all but the hive and structural keys.</summary>
        public static List<string> KeySegments(string keyPath)
        {
            if (string.IsNullOrWhiteSpace(keyPath))
                return new List<string>();
            var result = new List<string>();
            string previous = null;
            var belowSharedClass = false;
            // "Microsoft", "Windows" and "Windows NT" at the top of the software hive hold the items of every
            // application, so they name no owner
            IEnumerable<string> parts = ApplicationListEntry(keyPath) ?? WindowsKeyParts(keyPath, out _)
                                        ?? keyPath.Split('\\', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts.Select(x => x.Trim()))
            {
                if (part.Length == 0)
                    continue;

                // "Classes\Directory" and "Classes\Directory\Background" are classes of Windows, not names of an owner
                var isSharedClass = previous != null && ClassRootNames.Contains(previous) && SharedClassNames.Contains(part);
                var isBackground = belowSharedClass && part.Equals("Background", StringComparison.OrdinalIgnoreCase);
                belowSharedClass = isSharedClass;
                previous = part;

                if (isSharedClass || isBackground || StructuralNames.Contains(part) || ShellKeyNames.Contains(part))
                    continue;
                result.Add(part);
            }
            return result;
        }

        /// <summary>
        ///     Key names that Windows defines for the commands of a class. Every program that adds a context menu
        ///     command has keys with these names, so they name no owner: "shell" is not the key of PowerShell.
        /// </summary>
        private static readonly HashSet<string> ShellKeyNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "shell", "shellex", "command", "ddeexec", "ContextMenuHandlers", "DefaultIcon"
        };

        private static readonly HashSet<string> ClassRootNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Classes", "HKEY_CLASSES_ROOT", "HKCR"
        };

        /// <summary>Classes of Windows that hold the context menu commands of files, folders and drives.</summary>
        private static readonly HashSet<string> SharedClassNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "*", "AllFilesystemObjects", "Directory", "Drive", "Folder", "DesktopBackground", "LibraryFolder"
        };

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
                if (part.Length == 0 || StructuralNames.Contains(part) || ShellKeyNames.Contains(part) || (part.Length == 2 && part[1] == ':'))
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

        /// <summary>
        ///     True when the segment names the removed application (or a product of it) and not the installed one:
        ///     "Mozilla Firefox" and "Firefox" for the removed "Mozilla Firefox (x64 en-US)" next to the installed
        ///     "Mozilla Thunderbird". The name of the publisher alone names no product, so it stays with the installed
        ///     application.
        /// </summary>
        internal static bool NamesRemovedProduct(string segment, ApplicationUninstallerEntry removed, ApplicationUninstallerEntry owner)
        {
            if (removed == null || owner == null || string.IsNullOrWhiteSpace(segment))
                return false;

            var squashed = Squash(segment);
            if (squashed.Length < 4 || IsGenericWord(segment))
                return false;

            var canonical = Canonical(segment);
            if (canonical == Canonical(removed.Publisher) || canonical == Canonical(owner.Publisher) ||
                canonical == Canonical(removed.PublisherTrimmed) || canonical == Canonical(owner.PublisherTrimmed))
                return false;
            // Every way in which the owner could have matched: when the segment also names the installed application, it stays protected
            foreach (var name in new[] { owner.DisplayName, owner.DisplayNameTrimmed, owner.RegistryDisplayName, InstalledIndex.InstallFolderName(owner) })
            {
                if (!string.IsNullOrWhiteSpace(name) && (NameLooksLike(segment, name) || HoldsWords(name, squashed)))
                    return false;
            }
            foreach (var name in new[] { removed.DisplayName, removed.DisplayNameTrimmed, removed.RegistryDisplayName })
            {
                if (!string.IsNullOrWhiteSpace(name) && (NameLooksLike(segment, name) || HoldsWords(name, squashed)))
                    return true;
            }
            return false;
        }

        /// <summary>
        ///     The names of a path, without the folders above the install folder of the application. Those folders
        ///     ("Programs\Python" above "Python313") hold other items too, so they name no owner.
        /// </summary>
        internal static List<string> PathSegmentsBelowInstallParent(string path, ApplicationUninstallerEntry app,
            IEnumerable<ApplicationUninstallerEntry> installed = null)
        {
            var all = PathSegments(path);
            // Only a location that belongs to this application alone says that the folders above it are not its own
            if (app == null || string.IsNullOrWhiteSpace(app.InstallLocation) || app.GetInstallLocationTrust() != InstallLocationTrust.Strong)
                return all;
            // A part of the same suite (same publisher, no install location) can keep its files in the folders above
            if (HasSuitePartWithoutLocation(app, installed))
                return all;

            var location = ResolvePath(app.InstallLocation.Trim().Trim('"').TrimEnd('\\', '/'));
            var resolved = ResolvePath(path);
            if (location == null || resolved == null || !IsSameOrInside(resolved, location))
                return all;

            var parent = Path.GetDirectoryName(location);
            if (string.IsNullOrEmpty(parent))
                return all;

            var above = PathSegments(Path.Combine(parent, "_"));
            var count = above.Count - 1;
            if (count <= 0 || all.Count <= count)
                return all;
            for (var i = 0; i < count; i++)
            {
                if (!string.Equals(all[i], above[i], StringComparison.OrdinalIgnoreCase))
                    return all;
            }
            return all.Skip(count).ToList();
        }

        private static bool HasSuitePartWithoutLocation(ApplicationUninstallerEntry app, IEnumerable<ApplicationUninstallerEntry> installed)
        {
            if (installed == null)
                return false;
            var publisher = Canonical(app.PublisherTrimmed ?? app.Publisher);
            // Without a publisher nothing says which other programs belong to the suite, so the names stay
            if (publisher.Length == 0)
                return true;
            return installed.Any(x => x != null && !ReferenceEquals(x, app) && string.IsNullOrWhiteSpace(x.InstallLocation) &&
                                      Canonical(x.PublisherTrimmed ?? x.Publisher) == publisher);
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

        private static readonly HashSet<string> WindowsKeyNames = new(StringComparer.OrdinalIgnoreCase) { "Windows", "Windows NT" };

        /// <summary>
        ///     For a key at or below "SOFTWARE\Microsoft": the keys below the container that Windows shares between
        ///     all applications. The container is "Microsoft", "Microsoft\Windows", "Microsoft\Windows NT", or one of
        ///     the last two with "CurrentVersion". Null for every other key. An empty array for the container itself.
        /// </summary>
        /// <param name="isMicrosoftProductKey">
        ///     True when the container is "Microsoft" alone: the first returned key is then the key of a
        ///     Microsoft product or of a part of Windows ("Edge", "Office", "Tracing").
        /// </param>
        internal static string[] WindowsKeyParts(string keyPath, out bool isMicrosoftProductKey)
        {
            isMicrosoftProductKey = false;
            var segments = SoftwareSegments(keyPath);
            if (segments == null || segments.Length == 0 || !segments[0].Trim().Equals("Microsoft", StringComparison.OrdinalIgnoreCase))
                return null;

            var container = 1;
            if (segments.Length > 1 && WindowsKeyNames.Contains(segments[1].Trim()))
            {
                container = 2;
                if (segments.Length > 2 && segments[2].Trim().Equals("CurrentVersion", StringComparison.OrdinalIgnoreCase))
                    container = 3;
            }

            isMicrosoftProductKey = container == 1;
            return segments.Skip(container).ToArray();
        }

        /// <summary>
        ///     The keys below "SOFTWARE\Microsoft" in which Windows records data of other applications. An item
        ///     below one of them can be the leftover of an application of any publisher. Every other key below
        ///     "SOFTWARE\Microsoft" belongs to Windows or to a Microsoft product.
        /// </summary>
        private static readonly string[][] ApplicationLists = new[]
        {
            @"Tracing",
            @"RADAR\HeapLeakDetection\DiagnosedApplications",
            @"Shared Tools\MSConfig\startupreg",
            @"Shared Tools\MSConfig\startupfolder",
            @"Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore",
            @"Windows\Windows Error Reporting\LocalDumps",
            @"Windows\CurrentVersion\App Paths",
            @"Windows\CurrentVersion\Uninstall",
            @"Windows\CurrentVersion\Run",
            @"Windows\CurrentVersion\RunOnce",
            @"Windows\CurrentVersion\Installer\Folders",
            @"Windows\CurrentVersion\Installer\UserData",
            @"Windows\CurrentVersion\Explorer\StartupApproved",
            @"Windows\CurrentVersion\Explorer\UserAssist",
            @"Windows\CurrentVersion\Explorer\FileExts",
            @"Windows\CurrentVersion\Explorer\Browser Helper Objects",
            @"Windows NT\CurrentVersion\Image File Execution Options",
            @"Windows NT\CurrentVersion\AppCompatFlags"
        }.Select(x => x.Split('\\')).ToArray();

        /// <summary>
        ///     For a key at or below one of the <see cref="ApplicationLists" />: the keys below the list. An empty
        ///     array for the list itself. Null for every other key.
        /// </summary>
        internal static string[] ApplicationListEntry(string keyPath)
        {
            var segments = SoftwareSegments(keyPath);
            if (segments == null || segments.Length < 2 || !segments[0].Trim().Equals("Microsoft", StringComparison.OrdinalIgnoreCase))
                return null;

            foreach (var list in ApplicationLists)
            {
                if (segments.Length > list.Length &&
                    !list.Where((name, i) => !name.Equals(segments[i + 1].Trim(), StringComparison.OrdinalIgnoreCase)).Any())
                    return segments.Skip(list.Length + 1).ToArray();
            }
            return null;
        }

        /// <summary>
        ///     True for an item at or below "SOFTWARE\Microsoft" that is not an entry of one of the
        ///     <see cref="ApplicationLists" />. Such an item belongs to Windows or to a Microsoft product
        ///     ("SMS\Mobile Client", "Office\16.0", "Windows NT\CurrentVersion\Winlogon") and is never the leftover
        ///     of another application. A list itself is such an item. A key below a list, and a value in or below
        ///     a list, is not.
        /// </summary>
        public static bool IsSharedWindowsKey(string keyPath, bool isValue = false)
        {
            if (WindowsKeyParts(keyPath, out _) == null)
                return false;
            var entry = ApplicationListEntry(keyPath);
            return entry == null || (entry.Length == 0 && !isValue);
        }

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
        /// <param name="removed">
        ///     The application whose leftovers are checked. A vendor key that is shared with an installed application of
        ///     the same publisher does not protect a key below it that names the removed product.
        /// </param>
        public static bool IsVendorOrProductKey(string keyPath, IEnumerable<ApplicationUninstallerEntry> installed,
            out string owner, ApplicationUninstallerEntry removed = null)
        {
            owner = null;
            var segments = SoftwareSegments(keyPath);
            if (segments == null || segments.Length == 0)
                return false;

            // The names of an entry of a list of Windows decide, not a vendor and product layout
            if (ApplicationListEntry(keyPath) != null)
                return false;

            var windowsParts = WindowsKeyParts(keyPath, out var isMicrosoftProductKey);
            if (windowsParts != null)
            {
                // Below "Microsoft\Windows" there is no vendor and product layout: the names of the item decide.
                // "Microsoft\<Product>" is the product key of an application with that name ("Microsoft Edge").
                // The publisher is not compared: every key here is a key of the publisher Microsoft
                if (!isMicrosoftProductKey || windowsParts.Length == 0)
                    return false;

                var product = windowsParts[0];
                foreach (var app in installed)
                {
                    if (NameLooksLike(product, app.DisplayName) || NameLooksLike(segments[0] + " " + product, app.DisplayName) ||
                        (!IsPlatformVendorName(app.Publisher) && NameLooksLike(product, app.Publisher)))
                    {
                        owner = app.DisplayName;
                        return true;
                    }
                }
                return false;
            }

            // Vendor\Product is the usual layout, so the first two keys name the application
            var named = segments.Take(2).ToList();
            // "Classes\Directory" is a class of Windows and not the product key of an application named Directory
            if (segments.Length > 1 && ClassRootNames.Contains(segments[0]) && SharedClassNames.Contains(segments[1]))
                named.RemoveAt(1);
            foreach (var app in installed)
            {
                if (named.Any(s => NameLooksLike(s, app.DisplayName) || NameLooksLike(s, app.Publisher)))
                {
                    // "Mozilla\Firefox" is a key of the removed Firefox, and "Mozilla" in it is only the vendor
                    if (named.Count > 1 && removed != null && named.Any(s => NamesRemovedProduct(s, removed, app)) &&
                        named.All(s => !NameLooksLike(s, app.DisplayName) || Canonical(s) == Canonical(app.Publisher)))
                        continue;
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
