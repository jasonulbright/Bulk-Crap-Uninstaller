using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Klocman.Tools;
using UninstallTools;

namespace BCU_console
{
    /// <summary>
    ///     Selection criteria shared by "list" and "uninstall". All given criteria must match.
    ///     Pure: it only reads the entries it is given.
    /// </summary>
    internal sealed class AppFilter
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

        private string _name, _publisher, _key;

        /// <summary>The resolved folder that --folder named, and the resolved program file that --exe named.</summary>
        private string _folder, _exe;
        private Regex _regex;
        private Guid? _guid;
        private UninstallerType? _kind;
        private DateTime? _after, _before;

        /// <summary>Name and publisher must be equal to the text. By default they only need to contain it.</summary>
        public bool Exact { get; private set; }

        /// <summary>True when no criterion was given, which matches every application.</summary>
        public bool IsEmpty => _name == null && _publisher == null && _key == null && _regex == null &&
                               _guid == null && _kind == null && _after == null && _before == null &&
                               _folder == null && _exe == null;

        /// <summary>Text of the criteria for messages.</summary>
        public string Description { get; private set; } = string.Empty;

        public static bool TryCreate(CliArguments args, out AppFilter filter, out string error)
        {
            filter = new AppFilter { Exact = args.Exact };
            error = null;
            var parts = new List<string>();

            if (args.Name != null) { filter._name = args.Name; parts.Add($"name {Quote(args.Name, args.Exact)}"); }
            if (args.Publisher != null) { filter._publisher = args.Publisher; parts.Add($"publisher {Quote(args.Publisher, args.Exact)}"); }
            if (args.Key != null) { filter._key = args.Key.TrimEnd('\\'); parts.Add($"registry key \"{args.Key}\""); }

            if (args.Folder != null)
            {
                if (!TryResolveSelectorPath(args.Folder, "--folder", false, out filter._folder, out error))
                    return false;
                parts.Add($"install folder \"{args.Folder}\"");
            }

            if (args.Exe != null)
            {
                if (!TryResolveSelectorPath(args.Exe, "--exe", true, out filter._exe, out error))
                    return false;
                parts.Add($"program file \"{args.Exe}\"");
            }

            if (args.Regex != null)
            {
                try
                {
                    filter._regex = new Regex(args.Regex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
                }
                catch (ArgumentException ex)
                {
                    error = $"Invalid regular expression \"{args.Regex}\": {ex.Message}";
                    return false;
                }
                parts.Add($"name matching /{args.Regex}/");
            }

            if (args.Guid != null)
            {
                if (!Guid.TryParse(args.Guid, out var guid))
                {
                    error = $"\"{args.Guid}\" is not a GUID";
                    return false;
                }
                filter._guid = guid;
                parts.Add($"GUID {guid:B}");
            }

            if (args.Source != null)
            {
                if (!Enum.TryParse<UninstallerType>(args.Source, true, out var kind) || int.TryParse(args.Source, out _) ||
                    !Enum.IsDefined(kind))
                {
                    error = $"Unknown source \"{args.Source}\". Valid sources are: {string.Join(", ", Enum.GetNames<UninstallerType>())}";
                    return false;
                }
                filter._kind = kind;
                parts.Add($"source {kind}");
            }

            if (!TryParseDate(args.InstalledAfter, "--installed-after", out filter._after, out error) ||
                !TryParseDate(args.InstalledBefore, "--installed-before", out filter._before, out error))
                return false;
            if (filter._after != null) parts.Add($"installed on or after {filter._after:yyyy-MM-dd}");
            if (filter._before != null) parts.Add($"installed on or before {filter._before:yyyy-MM-dd}");

            filter.Description = string.Join(", ", parts);
            return true;
        }

        /// <summary>
        ///     The path of --folder or --exe, resolved to the real folder behind it (links, short names, the
        ///     extended-length prefix), so that two spellings of one place are equal. The path must be a full path
        ///     and must name a place below a drive: the root of a drive or share is never an install folder.
        /// </summary>
        internal static bool TryResolveSelectorPath(string text, string option, bool isFile, out string resolved, out string error)
        {
            resolved = null;
            error = null;
            var value = text.Trim();

            // A folder that ends with a backslash, written as "C:\Tools\" in quotes, reaches the program with the
            // closing quote as part of the text. The right-click menu can pass the root of a drive like that.
            if (value.Contains('"'))
            {
                error = $"{option} holds a quote character: \"{text}\". A path that ends with a backslash before the closing quote is read wrongly by Windows. Remove the last backslash";
                return false;
            }
            // The extended-length prefix is a legal start of a path and holds a question mark
            var withoutPrefix = UninstallTools.Junk.PathResolver.StripPrefixes(value);
            if (withoutPrefix.IndexOfAny(new[] { '*', '?', '<', '>', '|' }) >= 0)
            {
                error = $"{option} needs one path, not a pattern: \"{text}\"";
                return false;
            }
            if (!Path.IsPathFullyQualified(value))
            {
                error = $"{option} needs a full path such as C:\\Program Files\\Contoso, not \"{text}\"";
                return false;
            }
            if (isFile && (value.EndsWith("\\", StringComparison.Ordinal) || value.EndsWith("/", StringComparison.Ordinal)))
            {
                error = $"{option} needs the path of a program file, not of a folder: \"{text}\"";
                return false;
            }
            if (PathTools.IsDriveRoot(withoutPrefix) ||
                UninstallTools.Junk.PathResolver.ResolvePath(value) is not { } full || PathTools.IsDriveRoot(full))
            {
                error = $"{option} \"{text}\" is not a usable path. The root of a drive or share is never the folder of one application";
                return false;
            }

            resolved = full;
            return true;
        }

        private static string Quote(string text, bool exact) => exact ? $"\"{text}\"" : $"containing \"{text}\"";

        private static bool TryParseDate(string text, string option, out DateTime? date, out string error)
        {
            date = null;
            error = null;
            if (text == null)
                return true;

            if (!DateTime.TryParseExact(text, new[] { "yyyy-MM-dd", "yyyyMMdd" }, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsed))
            {
                error = $"{option} needs a date in the form yyyy-MM-dd, not \"{text}\"";
                return false;
            }
            date = parsed.Date;
            return true;
        }

        /// <summary>True when the entry meets every criterion. The name is compared with the listed name.</summary>
        public bool Matches(ApplicationUninstallerEntry entry) => Matches(entry, false);

        /// <param name="byRegistryName">
        ///     Compare --name with the DisplayName value of the uninstall key instead of the listed name.
        ///     Every other criterion, --regex included, is not changed.
        /// </param>
        private bool Matches(ApplicationUninstallerEntry entry, bool byRegistryName)
        {
            if (entry == null)
                return false;

            if (_name != null && !TextMatches(byRegistryName ? entry.RegistryDisplayName : entry.DisplayName, _name))
                return false;
            if (_publisher != null && !TextMatches(entry.Publisher, _publisher))
                return false;
            if (_regex != null && !SafeIsMatch(entry.DisplayName))
                return false;
            if (_key != null && !KeyMatches(entry))
                return false;
            if (_guid != null && !GuidMatches(entry, _guid.Value))
                return false;
            if (_folder != null && !FolderMatches(entry))
                return false;
            if (_exe != null && !ExeMatches(entry))
                return false;
            if (_kind != null && entry.UninstallerKind != _kind.Value)
                return false;

            if (_after != null || _before != null)
            {
                // An entry without an install date can't be placed in time, so it never matches
                if (entry.InstallDate == default)
                    return false;
                var day = entry.InstallDate.Date;
                if (_after != null && day < _after.Value)
                    return false;
                if (_before != null && day > _before.Value)
                    return false;
            }

            return true;
        }

        private bool TextMatches(string value, string wanted)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            return Exact
                ? value.Equals(wanted, StringComparison.OrdinalIgnoreCase)
                : value.Contains(wanted, StringComparison.OrdinalIgnoreCase);
        }

