using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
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
        private Regex _regex;
        private Guid? _guid;
        private UninstallerType? _kind;
        private DateTime? _after, _before;

        /// <summary>Name and publisher must be equal to the text. By default they only need to contain it.</summary>
        public bool Exact { get; private set; }

        /// <summary>True when no criterion was given, which matches every application.</summary>
        public bool IsEmpty => _name == null && _publisher == null && _key == null && _regex == null &&
                               _guid == null && _kind == null && _after == null && _before == null;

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

        public bool Matches(ApplicationUninstallerEntry entry)
        {
            if (entry == null)
                return false;

            if (_name != null && !TextMatches(entry.DisplayName, _name))
                return false;
            if (_publisher != null && !TextMatches(entry.Publisher, _publisher))
                return false;
            if (_regex != null && !SafeIsMatch(entry.DisplayName))
                return false;
            if (_key != null && !KeyMatches(entry))
                return false;
            if (_guid != null && !GuidMatches(entry, _guid.Value))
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

        private static bool GuidMatches(ApplicationUninstallerEntry entry, Guid wanted)
        {
            return entry.BundleProviderKey == wanted ||
                   (Guid.TryParse(entry.RegistryKeyName, out var fromKey) && fromKey == wanted);
        }

        public IEnumerable<ApplicationUninstallerEntry> Apply(IEnumerable<ApplicationUninstallerEntry> entries) =>
            entries.Where(Matches);
    }

    /// <summary>
    ///     "list --duplicates": keeps the applications that have the same name as another application in
    ///     the list after the version number is removed from the name, for example several installed
    ///     versions of one program. Pure: it only reads the entries it is given.
    /// </summary>
    internal static class DuplicateFinder
    {
        /// <summary>Name without the version number, or null when the entry has no usable name.</summary>
        public static string GroupKey(ApplicationUninstallerEntry entry)
        {
            var name = entry?.DisplayNameTrimmed;
            return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        }

        /// <summary>
        ///     The entries of every group of two or more, with the members of a group next to each other.
        ///     Groups are in name order and the members of a group keep the order of the input.
        /// </summary>
        public static IList<ApplicationUninstallerEntry> Apply(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            return entries
                .Select(entry => new { entry, key = GroupKey(entry) })
                .Where(x => x.key != null)
                .GroupBy(x => x.key, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
                .SelectMany(group => group.Select(x => x.entry))
                .ToList();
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

        /// <summary>The fields of the JSON model, which is also the list of valid field names.</summary>
        public static IReadOnlyList<string> AllFields()
        {
            var model = ApplicationEntrySerializer.ToJsonModel(new[] { new ApplicationUninstallerEntry() });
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

        /// <summary>One dictionary per application, holding only the chosen fields in the chosen order.</summary>
        public static List<Dictionary<string, JsonElement>> Project(IEnumerable<ApplicationUninstallerEntry> entries,
            IReadOnlyList<string> fields)
        {
            var rows = JsonSerializer.SerializeToElement(ApplicationEntrySerializer.ToJsonModel(entries));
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
