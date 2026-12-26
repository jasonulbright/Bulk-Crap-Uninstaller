namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The columns of the program list that a window of a given width shows. The name, the certificate and
    ///     the size are always shown. The details pane shows the other values for the selected application.
    /// </summary>
    public readonly record struct ListColumnRules(bool ShowPublisher, bool ShowVersion, bool ShowInstalled)
    {
        /// <summary>From this width of the window on, the list shows the install date.</summary>
        public const double InstalledMinWidth = 1408;

        /// <summary>From this width of the window on, the list shows the version.</summary>
        public const double VersionMinWidth = 1312;

        /// <summary>From this width of the window on, the list shows the publisher.</summary>
        public const double PublisherMinWidth = 1216;

        public static ListColumnRules ForWidth(double windowWidth)
        {
            // A width that is not a number yet, as before the first layout, shows every column
            if (double.IsNaN(windowWidth) || windowWidth <= 0) return new ListColumnRules(true, true, true);

            return new ListColumnRules(
                windowWidth >= PublisherMinWidth,
                windowWidth >= VersionMinWidth,
                windowWidth >= InstalledMinWidth);
        }
    }
}
