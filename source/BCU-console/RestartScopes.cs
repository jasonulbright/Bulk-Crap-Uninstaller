using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Junk.Containers;

namespace BCU_console
{
    /// <summary>
    ///     The program location that a delete at restart may touch for a leftover. Pure functions, so that a test can
    ///     check them. The location is always the one place that the removed program owned.
    /// </summary>
    internal static class RestartScopes
    {
        /// <summary>
        ///     For the leftovers of an uninstalled application: its install folder, and only when the folder is trusted as the
        ///     folder of this application alone (strong trust). A weak guess of the folder is not enough to delete at the next boot.
        /// </summary>
        public static string ForApplication(IJunkResult junk) =>
            junk?.Application is { } app && app.GetInstallLocationTrust() == InstallLocationTrust.Strong
                ? app.InstallLocation
                : null;

        /// <summary>For an orphan folder: the folder itself. There is no other owner to ask.</summary>
        public static string ForOrphan(IJunkResult junk) => (junk as FileSystemJunk)?.Path?.FullName;
    }
}
