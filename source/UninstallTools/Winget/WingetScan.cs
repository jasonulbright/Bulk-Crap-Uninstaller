using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UninstallTools.Properties;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Adds the winget data to the application list and remembers what went wrong, so that the user can be told.
    /// </summary>
    public static class WingetScan
    {
        /// <summary>
        ///     Problems found during the last scan, for example a failed or skipped winget query. Empty if the last
        ///     scan was complete, or if the scan is off.
        /// </summary>
        public static IReadOnlyList<string> LastScanMessages { get; private set; } = Array.Empty<string>();

        /// <summary>
        ///     Mark the entries that winget knows. A failing catalog never stops the scan of the other programs.
        /// </summary>
        /// <returns>The problems that were found. They are also kept in <see cref="LastScanMessages" />.</returns>
        internal static IReadOnlyList<string> Apply(IEnumerable<ApplicationUninstallerEntry> entries, IWingetCatalog catalog)
        {
            IReadOnlyList<string> messages;
            try
            {
                var packages = catalog.GetInstalledPackages();
                messages = catalog.LastMessages;
                WingetPackageMatcher.Apply(entries, packages);
            }
            catch (Exception ex)
            {
                Trace.WriteLine(@"Failed to read winget packages: " + ex);
                messages = [string.Format(CultureInfo.CurrentCulture, Localisation.Winget_Scan_Failed, ex.Message)];
            }

            LastScanMessages = messages;
            return messages;
        }
    }
}
