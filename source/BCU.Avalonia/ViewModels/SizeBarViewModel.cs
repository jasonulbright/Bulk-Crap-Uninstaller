using System;
using System.Globalization;
using BCU.AvaloniaUI.Properties;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     One bar of the size map: an application and its share of the size. The name, the size and the share
    ///     are text. The length of the bar only supports the text.
    /// </summary>
    public sealed class SizeBarViewModel
    {
        /// <param name="largestBytes">The size of the largest application that is shown. Its bar has the full length.</param>
        /// <param name="totalBytes">The size of all applications that are shown.</param>
        public SizeBarViewModel(ApplicationRowViewModel row, long largestBytes, long totalBytes)
        {
            Row = row ?? throw new ArgumentNullException(nameof(row));

            var size = Math.Max(0, row.Info.SizeBytes);
            Fraction = largestBytes > 0 ? Math.Min(1.0, (double)size / largestBytes) : 0;
            Share = totalBytes > 0 ? Math.Min(1.0, (double)size / totalBytes) : 0;
        }

        public ApplicationRowViewModel Row { get; }

        public string Name => Row.Name;
        public string SizeText => Row.Size;

        /// <summary>Length of the bar, from 0 to 1 of the length of the largest application.</summary>
        public double Fraction { get; }

        /// <summary>Share of the size of all applications that are shown, from 0 to 1.</summary>
        public double Share { get; }

        public string ShareText => string.Format(CultureInfo.CurrentCulture, Strings.SizeMap_Share, Share);

        public string AccessibleName => string.Join(", ", Name, SizeText, ShareText);
    }

    public sealed class SortOption
    {
        public SortOption(Models.SortOrder value, string label)
        {
            Value = value;
            Label = label;
        }

        public Models.SortOrder Value { get; }
        public string Label { get; }

        public override string ToString() => Label;
    }
}
