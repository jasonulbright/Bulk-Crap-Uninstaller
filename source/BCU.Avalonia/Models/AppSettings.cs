using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BCU.AvaloniaUI.Models
{
    public enum ThemeChoice
    {
        System = 0,
        Light,
        Dark
    }

    /// <summary>
    ///     The density of the window: the height of the controls and rows, the gaps and the corner radius. The type
    ///     size does not change. The value is the position of the density slider.
    /// </summary>
    public enum DensityLevel
    {
        /// <summary>Control 28, row 32 (a step less in each gap).</summary>
        Compact = 0,

        /// <summary>The stock Fluent 2 values: control 32, row 40, radius 4. The default.</summary>
        Standard = 1,

        /// <summary>The signed-off mockup: control 36, row 44, radius 6.</summary>
        Comfortable = 2
    }

    /// <summary>
    ///     The size of the application icon in the rows of the list. Small is the size that the list always had.
    ///     A row grows only when the icon needs more room than the row height of the density level gives.
    /// </summary>
    public enum IconSizeLevel
    {
        /// <summary>24 x 24. The default.</summary>
        Small = 0,

        /// <summary>32 x 32.</summary>
        Medium = 1,

        /// <summary>40 x 40.</summary>
        Large = 2
    }

    /// <summary>
    ///     The size of the text of the window: the whole type ramp of Fluent 2 is scaled. Rows and controls grow only
    ///     as far as the text needs. Standard is the stock ramp (caption 12, body 14, subtitle 20, title 28).
    /// </summary>
    public enum TextSizeLevel
    {
        /// <summary>The stock Fluent 2 type ramp. The default.</summary>
        Standard = 0,

        /// <summary>About 115% of the stock ramp.</summary>
        Larger = 1,

        /// <summary>About 130% of the stock ramp.</summary>
        Largest = 2
    }

    /// <summary>
    ///     Reads a number that is null or a number. Any other value (a text, an object) gives null, so a damaged
    ///     value of this field does not make the whole settings file unreadable.
    /// </summary>
    public sealed class LenientNumberConverter : JsonConverter<double?>
    {
        public override double? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            double? result = null;
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetDouble(out var number)) result = number;
            else reader.Skip();
            return result;
        }

        public override void Write(Utf8JsonWriter writer, double? value, JsonSerializerOptions options)
        {
            if (value.HasValue) writer.WriteNumberValue(value.Value);
            else writer.WriteNullValue();
        }
    }

    /// <summary>The order of the applications in the list.</summary>
    public enum SortOrder
    {
        Name = 0,
        Publisher,

        /// <summary>The largest application first. An application with no size comes last.</summary>
        Size,

        /// <summary>The newest install date first. An application with no date comes last.</summary>
        InstallDate,

        /// <summary>By the text of the certificate state.</summary>
        Certificate,

        /// <summary>The lowest version first. An application with no version comes last.</summary>
        Version,

        /// <summary>By the support link. An application with no support link comes last.</summary>
        SupportLink,

        /// <summary>By the update link. An application with no update link comes last.</summary>
        UpdateLink,

        /// <summary>By the estimated last use, the most recent first. An application with no estimate comes last.</summary>
        LastUsed
    }

    /// <summary>
    ///     What the window keeps between two runs of the program: the look, the filters, the order of the list
    ///     and the size of the window. The search text and the choices of an uninstall are not kept.
    /// </summary>
    public sealed record AppSettings
    {
        public UninstallPreferences Uninstall { get; init; } = new();

        public const double MinimumWindowSize = 200;
        public const double MaximumWindowSize = 16384;

        public ThemeChoice Theme { get; init; }

        /// <summary>The density of the window. Standard is the stock Fluent 2 baseline.</summary>
        public DensityLevel Density { get; init; } = DensityLevel.Standard;

        /// <summary>The size of the application icon in the rows of the list. Small is the size of the earlier versions.</summary>
        public IconSizeLevel IconSize { get; init; } = IconSizeLevel.Small;

        /// <summary>The size of the text of the window. Standard is the stock Fluent 2 type ramp.</summary>
        public TextSizeLevel TextSize { get; init; } = TextSizeLevel.Standard;

        /// <summary>Use the Mica window material where the system has it.</summary>
        public bool UseMica { get; init; } = true;

        /// <summary>The active quick filter. Null shows the applications of every certificate state.</summary>
        public CertificateState? Filter { get; init; }

        public bool HideMicrosoft { get; init; }
        public bool ShowUnregistered { get; init; } = true;
        public bool ShowSystemComponents { get; init; }
        public bool ShowProtected { get; init; }
        public bool ShowTweaks { get; init; } = true;
        public bool ShowStoreApps { get; init; } = true;
        public bool ShowGroups { get; init; } = true;
        public SortOrder Sort { get; init; }

        /// <summary>Turn the order of <see cref="Sort" /> around. An application with no value still comes last.</summary>
        public bool ReverseSort { get; init; }
        public bool ShowSizeMap { get; init; }

        /// <summary>The size of the window when it is not maximized. Null for the size of the design.</summary>
        public double? WindowWidth { get; init; }

        public double? WindowHeight { get; init; }
        public bool IsMaximized { get; init; }

        /// <summary>
        ///     The position of the window when it is not maximized, in device pixels of the virtual screen (the left
        ///     and the top edge). Null when none is saved, for example in a file of an older version. A value that
        ///     is not a number gives null and keeps the other settings. The window checks the place against the
        ///     screens before it uses it (see WindowPlacement).
        /// </summary>
        [JsonConverter(typeof(LenientNumberConverter))]
        public double? WindowLeft { get; init; }

        [JsonConverter(typeof(LenientNumberConverter))]
        public double? WindowTop { get; init; }

        /// <summary>
        ///     The place of the Hunter window, in device pixels of the virtual screen (the left and the top edge). Null
        ///     when none is saved. The window checks it against the screens before it uses it (see WindowPlacement).
        /// </summary>
        [JsonConverter(typeof(LenientNumberConverter))]
        public double? HunterLeft { get; init; }

        [JsonConverter(typeof(LenientNumberConverter))]
        public double? HunterTop { get; init; }

        /// <summary>The condition that the active quick filter adds to the switches, for example only web browsers.</summary>
        public ListCondition Only { get; init; }

        /// <summary>
        ///     The shown columns of the list in their order, with the widths that are not the default. Null for
        ///     the default columns. See <see cref="ListColumns.FromSettings" />.
        /// </summary>
        public ColumnSettings? Columns { get; init; }

        public ListDoubleClickAction DoubleClick { get; init; } = ListDoubleClickAction.ShowDetails;

        /// <summary>
        ///     Each row has a check box that marks the application for the next action. Without the check boxes
        ///     the selected rows are the marked applications.
        /// </summary>
        public bool ShowCheckBoxes { get; init; } = true;

        public bool ShowToolbar { get; init; } = true;
        public bool ShowSettingsPane { get; init; } = true;
        public bool ShowStatusBar { get; init; } = true;

        /// <summary>
        ///     Easy mode: a plain list of programs, one search box and one Uninstall button, with the safe defaults of the
        ///     engine. The other settings stay as they are, so the window has them again when the mode is off.
        /// </summary>
        public bool EasyMode { get; init; }

        /// <summary>
        ///     True until the user answers the offer of Easy mode that the window shows on the first run. The offer is
        ///     shown again at the next start while the value is true.
        /// </summary>
        public bool SuggestEasyMode { get; init; }

        /// <summary>
        ///     The same settings with every value that is out of its range replaced by its default. A file that
        ///     was changed by hand can hold such values.
        /// </summary>
        public AppSettings Sanitized()
        {
            var defaults = new AppSettings();
            var sizeIsValid = IsValidSize(WindowWidth) && IsValidSize(WindowHeight);
            var placeIsValid = IsValidCoordinate(WindowLeft) && IsValidCoordinate(WindowTop);
            var hunterPlaceIsValid = IsValidCoordinate(HunterLeft) && IsValidCoordinate(HunterTop);
            return this with
            {
                Uninstall = (Uninstall ?? new UninstallPreferences()).Sanitized(),
                Theme = Enum.IsDefined(Theme) ? Theme : defaults.Theme,
                Density = Enum.IsDefined(Density) ? Density : defaults.Density,
                IconSize = Enum.IsDefined(IconSize) ? IconSize : defaults.IconSize,
                TextSize = Enum.IsDefined(TextSize) ? TextSize : defaults.TextSize,
                Filter = Filter == null || Enum.IsDefined(Filter.Value) ? Filter : null,
                Sort = Enum.IsDefined(Sort) ? Sort : defaults.Sort,
                Only = Enum.IsDefined(Only) ? Only : defaults.Only,
                DoubleClick = Enum.IsDefined(DoubleClick) ? DoubleClick : defaults.DoubleClick,
                // The value is read and written again, so a second use of a column and a width out of range are gone
                Columns = ListColumns.ToSettings(ListColumns.FromSettings(Columns)),
                // One value alone gives no usable size
                WindowWidth = sizeIsValid ? WindowWidth : null,
                WindowHeight = sizeIsValid ? WindowHeight : null,
                // One value alone gives no place
                WindowLeft = placeIsValid ? WindowLeft : null,
                WindowTop = placeIsValid ? WindowTop : null,
                // One value alone gives no place
                HunterLeft = hunterPlaceIsValid ? HunterLeft : null,
                HunterTop = hunterPlaceIsValid ? HunterTop : null
            };
        }

        private static bool IsValidCoordinate(double? value)
        {
            return value.HasValue && !double.IsNaN(value.Value) && Math.Abs(value.Value) <= MaximumCoordinate;
        }

        /// <summary>The largest distance of the window from the origin of the virtual screen that is a place.</summary>
        public const double MaximumCoordinate = 1_000_000;

        private static bool IsValidSize(double? value)
        {
            return value.HasValue && !double.IsNaN(value.Value) && value.Value >= MinimumWindowSize && value.Value <= MaximumWindowSize;
        }
    }
}
