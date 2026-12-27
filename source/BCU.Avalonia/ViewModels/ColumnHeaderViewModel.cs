using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Input;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     The name of one column of the list. It is a button: it sorts the list by the column, and a second
    ///     use turns the order around. The order is given as text for a screen reader and as a mark next to
    ///     the name.
    /// </summary>
    public sealed class ColumnHeaderViewModel : ObservableObject
    {
        private bool _isSorted;
        private bool _isAscending;

        public ColumnHeaderViewModel(SortOrder order, string label, Action<ColumnHeaderViewModel> activate)
        {
            if (activate == null) throw new ArgumentNullException(nameof(activate));
            Order = order;
            Label = label ?? throw new ArgumentNullException(nameof(label));
            SortCommand = new RelayCommand(() => activate(this));
        }

        public SortOrder Order { get; }
        public string Label { get; }
        public ICommand SortCommand { get; }

        /// <summary>The list is sorted by this column.</summary>
        public bool IsSorted => _isSorted;

        /// <summary>With <see cref="IsSorted" />: the lowest value is first.</summary>
        public bool IsAscending => _isAscending;

        /// <summary>The mark of the order next to the name. Empty when the list is not sorted by this column.</summary>
        public string DirectionMark => !_isSorted ? string.Empty : _isAscending ? Strings.Column_MarkAscending : Strings.Column_MarkDescending;

        public string AccessibleName => string.Format(CultureInfo.CurrentCulture,
            !_isSorted ? Strings.Column_NotSorted : _isAscending ? Strings.Column_SortedAscending : Strings.Column_SortedDescending,
            Label);

        public void Update(bool isSorted, bool isAscending)
        {
            if (_isSorted == isSorted && _isAscending == isAscending) return;
            _isSorted = isSorted;
            _isAscending = isAscending;
            // An empty name tells the bindings that every property changed.
            OnPropertyChanged(string.Empty);
        }

        /// <summary>True when the first order of the column has the lowest value first. Size and date start with the highest.</summary>
        public static bool StartsAscending(SortOrder order)
        {
            return order != SortOrder.Size && order != SortOrder.InstallDate && order != SortOrder.LastUsed;
        }
    }

    /// <summary>
    ///     Compares version texts part by part: a part that is a number in both texts is compared as a number,
    ///     so that 1.10 comes after 1.9.
    /// </summary>
    public sealed class VersionTextComparer : IComparer<string>
    {
        public static readonly VersionTextComparer Instance = new();

        private static readonly char[] Separators = { '.', '-', '+', ' ', '_' };

        public int Compare(string? x, string? y)
        {
            var left = (x ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            var right = (y ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries);

            for (var i = 0; i < Math.Min(left.Length, right.Length); i++)
            {
                var result = IsNumber(left[i], out var a) && IsNumber(right[i], out var b)
                    ? a.CompareTo(b)
                    : string.Compare(left[i], right[i], StringComparison.OrdinalIgnoreCase);
                if (result != 0) return result;
            }
            return left.Length.CompareTo(right.Length);
        }

        private static bool IsNumber(string text, out ulong value)
        {
            return ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }
}
