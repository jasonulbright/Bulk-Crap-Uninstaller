using System;
using System.Globalization;
using Avalonia.Media;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The language of the window. Windows gives the language of the system. The switch --culture gives another
    ///     language, for a test and for a user who wants one. The switch sets the UI culture only: numbers and dates
    ///     keep the format of the regional settings.
    /// </summary>
    internal static class UiLanguage
    {
        internal const string CultureSwitch = "--culture";

        /// <summary>
        ///     The culture that the arguments name, as "--culture=de" or "--culture de". Null when the switch is not
        ///     there, when it has no value or when the name is not a culture.
        /// </summary>
        internal static CultureInfo? ReadCulture(string[] args)
        {
            string? name = null;
            for (var i = 0; i < args.Length; i++)
            {
                var argument = args[i];
                if (argument.StartsWith(CultureSwitch + "=", StringComparison.OrdinalIgnoreCase))
                {
                    name = argument.Substring(CultureSwitch.Length + 1);
                }
                else if (string.Equals(argument, CultureSwitch, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    name = args[i + 1];
                }
            }

            return Find(name);
        }

        /// <summary>The culture of a name such as "de" or "pt-BR". Null for an empty name or an unknown name.</summary>
        internal static CultureInfo? Find(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            try
            {
                var culture = CultureInfo.GetCultureInfo(name.Trim());
                // The invariant culture has the name "": it is not a language.
                return culture.Name.Length == 0 ? null : culture;
            }
            catch (CultureNotFoundException)
            {
                return null;
            }
        }

        /// <summary>Sets the UI culture of this thread and of the threads that start later.</summary>
        internal static void Apply(CultureInfo culture)
        {
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }

        /// <summary>Applies the switch of the arguments, if there is one. Returns the culture that is now in use.</summary>
        internal static CultureInfo ApplySwitch(string[] args)
        {
            var culture = ReadCulture(args);
            if (culture != null) Apply(culture);
            return CultureInfo.CurrentUICulture;
        }

        /// <summary>Right to left for a language that is written from right to left, such as Arabic.</summary>
        internal static FlowDirection FlowDirectionOf(CultureInfo culture)
        {
            return culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        }
    }
}
