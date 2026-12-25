using System;
using System.Collections.Generic;
using System.Globalization;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     The group of a name in the program list: its first letter, one group for all digits, or one group for
    ///     names with no letter and no digit.
    /// </summary>
    public readonly struct GroupKey : IEquatable<GroupKey>, IComparable<GroupKey>
    {
        private enum Rank
        {
            Other = 0,
            Digits = 1,
            Letter = 2
        }

        private readonly Rank _rank;
        private readonly string? _letter;

        private GroupKey(Rank rank, string? letter)
        {
            _rank = rank;
            _letter = letter;
        }

        public string Title
        {
            get
            {
                switch (_rank)
                {
                    case Rank.Letter: return _letter!;
                    case Rank.Digits: return Strings.Group_Digits;
                    default: return Strings.Group_Other;
                }
            }
        }

        public static GroupKey FromName(string? name)
        {
            var first = FirstLetterOrDigit(name);
            if (first == null) return new GroupKey(Rank.Other, null);
            if (char.IsDigit(first, 0)) return new GroupKey(Rank.Digits, null);
            return new GroupKey(Rank.Letter, first.ToUpper(CultureInfo.CurrentCulture));
        }

        /// <summary>The first letter or digit of the text as one text element, or null when it has none.</summary>
        internal static string? FirstLetterOrDigit(string? text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            var elements = StringInfo.GetTextElementEnumerator(text);
            while (elements.MoveNext())
            {
                var element = elements.GetTextElement();
                if (char.IsLetterOrDigit(element, 0)) return element;
            }
            return null;
        }

        public int CompareTo(GroupKey other)
        {
            if (_rank != other._rank) return _rank.CompareTo(other._rank);
            return string.Compare(_letter, other._letter, StringComparison.CurrentCultureIgnoreCase);
        }

        public bool Equals(GroupKey other)
        {
            return _rank == other._rank && string.Equals(_letter, other._letter, StringComparison.CurrentCultureIgnoreCase);
        }

        public override bool Equals(object? obj)
        {
            return obj is GroupKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_rank, _letter == null ? 0 : StringComparer.CurrentCultureIgnoreCase.GetHashCode(_letter));
        }

        public static bool operator ==(GroupKey left, GroupKey right) => left.Equals(right);
        public static bool operator !=(GroupKey left, GroupKey right) => !left.Equals(right);

        public static IComparer<GroupKey> Comparer { get; } = Comparer<GroupKey>.Default;
    }
}
