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
    ///     one is Protected unless protection is turned off. An application whose folder must not be deleted
    ///     as a whole is Skipped. Only a Waiting entry is run.
    /// </summary>
    internal static class UninstallTargets
    {
        /// <param name="quietOnly">
        ///     The run is quiet and unattended, see <see cref="IsQuietOnly" />. An application that has no quiet
        ///     uninstaller is then Skipped, because its own dialogs would wait for answers that nobody gives.
        /// </param>
        public static UninstallStatus InitialStatus(ApplicationUninstallerEntry app, bool includeProtected, bool quietOnly = false)
        {
            if (!app.IsValid)
                return UninstallStatus.Invalid;
            if (OwnProcessReason(app) != null)
                return UninstallStatus.Protected;
            if (!includeProtected && IsProtected(app))
                return UninstallStatus.Protected;
            if (HasNoQuietUninstaller(app, quietOnly))
                return UninstallStatus.Skipped;
            if (FolderRefusal(app) != null)
                return UninstallStatus.Skipped;
            return UninstallStatus.Waiting;
        }

        /// <summary>
        ///     True for an application that is not run without --include-protected: an entry that the scan marks
        ///     as protected, and a system component (SystemComponent is set in its uninstall key). The installer
        ///     of a suite or a bundle hides its packages that way, and the suite still needs them.
        /// </summary>
        public static bool IsProtected(ApplicationUninstallerEntry app) => app != null && (app.IsProtected || app.SystemComponent);

        /// <summary>
        ///     The application as the uninstall result lists it in Matched. IsProtected is the answer of
        ///     <see cref="IsProtected" />, as in the output of the list command (<see cref="FieldSelection.Model" />).
        /// </summary>
        public static MatchedApplication Describe(ApplicationUninstallerEntry app, bool preferQuiet, bool quietOnly) => new()
        {
            DisplayName = app.DisplayName,
            DisplayVersion = app.DisplayVersion,
            Publisher = app.Publisher,
            RegistryKeyName = app.RegistryKeyName,
            UninstallerKind = app.UninstallerKind.ToString(),
            IsProtected = IsProtected(app),
            IsValid = app.IsValid,
            Command = CommandToRun(app, preferQuiet, quietOnly)
        };

        /// <summary>
        ///     A run with /Q that nobody attends (/U, or standard input is redirected) starts quiet uninstallers only.
        /// </summary>
        public static bool IsQuietOnly(bool preferQuiet, bool unattended, bool inputRedirected) =>
            preferQuiet && (unattended || inputRedirected);

        /// <summary>
        ///     The command that the run starts for the application. Null in a quiet-only run for an application that
        ///     has no quiet uninstaller, because nothing is started for it.
        /// </summary>
        public static string CommandToRun(ApplicationUninstallerEntry app, bool preferQuiet, bool quietOnly)
        {
            if (HasNoQuietUninstaller(app, quietOnly) || FolderRefusal(app) != null)
                return null;
            return preferQuiet && app.QuietUninstallPossible ? app.QuietUninstallString : app.UninstallString;
        }

        private static bool HasNoQuietUninstaller(ApplicationUninstallerEntry app, bool quietOnly) =>
            quietOnly && app != null && !UninstallManager.HasQuietUninstaller(app);

        /// <summary>
        ///     Why the folder of an application with no uninstaller is not deleted, or null. An application that
        ///     winget removes first is checked when its folder is the next thing to delete.
        /// </summary>
        private static string FolderRefusal(ApplicationUninstallerEntry app) =>
            app == null || UninstallTools.Winget.WingetFallback.IsPreferredPortable(app) ? null : SimpleDeleteGuard.GetRefusalReason(app);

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
        public static IEnumerable<string> PreRunLines(IEnumerable<BulkUninstallEntry> targets, bool quietOnly = false)
        {
            foreach (var target in targets)
            {
                if (target.CurrentStatus == UninstallStatus.Skipped && HasNoQuietUninstaller(target.UninstallerEntry, quietOnly))
                    yield return $"Will not run, {target.CurrentStatus}: {target.UninstallerEntry.DisplayName} ({NoQuietUninstallerNote})";
                else if (target.CurrentStatus == UninstallStatus.Skipped && FolderRefusal(target.UninstallerEntry) is { } refusal)
                    yield return $"Will not run, {target.CurrentStatus}: {target.UninstallerEntry.DisplayName} ({refusal})";
                else if (target.CurrentStatus != UninstallStatus.Waiting)
                    yield return $"Will not run, {target.CurrentStatus}: {target.UninstallerEntry.DisplayName}";
                else if (IsProtected(target.UninstallerEntry))
                    yield return $"Protected, will run: {target.UninstallerEntry.DisplayName}";
            }
        }

        /// <summary>Short form of the reason, for the line that is printed before the run.</summary>
        public const string NoQuietUninstallerNote = "no quiet uninstaller; run without /Q to use its own dialogs";

        public static List<BulkUninstallEntry> Create(IEnumerable<ApplicationUninstallerEntry> apps, bool includeProtected,
            bool quietOnly = false) =>
            apps.Select(a => new BulkUninstallEntry(a, a.QuietUninstallPossible, InitialStatus(a, includeProtected, quietOnly))).ToList();

        /// <summary>Why an entry was not run, or null for any other status.</summary>
        public static string NotRunReason(UninstallStatus status, ApplicationUninstallerEntry app = null, bool quietOnly = false) =>
            status switch
            {
                UninstallStatus.Skipped when HasNoQuietUninstaller(app, quietOnly) => UninstallManager.NoQuietUninstallerMessage,
                UninstallStatus.Skipped when FolderRefusal(app) is { } refusal => refusal,
                UninstallStatus.Protected when app != null && OwnProcessReason(app) is { } own => own,
                UninstallStatus.Protected =>
                    "The application is protected (a system component, in use by Windows or by another application, or marked as protected by its installer), so its uninstaller was not run. Pass --include-protected to run it anyway.",
                UninstallStatus.Invalid =>
                    "The uninstaller of the application is not valid (its file or its registration is missing), so it was not run.",
                _ => null
            };
    }
}
