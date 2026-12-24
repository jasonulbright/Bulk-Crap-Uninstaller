using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Tools;
using UninstallTools;
using UninstallTools.Factory;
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
            if (OwnProcessReason(app) != null)
                return UninstallStatus.Protected;
            if (!includeProtected && app.IsProtected)
                return UninstallStatus.Protected;
            return UninstallStatus.Waiting;
        }

        /// <summary>
        ///     Why the entry is never run, even with --include-protected: it is what this program runs on, so
        ///     removing it would stop the uninstall half way. Null for any other entry.
        /// </summary>
        public static string OwnProcessReason(ApplicationUninstallerEntry app) => OwnProcessReason(app, AppContext.BaseDirectory);

        internal static string OwnProcessReason(ApplicationUninstallerEntry app, string programFolder)
        {
            if (ActiveRuntimeProtection.IsActiveRuntime(app))
                return "This is the .NET runtime that BCU-console runs on. Removing it would break the running program, so it is never run, also with --include-protected.";

            var location = app.InstallLocation?.Trim().Trim('"').Trim();
            if (!string.IsNullOrEmpty(location) && !string.IsNullOrEmpty(programFolder) && Path.IsPathFullyQualified(location) &&
                !PathTools.IsDriveRoot(location) && !IsProgramFilesRoot(location) &&
                PathTools.IsPathAtOrInside(location, programFolder))
                return "This is the installation that BCU-console runs from. Removing it would break the running program, so it is never run, also with --include-protected.";
            return null;
        }

        private static bool IsProgramFilesRoot(string path) =>
            new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.Windows)
            }.Any(x => !string.IsNullOrEmpty(x) && PathTools.PathsEqual(x, path));

        /// <summary>The lines printed before the confirmation: what will not run, and which protected applications will.</summary>
        public static IEnumerable<string> PreRunLines(IEnumerable<BulkUninstallEntry> targets)
        {
            foreach (var target in targets)
            {
                if (target.CurrentStatus != UninstallStatus.Waiting)
                    yield return $"Will not run, {target.CurrentStatus}: {target.UninstallerEntry.DisplayName}";
                else if (target.UninstallerEntry.IsProtected)
                    yield return $"Protected, will run: {target.UninstallerEntry.DisplayName}";
            }
        }

        public static List<BulkUninstallEntry> Create(IEnumerable<ApplicationUninstallerEntry> apps, bool includeProtected) =>
            apps.Select(a => new BulkUninstallEntry(a, a.QuietUninstallPossible, InitialStatus(a, includeProtected))).ToList();

        /// <summary>Why an entry was not run, or null for any other status.</summary>
        public static string NotRunReason(UninstallStatus status, ApplicationUninstallerEntry app = null) =>
            status switch
            {
                UninstallStatus.Protected when app != null && OwnProcessReason(app) is { } own => own,
                UninstallStatus.Protected =>
                    "The application is protected (a system component, in use by Windows or by another application, or marked as protected by its installer), so its uninstaller was not run. Pass --include-protected to run it anyway.",
                UninstallStatus.Invalid =>
                    "The uninstaller of the application is not valid (its file or its registration is missing), so it was not run.",
                _ => null
            };
    }
}
