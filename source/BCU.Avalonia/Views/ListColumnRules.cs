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
    }
}
