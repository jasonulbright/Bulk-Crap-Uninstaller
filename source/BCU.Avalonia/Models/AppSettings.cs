using System;

namespace BCU.AvaloniaUI.Models
{
    public enum ThemeChoice
    {
        System = 0,
        Light,
        Dark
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
        Version
    }

    /// <summary>
    ///     What the window keeps between two runs of the program: the look, the filters, the order of the list
    ///     and the size of the window. The search text and the choices of an uninstall are not kept.
    /// </summary>
    public sealed record AppSettings
    {
        public const double MinimumWindowSize = 200;
        public const double MaximumWindowSize = 16384;

        public ThemeChoice Theme { get; init; }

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
        ///     The same settings with every value that is out of its range replaced by its default. A file that
        ///     was changed by hand can hold such values.
        /// </summary>
        public AppSettings Sanitized()
        {
            var defaults = new AppSettings();
            var sizeIsValid = IsValidSize(WindowWidth) && IsValidSize(WindowHeight);
            return this with
            {
                Theme = Enum.IsDefined(Theme) ? Theme : defaults.Theme,
                Filter = Filter == null || Enum.IsDefined(Filter.Value) ? Filter : null,
                Sort = Enum.IsDefined(Sort) ? Sort : defaults.Sort,
                // One value alone gives no usable size
                WindowWidth = sizeIsValid ? WindowWidth : null,
                WindowHeight = sizeIsValid ? WindowHeight : null
            };
        }

        private static bool IsValidSize(double? value)
        {
            return value.HasValue && !double.IsNaN(value.Value) && value.Value >= MinimumWindowSize && value.Value <= MaximumWindowSize;
        }
    }
}
