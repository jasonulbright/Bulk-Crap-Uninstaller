/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml.Serialization;
using Klocman.Extensions;
using Klocman.IO;
using UninstallTools.Properties;

namespace UninstallTools.Lists
{
    public sealed class FilterCondition : ITestEntry, ICloneable
    {
        public FilterCondition() : this(null)
        {
        }

        public FilterCondition(string filterText) : this (filterText, ComparisonMethod.Any, null)
        {
        }

        public FilterCondition(string filterText, ComparisonMethod comparisonMethod, string targetPropertyName)
        {
            if (string.IsNullOrEmpty(targetPropertyName))
                TargetProperty = ComparisonTargetInfo.AllTargetComparison;
            else
                TargetPropertyId = targetPropertyName;

            FilterText = filterText ?? Localisation.UninstallListEditor_NewCondition;
            ComparisonMethod = comparisonMethod;
        }
        
        public object Clone()
        {
            return new FilterCondition (FilterText, ComparisonMethod, null)
            {
                TargetProperty = TargetProperty
            };
        }

        /// <summary>
        ///     Negate results of TestString, null is not affected.
        /// </summary>
        public bool InvertResults { get; set; }

        public ComparisonMethod ComparisonMethod { get; set; }
        public string FilterText { get; set; }

        public string TargetPropertyId
        {
            get { return TargetProperty?.Id ?? string.Empty; }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    TargetProperty = ComparisonTargetInfo.AllTargetComparison;
                }
                else
                {
                    TargetProperty = ComparisonTargetInfo.ComparisonTargets
                        .FirstOrDefault(x => x.Id.Equals(value, StringComparison.InvariantCultureIgnoreCase))
                                     ?? ComparisonTargetInfo.AllTargetComparison;
                }
            }
        }

        private ComparisonTargetInfo TargetProperty { get; set; }

        /// <summary>
        ///     Test if the input matches this condition. Returns null if it is impossible to determine.
        /// </summary>
        public bool? TestEntry(ApplicationUninstallerEntry input)
        {
            if (!Enabled) return null;

            var allTargets = ReferenceEquals(TargetProperty, ComparisonTargetInfo.AllTargetComparison);

            if (ComparisonMethod is ComparisonMethod.GreaterThan or ComparisonMethod.LessThan)
                return TestOrder(input, allTargets);

            var targets = allTargets
                ? ComparisonTargetInfo.ComparisonTargets.Where(x => x.PossibleStrings == null && !x.IsOrderedValue)
                    .Select(x => x.Getter(input))
                : new[] {TargetProperty.Getter(input)};

            bool? result = null;

            foreach (var target in targets.Where(target => !string.IsNullOrEmpty(target)))
            {
                try
                {
                    switch (ComparisonMethod)
                    {
                        case ComparisonMethod.Equals:
                            result = target.Equals(FilterText, StringComparison.InvariantCultureIgnoreCase);
                            break;

                        case ComparisonMethod.Any:
                            result = target.ContainsAny(
                                FilterText.Split((char[]) null, StringSplitOptions.RemoveEmptyEntries),
                                StringComparison.InvariantCultureIgnoreCase);
                            break;

                        case ComparisonMethod.StartsWith:
                            result = target.StartsWith(FilterText, StringComparison.InvariantCultureIgnoreCase);
                            break;

                        case ComparisonMethod.EndsWith:
                            result = target.EndsWith(FilterText, StringComparison.InvariantCultureIgnoreCase);
                            break;

                        case ComparisonMethod.Contains:
                            result = target.Contains(FilterText, StringComparison.InvariantCultureIgnoreCase);
                            break;

                        case ComparisonMethod.Regex:
                            // After too many timeouts the pattern is not run again: it counts as no match
                            if (MaxRegexTimeouts > 0 && RegexTimeouts >= MaxRegexTimeouts) break;
                            result = FilterRegex.Get(FilterText).IsMatch(target);
                            break;

                        default:
                            throw new InvalidOperationException("Unknown FilterComparisonMethod");
                    }
                }
                catch (InvalidOperationException)
                {
                    throw;
                }
                catch (RegexMatchTimeoutException)
                {
                    // As for a pattern that is not valid: this value gives no result
                    Interlocked.Increment(ref _regexTimeouts);
                }
                catch
                {
                    //result = null;
                }

                if (result == true)
                    return !InvertResults;
            }

            if (!result.HasValue) return null;
            return InvertResults ? !result.Value : result.Value;
        }

        private int _regexTimeouts;

        /// <summary>
        ///     The longest time that one test of a regular expression against one value takes. A pattern from an
        ///     uninstall list file can need a time that grows with each character of the value. After this time the
        ///     test of the value ends without a result, as for a pattern that is not valid.
        /// </summary>
        public static readonly TimeSpan RegexMatchTimeout = TimeSpan.FromMilliseconds(250);

        /// <summary>The number of tests of this condition that ended because of <see cref="RegexMatchTimeout" />.</summary>
        [XmlIgnore]
        public int RegexTimeouts => Volatile.Read(ref _regexTimeouts);

        /// <summary>
        ///     When this is more than 0 and <see cref="RegexTimeouts" /> reached it, the regular expression is not
        ///     run again and gives no result. 0, the default, sets no limit.
        /// </summary>
        [XmlIgnore]
        public int MaxRegexTimeouts { get; set; }

        /// <summary>
        ///     The compiled regular expressions of the conditions. A pattern is run without backtracking where the
        ///     pattern permits it, so the time of a test grows only in proportion to the length of the value. A
        ///     pattern with a construct that needs backtracking (a backreference, a lookaround) is run with
        ///     backtracking. Both have <see cref="RegexMatchTimeout" />. The result of a match is the same.
        /// </summary>
        private static class FilterRegex
        {
            // A list has few different patterns. The limit only keeps a long session from holding each pattern that it ever saw.
            private const int MaximumCount = 256;
            private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Regex> Cache = new(StringComparer.Ordinal);

            public static Regex Get(string pattern)
            {
                ArgumentNullException.ThrowIfNull(pattern);
                if (Cache.TryGetValue(pattern, out var known)) return known;

                // A pattern that is not valid throws here each time, as Regex.IsMatch did
                var created = Create(pattern);
                // At the limit one other pattern goes, not all of them: the patterns of the list in use stay compiled
                if (Cache.Count >= MaximumCount)
                {
                    foreach (var key in Cache.Keys)
                    {
                        if (Cache.TryRemove(key, out _)) break;
                    }
                }
                return Cache.GetOrAdd(pattern, created);
            }

            private static Regex Create(string pattern)
            {
                try
                {
                    return new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, RegexMatchTimeout);
                }
                catch (NotSupportedException)
                {
                    return new Regex(pattern, RegexOptions.CultureInvariant, RegexMatchTimeout);
                }
            }
        }

        /// <summary>
        ///     Test if the target value is greater or less than the filter text.
        ///     A search in all properties tests only sizes and dates, because the order of unrelated texts has no meaning.
        /// </summary>
        private bool? TestOrder(ApplicationUninstallerEntry input, bool allTargets)
        {
            var targets = allTargets
                ? ComparisonTargetInfo.ComparisonTargets.Where(x => x.IsOrderedValue)
                : new[] {TargetProperty};

            // A text such as "1.5" is a size and, in many cultures, also a date. In a search in all properties the size wins.
            if (allTargets && TryParseSizeInKb(FilterText, out _))
                targets = targets.Where(x => x.ValueType != typeof(DateTime));

            bool? result = null;

            foreach (var target in targets)
            {
                var order = CompareToFilterText(target.ValueGetter(input), FilterText, !allTargets);
                if (!order.HasValue) continue;

                result = ComparisonMethod == ComparisonMethod.GreaterThan ? order.Value > 0 : order.Value < 0;
                if (result == true)
                    return !InvertResults;
            }

            if (!result.HasValue) return null;
            return InvertResults ? !result.Value : result.Value;
        }

        /// <summary>
        ///     Compare a property value with the filter text. Returns null if the value is unknown or the text has the wrong format.
        /// </summary>
        internal static int? CompareToFilterText(object value, string filterText, bool allowTextOrder)
        {
            if (value == null || string.IsNullOrWhiteSpace(filterText)) return null;

            switch (value)
            {
                case FileSize size:
                    var sizeKb = size.GetKbSize();
                    if (sizeKb <= 0 || !TryParseSizeInKb(filterText, out var filterKb)) return null;
                    return sizeKb.CompareTo(filterKb);

                case DateTime date:
                    if (date == DateTime.MinValue || !TryParseDate(filterText, out var filterDate)) return null;
                    return date.Date.CompareTo(filterDate.Date);
            }

            var text = value.ToString();
            if (string.IsNullOrWhiteSpace(text)) return null;

            if (TryParseVersion(text, out var version) && TryParseVersion(filterText, out var filterVersion))
                return version.CompareTo(filterVersion);

            return allowTextOrder
                ? Math.Sign(string.Compare(text.Trim(), filterText.Trim(), StringComparison.InvariantCultureIgnoreCase))
                : null;
        }

        /// <summary>
        ///     Read a size such as "500", "500 MB", "1.5GB" or "1,5 gb". A number without a unit is in megabytes.
        /// </summary>
        internal static bool TryParseSizeInKb(string text, out long sizeInKb)
        {
            sizeInKb = 0;
            var match = Regex.Match(text ?? string.Empty, @"^\s*(\d+(?:[.,]\d+)?)\s*([a-zA-Z]*)\s*$", RegexOptions.CultureInvariant);
            if (!match.Success) return false;

            double multiplier;
            switch (match.Groups[2].Value.ToUpperInvariant())
            {
                case "B": multiplier = 1d / 1024; break;
                case "K": case "KB": multiplier = 1; break;
                case "": case "M": case "MB": multiplier = 1024; break;
                case "G": case "GB": multiplier = 1024d * 1024; break;
                case "T": case "TB": multiplier = 1024d * 1024 * 1024; break;
                default: return false;
            }

            if (!double.TryParse(match.Groups[1].Value.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var number))
                return false;

            var result = number * multiplier;
            if (result > long.MaxValue) return false;

            sizeInKb = (long)result;
            return true;
        }

        private static bool TryParseDate(string text, out DateTime date)
        {
            return DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out date)
                   || DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out date);
        }

        /// <summary>
        ///     Read the leading numeric parts of a version, at most four. A suffix such as "-beta" or " (64-bit)" is ignored,
        ///     so "10.0-beta" is greater than "9.5". A whole number counts as a version with one part.
        /// </summary>
        internal static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            var match = Regex.Match(text ?? string.Empty, @"^\s*[vV]?(\d+(?:\.\d+){0,3})", RegexOptions.CultureInvariant);
            if (!match.Success) return false;

            var number = match.Groups[1].Value;
            if (!number.Contains('.'))
                number += ".0";

            return Version.TryParse(number, out version);
        }

        public bool Enabled { get; set; } = true;

        public override string ToString()
        {
            return $"{FilterText}"; // | {ComparisonMethod.GetLocalisedName()} {TargetProperty.DisplayName}";
        }
    }
}