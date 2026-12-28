using System;
using System.Collections.Generic;
using System.Linq;
using UninstallTools.Uninstaller;

namespace BCU_console
{
    /// <summary>
    ///     Process exit codes. Win32 error values are reused where one fits. The same table is
    ///     printed by "help" and documented in doc\console.md.
    /// </summary>
    internal static class ExitCodes
    {
        /// <summary>The operation completed. Every selected uninstaller completed.</summary>
        public const int Success = 0;

        /// <summary>Some, not all, selected uninstallers or junk items failed.</summary>
        public const int SomeFailed = 2;

        /// <summary>Every selected uninstaller failed.</summary>
        public const int AllFailed = 3;

        /// <summary>The selection matched more than one application and --all was not given.</summary>
        public const int AmbiguousMatch = 4;

        /// <summary>
        ///     A junk removal found items, and every one that was not already removed is protected, so nothing was
        ///     removed and protected items remain.
        /// </summary>
        public const int NothingRemoved = 5;

        /// <summary>
        ///     A source of installed applications could not be read, so the list of installed applications is
        ///     incomplete and no leftovers were removed.
        /// </summary>
        public const int IncompleteScan = 6;

        /// <summary>
        ///     Nothing failed, and at least one leftover is scheduled for deletion at the next restart (ERROR_SUCCESS_REBOOT_REQUIRED).
        ///     The scheduled items are not deleted yet. The program never restarts the computer.
        /// </summary>
        public const int RestartPending = 3010;

        /// <summary>Unexpected error (ERROR_UNHANDLED_EXCEPTION is not used: 13 predates this table).</summary>
        public const int UnexpectedError = 13;

        /// <summary>Invalid command, option, option value or file (ERROR_INVALID_PARAMETER).</summary>
        public const int InvalidSyntax = 87;

        /// <summary>The command needs administrator rights (ERROR_ELEVATION_REQUIRED).</summary>
        public const int NotElevated = 740;

        /// <summary>No installed application matched the selection or list (ERROR_NOT_FOUND).</summary>
        public const int NoMatch = 1168;

        /// <summary>Cancelled by the user, by answering no or by Ctrl+C (ERROR_CANCELLED).</summary>
        public const int Cancelled = 1223;

        /// <summary>
        ///     Exit code of an uninstall run. Cancellation wins, then an empty selection. Only an
        ///     application that ended as Completed counts as success, a skipped, protected or
        ///     invalid one does not.
        /// </summary>
        public static int ForUninstall(IReadOnlyCollection<UninstallStatus> results, bool cancelled, int junkFailures)
        {
            if (cancelled)
                return Cancelled;
            if (results.Count == 0)
                return NoMatch;

            var failed = results.Count(x => x != UninstallStatus.Completed);
            if (failed == results.Count)
                return AllFailed;
            if (failed > 0 || junkFailures > 0)
                return SomeFailed;
            return Success;
        }

        /// <summary>
        ///     Outcome of selecting applications, before anything runs. Null means the selection can proceed.
        ///     A selection by name, GUID or similar refuses more than one match unless the user allowed it.
        /// </summary>
        public static int? ForSelection(int matchCount, bool refuseMany)
        {
            if (matchCount == 0)
                return NoMatch;
            if (matchCount > 1 && refuseMany)
                return AmbiguousMatch;
            return null;
        }

        /// <summary>
        ///     Exit code of a junk scan. The items are listed in every case, and a warning about an incomplete list of
        ///     installed applications gives <see cref="IncompleteScan" /> like it does for a junk removal.
        /// </summary>
        public static int ForJunkScan(string incompleteScanWarning) =>
            incompleteScanWarning == null ? Success : IncompleteScan;

        /// <summary>
        ///     Exit code of a command that lists installed applications. The applications are listed in every case, and
        ///     a registry that could not be read gives <see cref="IncompleteScan" />.
        /// </summary>
        public static int ForList(string registryProblem) =>
            registryProblem == null ? Success : IncompleteScan;

        /// <summary>
        ///     Exit code of an uninstall run after a scan in which the registry could not be read. A result that
        ///     depends on a complete list (success, or no match) becomes <see cref="IncompleteScan" />. A failure or
        ///     another refusal keeps its own code.
        /// </summary>
        public static int WithRegistryProblem(int exitCode, string registryProblem) =>
            registryProblem != null && (exitCode == Success || exitCode == NoMatch) ? IncompleteScan : exitCode;

        /// <summary>
        ///     Exit code of a junk removal run or dry run. A dry run gives the code the real run would give: items that
        ///     would be deleted count as deleted.
        /// </summary>
        public static int ForJunkRun(JunkEnvelope report) =>
            ForJunk(report.Deleted + report.WouldDelete, report.Failed, report.Protected, report.Scheduled);

        /// <summary>
        ///     Exit code of a junk removal. A protected item is not a failure, but a run that deleted nothing and
        ///     left protected items behind says so. An item that was already removed does not count either way: a run
        ///     with only such items succeeds, and one with such items and protected items is that same case.
        /// </summary>
        public static int ForJunk(int deleted, int failed, int protectedItems, int scheduled = 0)
        {
            // A scheduled item is progress: it is not a failure, and it is not deleted yet
            if (failed > 0)
                return deleted + scheduled == 0 ? AllFailed : SomeFailed;
            if (scheduled > 0)
                return RestartPending;
            return deleted == 0 && protectedItems > 0 ? NothingRemoved : Success;
        }

        /// <summary>
        ///     The exit code of an uninstall run with leftover cleanup: a run that would give success gives
        ///     <see cref="RestartPending" /> when leftovers were scheduled for the restart.
        /// </summary>
        public static int WithScheduledLeftovers(int exitCode, int scheduled) =>
            exitCode == Success && scheduled > 0 ? RestartPending : exitCode;

        /// <summary>Short name of a code for messages and JSON.</summary>
        public static string Describe(int code)
        {
            switch (code)
            {
                case Success: return "Success";
                case SomeFailed: return "SomeFailed";
                case AllFailed: return "AllFailed";
                case AmbiguousMatch: return "AmbiguousMatch";
                case NothingRemoved: return "NothingRemoved";
                case IncompleteScan: return "IncompleteScan";
                case RestartPending: return "RestartPending";
                case UnexpectedError: return "UnexpectedError";
                case InvalidSyntax: return "InvalidSyntax";
                case NotElevated: return "NotElevated";
                case NoMatch: return "NoMatch";
                case Cancelled: return "Cancelled";
                default: return "Unknown";
            }
        }
    }
}
