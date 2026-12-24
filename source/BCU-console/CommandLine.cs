using System;
using System.Linq;

namespace BCU_console
{
    /// <summary>
    ///     Process exit codes. Win32 error values are reused where one fits.
    /// </summary>
    internal static class ExitCodes
    {
        public const int Success = 0;
        public const int InvalidCommand = 1;
        public const int UnexpectedError = 13;
        public const int InvalidSyntax = 87;
        public const int NotElevated = 740;
        public const int Cancelled = 1223;
    }

    public enum StartupAction
    {
        ShowHelp,
        ShowVersion,
        UnknownCommand,
        Run,
        NotElevated
    }

    /// <summary>
    ///     Decides what the program does for a command line, before any scan starts.
    ///     Pure function: the caller supplies the elevation state.
    /// </summary>
    internal static class CommandLine
    {
        public static bool IsHelpRequest(string[] args) =>
            args.Length == 0 || args.Any(x => x.Equals("help", StringComparison.OrdinalIgnoreCase) ||
                                              x.Equals("/?", StringComparison.OrdinalIgnoreCase));

        public static bool IsVersionRequest(string[] args) =>
            args.Any(x => x.Equals("--version", StringComparison.OrdinalIgnoreCase));

        public static bool IsDryRun(string[] args) =>
            args.Any(x => x.Equals("/N", StringComparison.OrdinalIgnoreCase) ||
                          x.Equals("--dry-run", StringComparison.OrdinalIgnoreCase));

        /// <summary>
        ///     True when the command changes the machine and therefore needs administrator rights.
        ///     A dry run only reads, so it does not.
        /// </summary>
        public static bool RequiresElevation(string[] args) =>
            args.Length > 0 &&
            args[0].Equals("uninstall", StringComparison.OrdinalIgnoreCase) &&
            !IsDryRun(args);

        public static StartupAction Decide(string[] args, bool isElevated)
        {
            if (IsHelpRequest(args))
                return StartupAction.ShowHelp;

            if (IsVersionRequest(args))
                return StartupAction.ShowVersion;

            switch (args[0].Normalize().ToLowerInvariant())
            {
                case "list":
                case "export":
                    return StartupAction.Run;
                case "uninstall":
                    return RequiresElevation(args) && !isElevated ? StartupAction.NotElevated : StartupAction.Run;
                default:
                    return StartupAction.UnknownCommand;
            }
        }
    }
}
