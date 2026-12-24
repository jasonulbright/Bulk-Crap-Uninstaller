using System;
using System.Drawing;

namespace BrightIdeasSoftware
{
    /// <summary>
    /// Color choices for drawing on dark backgrounds.
    /// </summary>
    public static class DarkModeColors
    {
        /// <summary>
        /// The lowest contrast ratio at which text counts as readable (WCAG 2 level AA for normal text).
        /// </summary>
        public const double MinimumTextContrast = 4.5;

        /// <summary>
        /// Hyperlink color for dark backgrounds.
        /// </summary>
        public static readonly Color Link = Color.FromArgb(140, 196, 255);

        /// <summary>
        /// Visited hyperlink color for dark backgrounds.
        /// </summary>
        public static readonly Color VisitedLink = Color.FromArgb(210, 180, 255);

        /// <summary>
        /// Gets if the system colors in use are a dark set. This reads only the current window color,
        /// so it is safe to call for every drawn cell.
        /// </summary>
        public static bool UsesDarkColors
        {
            get { return IsDarkBackground(SystemColors.Window); }
        }

        /// <summary>
        /// Is white text more readable than black text on this background?
        /// </summary>
        public static bool IsDarkBackground(Color background)
        {
            return ContrastRatio(Color.White, background) > ContrastRatio(Color.Black, background);
        }

        /// <summary>
        /// Relative luminance of a color as defined by WCAG 2, from 0 (black) to 1 (white). Alpha is ignored.
        /// </summary>
        public static double RelativeLuminance(Color color)
        {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        /// <summary>
        /// Contrast ratio of two colors as defined by WCAG 2, from 1 (same luminance) to 21 (black on white).
        /// </summary>
        public static double ContrastRatio(Color first, Color second)
        {
            double l1 = RelativeLuminance(first);
            double l2 = RelativeLuminance(second);
            return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
        }

        /// <summary>
        /// Return black or white, whichever has the higher contrast on the background.
        /// </summary>
        public static Color ReadableTextColor(Color background)
        {
            return IsDarkBackground(background) ? Color.White : Color.Black;
        }

        /// <summary>
        /// Return the preferred color if it is readable on the background, otherwise black or white.
        /// </summary>
        public static Color EnsureReadable(Color preferred, Color background)
        {
            if (!preferred.IsEmpty && ContrastRatio(preferred, background) >= MinimumTextContrast)
                return preferred;
            return ReadableTextColor(background);
        }

        /// <summary>
        /// Choose a hyperlink color that is readable on the background.
        /// The color of the style is kept when it is readable. The dark background link color is the
        /// second choice. The normal text color is the last choice.
        /// </summary>
        /// <param name="styleColor">The color that the hyperlink style asks for</param>
        /// <param name="visited">Has the link been visited?</param>
        /// <param name="background">The background of the cell</param>
        /// <param name="textColor">The color of normal text in the same row</param>
        public static Color ReadableLinkColor(Color styleColor, bool visited, Color background, Color textColor)
        {
            if (!styleColor.IsEmpty && ContrastRatio(styleColor, background) >= MinimumTextContrast)
                return styleColor;

            Color alternative = visited ? VisitedLink : Link;
            if (ContrastRatio(alternative, background) >= MinimumTextContrast)
                return alternative;

            return EnsureReadable(textColor, background);
        }

        private static double Linear(byte channel)
        {
            double c = channel / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}
