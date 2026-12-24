/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Windows.Forms;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Properties;

namespace BulkCrapUninstaller.Functions
{
    internal static class ColorModeConfigurator
    {
        public static SystemColorMode ToSystemColorMode(AppColorMode mode)
        {
            switch (mode)
            {
                case AppColorMode.Light:
                    return SystemColorMode.Classic;
                case AppColorMode.Dark:
                    return SystemColorMode.Dark;
                default:
                    return SystemColorMode.System;
            }
        }

        /// <summary>
        /// Apply the saved color mode. Windows that exist before this call keep their old colors,
        /// so this must run before the first window is created.
        /// </summary>
        public static void ApplySavedColorMode()
        {
            var mode = SystemColorMode.System;
            try
            {
                SettingsEnumGuard.ResetUndefinedValues(Settings.Default);
                mode = ToSystemColorMode(Settings.Default.WindowColorMode);
            }
            catch (Exception ex)
            {
                // A damaged settings value must not stop the startup
                Console.WriteLine(ex);
            }

            Application.SetColorMode(mode);
        }
    }
}
