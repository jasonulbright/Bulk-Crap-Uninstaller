/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Drawing;

namespace Klocman.Forms.Tools
{
    /// <summary>
    /// Fixed colors that need a second value for dark backgrounds.
    /// </summary>
    public static class ThemeColors
    {
        /// <summary>
        /// Gets if the system colors in use are a dark set.
        /// </summary>
        public static bool UsesDarkColors => IsDark(SystemColors.Window);

        public static bool IsDark(Color background)
        {
            return background.GetBrightness() < 0.5f;
        }

        /// <summary>
        /// Color of the large heading line of a task dialog style message box.
        /// </summary>
        public static Color MainInstructionColor(Color background)
        {
            return IsDark(background)
                ? Color.FromArgb(153, 204, 255)
                : Color.FromArgb(0, 51, 153); // [ColorTranslator.FromHtml("#003399")]
        }

        /// <summary>
        /// Color of text that warns about a risky option. It has a contrast of at least 4.5:1 on white, on the
        /// light control color and on the dark window colors.
        /// </summary>
        public static Color WarningTextColor(Color background)
        {
            return IsDark(background)
                ? Color.FromArgb(255, 138, 101)
                : Color.FromArgb(180, 40, 0);
        }

        /// <summary>
        /// Color of the upper line of an etched two pixel separator.
        /// </summary>
        public static Color SeparatorShadowColor(Color background)
        {
            return IsDark(background) ? SystemColors.ControlDark : Color.DarkGray;
        }

        /// <summary>
        /// Color of the lower line of an etched two pixel separator.
        /// </summary>
        public static Color SeparatorHighlightColor(Color background)
        {
            return IsDark(background) ? SystemColors.ControlLight : Color.White;
        }

        /// <summary>
        /// Replace a fixed dark text color with the system gray text color on a dark background.
        /// </summary>
        public static Color SecondaryTextColor(Color designColor, Color background)
        {
            return IsDark(background) ? SystemColors.GrayText : designColor;
        }
    }
}