        private bool SafeIsMatch(string value)
        {
            try
            {
                return _regex.IsMatch(value ?? string.Empty);
            }
            catch (RegexMatchTimeoutException)
            {
                return false;
            }
        }

        private bool KeyMatches(ApplicationUninstallerEntry entry)
        {
            return string.Equals(entry.RegistryKeyName?.TrimEnd('\\'), _key, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(entry.RegistryPath?.TrimEnd('\\'), _key, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     The install folder of the entry is the folder. The folder is a usable install folder: it is not
        ///     blank, a drive root, a program folder or another place that holds the files of many applications.
        /// </summary>
        private bool FolderMatches(ApplicationUninstallerEntry entry)
        {
            if (entry.InstallLocation == null || entry.GetInstallLocationTrust() == UninstallTools.Junk.InstallLocationTrust.None)
                return false;
            return string.Equals(UninstallTools.Junk.PathResolver.ResolvePath(entry.InstallLocation), _folder,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     The program file is inside the install folder of the entry. Only a folder that is trusted as the
        ///     folder of this application alone counts, so a file below Program Files or below a folder of
        ///     several applications never selects one of them.
        /// </summary>
        private bool ExeMatches(ApplicationUninstallerEntry entry)
        {
            if (entry.InstallLocation == null || entry.GetInstallLocationTrust() != UninstallTools.Junk.InstallLocationTrust.Strong)
                return false;
            var location = UninstallTools.Junk.PathResolver.ResolvePath(entry.InstallLocation);
            return location != null && !string.Equals(location, _exe, StringComparison.OrdinalIgnoreCase) &&
                   _exe.StartsWith(location + "\\", StringComparison.OrdinalIgnoreCase);
        }

        private static bool GuidMatches(ApplicationUninstallerEntry entry, Guid wanted)
        {
            return entry.BundleProviderKey == wanted ||
                   (Guid.TryParse(entry.RegistryKeyName, out var fromKey) && fromKey == wanted);
        }

        /// <summary>
        ///     The entries that meet every criterion. The scan can replace the name of the uninstall key with a
        ///     longer name of the same application, so that name is no longer the listed name. Only when
        ///     --name finds no entry at all by its listed name, whatever the other criteria say, the name is
        ///     compared with the DisplayName value of the uninstall key instead. A selection that could find
        ///     an entry by its listed name is never widened.
        /// </summary>
        public IEnumerable<ApplicationUninstallerEntry> Apply(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            var all = entries.ToList();
            var matched = all.Where(Matches).ToList();
            if (matched.Count > 0 || _name == null || all.Any(x => x != null && TextMatches(x.DisplayName, _name)))
                return matched;

            return all.Where(x => Matches(x, true)).ToList();
        }
    }

    /// <summary>
    ///     What makes two entries the same product for "list --duplicates": the product name without its
    ///     version number, the publisher, the architecture and the kind (Store app or desktop application).
    ///     Two Store packages are also the same product only when their package family names are equal.
    /// </summary>
    internal sealed record DuplicateKey(string Name, string Publisher, string Architecture, string Kind)
    {
        public const string StoreKind = "Store app";
        public const string DesktopKind = "Desktop";

        /// <summary>
        ///     Family name of the Store package, or empty. Windows gives one display name to several of its
        ///     packages, and only the family name tells them apart. All versions of one package share it.
        /// </summary>
        public string PackageFamily { get; init; } = string.Empty;

        /// <summary>Text that is equal for two keys that differ only in case.</summary>
        public string CompareText => string.Join("\u001F", Name, Publisher, Architecture, Kind, PackageFamily).ToUpperInvariant();
    }

    /// <summary>One product that is in the list more than once.</summary>
    internal sealed class DuplicateGroup
    {
        public DuplicateKey Key { get; init; }
        public IList<ApplicationUninstallerEntry> Entries { get; set; }

        /// <summary>The different versions of the entries, in the order of the entries.</summary>
        public IList<string> Versions => Entries.Select(x => x.DisplayVersion ?? string.Empty)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    ///     "list --duplicates": finds the products that are in the list more than once, for example
    ///     several installed versions of one program or two entries of the same version. Two entries are
    ///     the same product when name, publisher, architecture and kind are equal. Pure: it only reads the
    ///     entries it is given.
    /// </summary>
    internal static class DuplicateFinder
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static readonly Regex ArchitectureToken = new(
            @"[\(\[]?(?<![\w.])(?<arch>x64|amd64|win64|64[- ]?bit|x86|win32|32[- ]?bit|arm64)(?![\w.])[\)\]]?", Options, RegexTimeout);

        // A version has at least two numbers, so that a product year or generation ("2019", "Studio 5") stays in the name
        private static readonly Regex TrailingVersion = new(
            @"(?:^|\s+)(?:version\s+|ver\.?\s*|v\.?\s*)?\d+(?:\.\d+)+[0-9a-z.+\-]*$", Options, RegexTimeout);

        private static readonly Regex TrailingVersionInBrackets = new(
            @"\s*[\(\[]\s*(?:version\s+|ver\.?\s*|v\.?\s*)?\d+(?:\.\d+)+[^\)\]]*[\)\]]$", Options, RegexTimeout);

        private static readonly Regex TrailingNumber = new(@"\s+v?(?<number>\d+)$", Options, RegexTimeout);

        private static readonly char[] Separators = { ' ', '\t', '-', '\u2013', '\u2014', ',', ':', '_' };

        /// <summary>
        ///     The key of the entry, or null when the entry has no usable name. A single number at the end
        ///     of the name stays in the name: see <see cref="FindGroups" />.
        /// </summary>
        public static DuplicateKey GetKey(ApplicationUninstallerEntry entry) => GetKey(entry, out _);

        /// <param name="withoutMajorVersion">
        ///     The same key with the single number at the end of the name removed, when that number can be
        ///     the major version of the entry. Otherwise null.
        /// </param>
        private static DuplicateKey GetKey(ApplicationUninstallerEntry entry, out DuplicateKey withoutMajorVersion)
        {
            withoutMajorVersion = null;
            if (entry == null || string.IsNullOrWhiteSpace(entry.DisplayName))
                return null;

            var name = ProductName(entry.DisplayName, entry.DisplayVersion, out var architecture, out var shortName);
            if (name.Length == 0)
                return null;

            architecture ??= entry.Is64Bit switch
            {
                Klocman.Tools.MachineType.X64 => "x64",
                Klocman.Tools.MachineType.X86 => "x86",
                Klocman.Tools.MachineType.ARM64 => "arm64",
                Klocman.Tools.MachineType.Ia64 => "ia64",
                _ => string.Empty
            };

            var isStoreApp = entry.UninstallerKind == UninstallerType.StoreApp;
            var key = new DuplicateKey(name, (entry.Publisher ?? string.Empty).Trim(), architecture,
                isStoreApp ? DuplicateKey.StoreKind : DuplicateKey.DesktopKind)
            {
                PackageFamily = isStoreApp ? (entry.StoreAppFamilyName ?? string.Empty).Trim() : string.Empty
            };
            if (shortName != null)
                withoutMajorVersion = key with { Name = shortName };
            return key;
        }

        /// <summary>
        ///     The display name without the architecture and without a version number at its end. Other
        ///     words and numbers stay: "Contoso Office 2019" and "Contoso Office 2022" are different products.
        /// </summary>
        /// <param name="architecture">x64, x86 or arm64 when the name states it, otherwise null.</param>
        public static string ProductName(string displayName, string displayVersion, out string architecture) =>
            ProductName(displayName, displayVersion, out architecture, out _);

        /// <param name="withoutMajorVersion">
        ///     The name without the single number at its end, when the version of the entry starts with that
        ///     number and it is not a year ("Contoso Modeler 4" with version 4.1.2). Otherwise null. The number
        ///     can also be part of the name of a different product ("Contoso Racing 2"), so the caller decides.
        /// </param>
        public static string ProductName(string displayName, string displayVersion, out string architecture,
            out string withoutMajorVersion)
        {
            architecture = null;
            withoutMajorVersion = null;
            var name = (displayName ?? string.Empty).Trim();
            var original = name;

            try
            {
                var match = ArchitectureToken.Match(name);
                if (match.Success)
                {
                    architecture = NormalizeArchitecture(match.Groups["arch"].Value);
                    name = ArchitectureToken.Replace(name, " ");
                }

                var version = (displayVersion ?? string.Empty).Trim();
                int previousLength;
                do
                {
                    previousLength = name.Length;
                    name = name.TrimEnd(Separators);
                    name = TrailingVersionInBrackets.Replace(name, string.Empty);
                    name = TrailingVersion.Replace(name, string.Empty);
                } while (name.Length != previousLength);

                name = Regex.Replace(name, @"\s+", " ", RegexOptions.None, RegexTimeout).Trim();

                var shortName = RemoveTrailingMajorVersion(name, version).TrimEnd(Separators);
                if (shortName.Length > 0 && shortName.Length != name.Length)
                    withoutMajorVersion = shortName;
            }
            catch (RegexMatchTimeoutException)
            {
                return original;
            }

            // A name that is only a version keeps its text, so that it never matches every other such name
            return name.Length == 0 ? original : name;
        }

        /// <summary>
        ///     Removes a single number at the end of the name when the version of the entry starts with it
        ///     and it is not a year: "Contoso Modeler 4" with version 4.1.2.
        /// </summary>
        private static string RemoveTrailingMajorVersion(string name, string version)
        {
            if (version.Length == 0)
                return name;

            var match = TrailingNumber.Match(name);
            if (!match.Success)
                return name;

            var number = match.Groups["number"].Value;
            if (number.Length == 4 && int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var year) &&
                year is >= 1980 and <= 2099)
                return name;

            return version.Equals(number, StringComparison.Ordinal) || version.StartsWith(number + ".", StringComparison.Ordinal)
                ? name.Substring(0, match.Index)
                : name;
        }

        private static string NormalizeArchitecture(string token)
        {
            token = token.ToLowerInvariant();
            if (token == "arm64") return "arm64";
            return token.Contains("64") ? "x64" : "x86";
        }

        /// <summary>
        ///     The groups of two or more entries with the same key, in name order. The entries of a group
        ///     keep the order of the input.
        ///     A single number at the end of a name counts as a version only when a second entry ends with a
        ///     different number that is its own major version, and has the same name without it ("Contoso
        ///     Modeler 3" with version 3.6 and "Contoso Modeler 4" with version 4.1). Otherwise the number is
        ///     part of the name: "Contoso Racing 2" with version 2.0 is not a duplicate of "Contoso Racing".
        /// </summary>
        public static IList<DuplicateGroup> FindGroups(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            var keyed = entries.Select(entry =>
            {
                var key = GetKey(entry, out var shortKey);
                return new { entry, key, shortKey };
            }).Where(x => x.key != null).ToList();

            var numberedNames = keyed.Where(x => x.shortKey != null)
                .GroupBy(x => x.shortKey.CompareText, StringComparer.Ordinal)
                .Where(group => group.Select(x => x.key.CompareText).Distinct(StringComparer.Ordinal).Count() > 1)
                .Select(group => group.Key)
                .ToHashSet(StringComparer.Ordinal);

            return keyed
                .Select(x => new { x.entry, key = x.shortKey != null && numberedNames.Contains(x.shortKey.CompareText) ? x.shortKey : x.key })
                .GroupBy(x => x.key.CompareText, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => new DuplicateGroup { Key = group.First().key, Entries = group.Select(x => x.entry).ToList() })
                .OrderBy(group => group.Key.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key.CompareText, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>The entries of every group, with the members of a group next to each other.</summary>
        public static IList<ApplicationUninstallerEntry> Apply(IEnumerable<ApplicationUninstallerEntry> entries) =>
            FindGroups(entries).SelectMany(group => group.Entries).ToList();

        /// <summary>Heading of a group in the text output.</summary>
        public static string Describe(DuplicateGroup group)
        {
            var key = group.Key;
            return $"{key.Name} | publisher: {(key.Publisher.Length == 0 ? "(none)" : key.Publisher)} | architecture: " +
                   $"{(key.Architecture.Length == 0 ? "unknown" : key.Architecture)} | kind: {key.Kind} | " +
                   (key.PackageFamily.Length == 0 ? string.Empty : $"package family: {key.PackageFamily} | ") +
                   $"entries: {group.Entries.Count} | " +
                   $"versions: {string.Join(", ", group.Versions.Select(x => x.Length == 0 ? "(none)" : x))}";
        }
    }

    /// <summary>Sort order of the list: "name", "installdate:desc", or several keys separated by commas.</summary>
    internal static class SortSpec
    {
        public static readonly string[] Keys = { "name", "version", "publisher", "installdate", "size", "kind" };

        public static bool TryApply(IList<ApplicationUninstallerEntry> entries, string spec,
            out IList<ApplicationUninstallerEntry> sorted, out string error)
        {
            sorted = entries;
            error = null;
            if (string.IsNullOrWhiteSpace(spec))
                return true;

            IOrderedEnumerable<ApplicationUninstallerEntry> ordered = null;
            foreach (var part in spec.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var pieces = part.Split(':', 2);
                var key = pieces[0].ToLowerInvariant();
                var descending = false;
                if (pieces.Length == 2)
                {
                    if (pieces[1].Equals("desc", StringComparison.OrdinalIgnoreCase)) descending = true;
                    else if (!pieces[1].Equals("asc", StringComparison.OrdinalIgnoreCase))
                    {
                        error = $"Invalid sort direction \"{pieces[1]}\" in --sort, use asc or desc";
                        return false;
                    }
                }

                if (!Keys.Contains(key))
                {
                    error = $"Unknown sort key \"{pieces[0]}\". Valid keys are: {string.Join(", ", Keys)}";
                    return false;
                }

                ordered = Order(ordered ?? (IEnumerable<ApplicationUninstallerEntry>)entries, ordered != null, key, descending);
            }

            if (ordered != null)
                sorted = ordered.ToList();
            return true;
        }

        private static IOrderedEnumerable<ApplicationUninstallerEntry> Order(IEnumerable<ApplicationUninstallerEntry> source,
            bool thenBy, string key, bool descending)
        {
            IOrderedEnumerable<ApplicationUninstallerEntry> Apply<TKey>(Func<ApplicationUninstallerEntry, TKey> selector, IComparer<TKey> comparer)
            {
                if (!thenBy)
                    return descending ? source.OrderByDescending(selector, comparer) : source.OrderBy(selector, comparer);
                var current = (IOrderedEnumerable<ApplicationUninstallerEntry>)source;
                return descending ? current.ThenByDescending(selector, comparer) : current.ThenBy(selector, comparer);
            }

            var text = StringComparer.OrdinalIgnoreCase;
            switch (key)
            {
                case "name": return Apply(x => x.DisplayName ?? string.Empty, text);
                case "publisher": return Apply(x => x.Publisher ?? string.Empty, text);
                case "version": return Apply(x => x.DisplayVersion ?? string.Empty, VersionComparer.Instance);
                case "installdate": return Apply(x => x.InstallDate, Comparer<DateTime>.Default);
                case "size": return Apply(x => x.EstimatedSize.GetKbSize(), Comparer<long>.Default);
                default: return Apply(x => x.UninstallerKind.ToString(), text);
            }
        }

        /// <summary>Compares numeric version parts as numbers ("1.10" is after "1.9"), then falls back to text.</summary>
        private sealed class VersionComparer : IComparer<string>
        {
            public static readonly VersionComparer Instance = new();

            public int Compare(string x, string y)
            {
                var left = Numbers(x);
                var right = Numbers(y);
                for (var i = 0; i < Math.Min(left.Count, right.Count); i++)
                {
                    var result = left[i].CompareTo(right[i]);
                    if (result != 0)
                        return result;
                }
                var byLength = left.Count.CompareTo(right.Count);
                return byLength != 0 ? byLength : StringComparer.OrdinalIgnoreCase.Compare(x, y);
            }

            private static List<long> Numbers(string text)
            {
                var result = new List<long>();
                foreach (Match match in Regex.Matches(text ?? string.Empty, @"\d{1,18}"))
                    result.Add(long.Parse(match.Value, CultureInfo.InvariantCulture));
                return result;
            }
        }
    }

    /// <summary>Choice of output columns for "list --fields".</summary>
    internal static class FieldSelection
    {
        private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = "DisplayName",
            ["version"] = "DisplayVersion",
            ["size"] = "EstimatedSizeKb",
            ["key"] = "RegistryKeyName",
            ["kind"] = "UninstallerKind",
            ["source"] = "UninstallerKind",
            ["date"] = "InstallDate"
        };

        /// <summary>
        ///     The applications as the list command writes them in JSON and with --fields. IsProtected is the answer
        ///     of <see cref="UninstallTargets.IsProtected" />, so that the list names the entries that the uninstall
        ///     command does not run without --include-protected.
        /// </summary>
        public static List<object> Model(IEnumerable<ApplicationUninstallerEntry> entries) =>
            ApplicationEntrySerializer.ToJsonModel(entries, UninstallTargets.IsProtected).ToList();

        /// <summary>The fields of the JSON model, which is also the list of valid field names.</summary>
        public static IReadOnlyList<string> AllFields()
        {
            var model = Model(new[] { new ApplicationUninstallerEntry() });
            return JsonSerializer.SerializeToElement(model)[0].EnumerateObject().Select(x => x.Name).ToList();
        }

        public static bool TryResolve(string spec, out List<string> fields, out string error)
        {
            fields = new List<string>();
            error = null;
            var all = AllFields();

            foreach (var part in spec.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var resolved = Aliases.TryGetValue(part, out var alias)
                    ? alias
                    : all.FirstOrDefault(x => x.Equals(part, StringComparison.OrdinalIgnoreCase));
                if (resolved == null)
                {
                    error = $"Unknown field \"{part}\". Valid fields are: {string.Join(", ", all)} (and the short names {string.Join(", ", Aliases.Keys)})";
                    return false;
                }
                if (!fields.Contains(resolved))
                    fields.Add(resolved);
            }

            if (fields.Count == 0)
            {
                error = "--fields needs at least one field name";
                return false;
            }
            return true;
        }

        /// <summary>The columns of "list --format=csv" when --fields is not given.</summary>
        public static readonly IReadOnlyList<string> DefaultCsvFields = new[]
        {
            "DisplayName", "DisplayVersion", "Publisher", "InstallDate", "EstimatedSizeKb", "UninstallerKind"
        };

        /// <summary>One dictionary per application, holding only the chosen fields in the chosen order.</summary>
        public static List<Dictionary<string, JsonElement>> Project(IEnumerable<ApplicationUninstallerEntry> entries,
            IReadOnlyList<string> fields)
        {
            var rows = JsonSerializer.SerializeToElement(Model(entries));
            var result = new List<Dictionary<string, JsonElement>>();
            foreach (var row in rows.EnumerateArray())
            {
                var item = new Dictionary<string, JsonElement>();
                foreach (var field in fields)
                    item[field] = row.GetProperty(field).Clone();
                result.Add(item);
            }
            return result;
        }

        /// <summary>Tab separated text: a header line, then one line per application.</summary>
        public static IEnumerable<string> ToText(IEnumerable<Dictionary<string, JsonElement>> rows, IReadOnlyList<string> fields)
        {
            yield return string.Join("\t", fields);
            foreach (var row in rows)
                yield return string.Join("\t", fields.Select(f => Cell(row[f])));
        }

        /// <summary>
        ///     Comma separated values as RFC 4180 describes them: a header line, then one line per application. A cell
        ///     is quoted when it holds a comma, a quote or a line break. A text cell gets a leading apostrophe when it
        ///     starts with a tab, a carriage return or a line feed, or when its text without leading white space starts
        ///     with =, +, - or @, so that a spreadsheet does not run the name of an application as a formula.
        /// </summary>
        public static IEnumerable<string> ToCsv(IEnumerable<Dictionary<string, JsonElement>> rows, IReadOnlyList<string> fields)
        {
            yield return string.Join(",", fields.Select(CsvCell));
            foreach (var row in rows)
                yield return string.Join(",", fields.Select(f => CsvCell(CsvValue(row[f]))));
        }

        private static string CsvValue(JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Null:
                    return string.Empty;
                case JsonValueKind.String:
                    var text = value.GetString() ?? string.Empty;
                    return IsFormulaStart(text) ? "'" + text : text;
                default:
                    return value.GetRawText();
            }
        }

        private static bool IsFormulaStart(string text)
        {
            if (text.Length == 0)
                return false;
            if (text[0] is '\t' or '\r' or '\n')
                return true;
            var trimmed = text.TrimStart();
            return trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@';
        }

        private static string CsvCell(string text) =>
            text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0 ? text : "\"" + text.Replace("\"", "\"\"") + "\"";

        private static string Cell(JsonElement value)
        {
            var text = value.ValueKind switch
            {
                JsonValueKind.Null => string.Empty,
                JsonValueKind.String => value.GetString(),
                _ => value.GetRawText()
            };
            return text.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        }
    }
}
