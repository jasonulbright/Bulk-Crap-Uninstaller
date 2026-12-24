using System.Collections.Generic;
using System.Linq;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BCU_console
{
    /// <summary>
    ///     Turns the matched applications into the entries of an uninstall task, with the same starting status
    ///     that the window gives them: an application with an invalid uninstaller is Invalid, and a protected
    ///     one is Protected unless protection is turned off. Only a Waiting entry is run.
    /// </summary>
    internal static class UninstallTargets
    {
        public static UninstallStatus InitialStatus(ApplicationUninstallerEntry app, bool includeProtected)
        {
            if (!app.IsValid)
                return UninstallStatus.Invalid;
            if (!includeProtected && app.IsProtected)
                return UninstallStatus.Protected;
            return UninstallStatus.Waiting;
        }

        public static List<BulkUninstallEntry> Create(IEnumerable<ApplicationUninstallerEntry> apps, bool includeProtected) =>
            apps.Select(a => new BulkUninstallEntry(a, a.QuietUninstallPossible, InitialStatus(a, includeProtected))).ToList();

        /// <summary>Why an entry was not run, or null for any other status.</summary>
        public static string NotRunReason(UninstallStatus status) => status switch
        {
            UninstallStatus.Protected =>
                "The application is protected (a system component, in use by Windows or by another application, or marked as protected by its installer), so its uninstaller was not run. Pass --include-protected to run it anyway.",
            UninstallStatus.Invalid =>
                "The uninstaller of the application is not valid (its file or its registration is missing), so it was not run.",
            _ => null
        };
    }
}
