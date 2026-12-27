using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using BCU.AvaloniaUI.Models;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The columns of the program list that a window of a given width shows. The name, the certificate and
    ///     the size are always shown. The details pane shows the other values for the selected application.
    /// </summary>
    public readonly record struct ListColumnRules(bool ShowPublisher, bool ShowVersion, bool ShowInstalled)
    {
        /// <summary>
        ///     The width that the list card needs for its fixed parts and a name of 184: the check box, the
        ///     certificate, the size, and the padding of the card and of a row. Below it the name is narrower,
        ///     down to its smallest width in the smallest window.
        /// </summary>
        public const double BaseWidth = 448;

        /// <summary>From this width of the list card on, the list shows the publisher (a column of 160).</summary>
        public const double PublisherMinWidth = BaseWidth + 160;

        /// <summary>From this width of the list card on, the list shows the version (a column of 96).</summary>
        public const double VersionMinWidth = PublisherMinWidth + 96;

        /// <summary>From this width of the list card on, the list shows the install date (a column of 96).</summary>
        public const double InstalledMinWidth = VersionMinWidth + 96;

        /// <summary>The padding of the card, of the list and of a row, and the outline of a row, on both sides.</summary>
        public const double CardOverhead = 48;

        /// <summary>The width of the column of the check boxes.</summary>
        public const double CheckWidth = 32;

        /// <summary>The width that is kept for the name before another column shows.</summary>
        public const double NameReserve = 184;

        public const double NameMinWidth = 160;
        public const double NameMaxWidth = 560;

        /// <summary>
        ///     The columns for a width of the list card. The width of the card is the measure, not the width of the
        ///     window: it is what is left after the panes, in each window size and each display scale. A column
        ///     shows only when the name keeps its width, so no column name is cut. The install date goes first,
        ///     then the version, then the publisher.
        /// </summary>
        public static ListColumnRules ForWidth(double listWidth)
        {
            // A width that is not a number yet, as before the first layout, shows every column
            if (double.IsNaN(listWidth) || listWidth <= 0) return new ListColumnRules(true, true, true);

            return new ListColumnRules(
                listWidth >= PublisherMinWidth,
                listWidth >= VersionMinWidth,
                listWidth >= InstalledMinWidth);
        }

        /// <summary>
        ///     The width of a column at a text scale: the saved width times the scale, rounded to the 4 pixel grid. It never passes the
        ///     largest width that a user can save (<see cref="ListColumns.MaximumWidth" />), so a column that was saved wide does not grow
        ///     without a limit and the Name column keeps its room.
        /// </summary>
        public static double ScaledWidth(double width, double textScale)
        {
            var scaled = Math.Round(width * textScale / 4, MidpointRounding.AwayFromZero) * 4;
            return Math.Min(scaled, Math.Max(width, ListColumns.MaximumWidth));
        }

        /// <summary>The name, the certificate and the size stay in a narrow window. Each other column can go.</summary>
        public static bool AlwaysShows(ListColumn column)
        {
            return column is ListColumn.Name or ListColumn.Certificate or ListColumn.Size;
        }

        /// <summary>
        ///     The layout of the list for the columns that the user chose and a width of the list card. The
        ///     columns are in the order of the user. A column that can go shows only when the name keeps its
        ///     width: the columns are taken from left to right, and from the first one that does not fit on, none
        ///     shows. With the default columns the result is that of <see cref="ForWidth" />.
        /// </summary>
        public static ColumnLayout Layout(double listWidth, IReadOnlyList<ColumnState>? columns, bool showCheckBoxes, double textScale = 1)
        {
            // The text size setting makes the text of the columns wider. The width of a column grows with it, on the 4 pixel grid, so a
            // badge or a column name is not cut. At the scale 1 (Standard) each width is the saved width.
            var chosen = ListColumns.Normalize(columns).Where(x => x.IsVisible)
                .Select(x => textScale > 1 && x.Column != ListColumn.Name ? x with { Width = ScaledWidth(x.Width, textScale) } : x).ToList();
            var unlimited = double.IsNaN(listWidth) || listWidth <= 0;

            var used = CardOverhead + (showCheckBoxes ? CheckWidth : 0) + NameReserve +
                       chosen.Where(x => AlwaysShows(x.Column) && x.Column != ListColumn.Name).Sum(x => x.Width);
            var tracks = new List<ColumnTrack>(chosen.Count + 2)
            {
                new(ColumnLayout.CheckKey, new GridLength(showCheckBoxes ? CheckWidth : 0), 0, double.PositiveInfinity, showCheckBoxes)
            };

            var fits = true;
            foreach (var state in chosen)
            {
                if (state.Column == ListColumn.Name)
                {
                    // The name takes the free width before the empty column at the right end does
                    // The name is the one column that ends with an ellipsis (its tooltip has the whole name), so with a larger text it gives
                    // way: its smallest width holds the same number of characters, which are wider
                    var nameMin = textScale > 1 ? Math.Floor(NameMinWidth / textScale / 4) * 4 : NameMinWidth;
                    tracks.Add(new ColumnTrack(state.Column.ToString(), new GridLength(1000, GridUnitType.Star), nameMin, NameMaxWidth, true));
                    continue;
                }

                var shows = true;
                if (!AlwaysShows(state.Column))
                {
                    fits = fits && (unlimited || used + state.Width <= listWidth);
                    shows = fits;
                    if (shows) used += state.Width;
                }
                tracks.Add(new ColumnTrack(state.Column.ToString(), new GridLength(shows ? state.Width : 0), 0, double.PositiveInfinity, shows));
            }

            tracks.Add(new ColumnTrack(ColumnLayout.FillKey, new GridLength(1, GridUnitType.Star), 0, double.PositiveInfinity, true));
            return new ColumnLayout(tracks);
        }
    }
}
