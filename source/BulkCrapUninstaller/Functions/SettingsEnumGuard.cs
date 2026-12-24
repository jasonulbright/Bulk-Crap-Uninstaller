using System;
using System.Configuration;

namespace BulkCrapUninstaller.Functions
{
    internal static class SettingsEnumGuard
    {
        /// <summary>
        /// Replace every enum setting that holds a value the enum does not define (for example after a
        /// hand edit) with its default. Such a value cannot be serialized, which makes every later Save throw.
        /// </summary>
        public static void ResetUndefinedValues(ApplicationSettingsBase settings)
        {
            foreach (SettingsProperty property in settings.Properties)
            {
                var type = property.PropertyType;
                if (!type.IsEnum) continue;

                try
                {
                    var current = settings[property.Name];
                    if (current != null && Enum.IsDefined(type, current)) continue;

                    var defaultText = property.DefaultValue as string;
                    settings[property.Name] = !string.IsNullOrEmpty(defaultText) && Enum.TryParse(type, defaultText, out var parsed)
                                              && Enum.IsDefined(type, parsed)
                        ? parsed
                        : Enum.GetValues(type).GetValue(0);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                }
            }
        }
    }
}
