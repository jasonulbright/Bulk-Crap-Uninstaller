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

        /// <summary>The languages that have a file Strings.&lt;culture&gt;.resx. English is the neutral text.</summary>
        internal static readonly string[] Shipped =
        {
            "ar", "cs", "de", "el", "es", "fr", "hu", "id", "it", "ja", "ko", "nl", "pl", "pt-BR", "pt", "ru", "sl", "sv", "tr", "uk", "vi",
            "zh-Hans", "zh-Hant"
        };

        /// <summary>
        ///     The name of the culture that the switch gave, or null when the window uses the language of Windows. The
        ///     restart with administrator rights passes it on.
        /// </summary>
        internal static string? ExplicitName { get; private set; }

        /// <summary>
        ///     The culture that the arguments name, as "--culture=de" or "--culture de". When the switch is there more
        ///     than once, the last valid name counts. Null when no valid name is there.
        /// </summary>
        internal static CultureInfo? ReadCulture(string[] args)
        {
            CultureInfo? found = null;
            for (var i = 0; i < args.Length; i++)
            {
                var argument = args[i];
                string? name = null;
                if (argument.StartsWith(CultureSwitch + "=", StringComparison.OrdinalIgnoreCase))
                {
                    name = argument.Substring(CultureSwitch.Length + 1);
                }
                else if (string.Equals(argument, CultureSwitch, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    name = args[i + 1];
                }

                found = Find(name) ?? found;
            }

            return found;
        }

        /// <summary>
        ///     The culture of a name such as "de", "pt-BR" or "zh" (Simplified Chinese). Null for an empty name, a name
        ///     that is not a culture, and a name with no file of texts and no English text (for example "xx").
        /// </summary>
        internal static CultureInfo? Find(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            name = name.Trim();
            if (string.Equals(name, "zh", StringComparison.OrdinalIgnoreCase)) name = "zh-Hans";
            try
            {
                var culture = CultureInfo.GetCultureInfo(name);
                return HasTexts(culture) ? culture : null;
            }
            catch (CultureNotFoundException)
            {
                return null;
            }
        }

        /// <summary>True when the culture or a parent of it is English or has a file of texts.</summary>
        private static bool HasTexts(CultureInfo culture)
        {
            for (var current = culture; current.Name.Length > 0; current = current.Parent)
            {
                if (current.TwoLetterISOLanguageName == "en" && current.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return true;
                if (Shipped.Contains(current.Name, StringComparer.OrdinalIgnoreCase)) return true;
            }

            return false;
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
            ExplicitName = culture?.Name;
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
