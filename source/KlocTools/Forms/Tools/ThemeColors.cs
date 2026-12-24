/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Drawing;
using System.Windows.Forms;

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
        /// Color of a hyperlink. It has a contrast of at least 4.5:1 on white, on the light control color and
        /// on the dark window and control colors.
        /// </summary>
        public static Color LinkColor(Color background)
        {
            return IsDark(background)
                ? Color.FromArgb(140, 196, 255)
                : Color.FromArgb(0, 0, 255);
        }

        /// <summary>
        /// Color of a visited hyperlink. Same contrast limits as <see cref="LinkColor"/>.
        /// </summary>
        public static Color VisitedLinkColor(Color background)
        {
            return IsDark(background)
                ? Color.FromArgb(210, 180, 255)
                : Color.FromArgb(128, 0, 128);
        }

        /// <summary>
        /// Color of a link while it is pressed. In light colors this is the default red of a link label.
        /// </summary>
        public static Color ActiveLinkColor(Color background)
        {
            return IsDark(background)
                ? Color.FromArgb(255, 150, 150)
                : Color.FromArgb(255, 0, 0);
        }

        /// <summary>
        /// Color of a disabled link. Only used on dark colors, where the default gray is too dark to read.
        /// </summary>
        public static Color DisabledLinkColor(Color background)
        {
            return IsDark(background)
                ? Color.FromArgb(150, 150, 150)
                : SystemColors.GrayText;
        }

        /// <summary>
        /// Set the link colors of every <see cref="LinkLabel"/> in the control tree for the background of
        /// the label.
        /// </summary>
        public static void ApplyLinkColors(Control root)
        {
            if (root == null) return;
            foreach (Control child in root.Controls)
            {
                if (child is LinkLabel link)
                {
                    var background = EffectiveBackColor(link);
                    // Light colors keep the defaults of the control
                    if (IsDark(background))
                    {
                        link.LinkColor = LinkColor(background);
                        link.ActiveLinkColor = ActiveLinkColor(background);
                        link.VisitedLinkColor = VisitedLinkColor(background);
                        link.DisabledLinkColor = DisabledLinkColor(background);
                    }
                }
                ApplyLinkColors(child);
            }
        }

        private static Color EffectiveBackColor(Control control)
        {
            for (var c = control; c != null; c = c.Parent)
                if (c.BackColor.A == 255) return c.BackColor;
            return SystemColors.Control;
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
