using System;
using System.Linq;

namespace BCU_console
{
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
        /// <summary>
        ///     Help is asked for by no arguments, "help" as the command, or /?. A word "help" after
        ///     another command is a value (a file name, for example) and does not ask for help.
        /// </summary>
        public static bool IsHelpRequest(CliArguments args) =>
            args.Help || args.Command == "help" ||
            (args.Command == null && args.Positionals.Any(x => x.Equals("help", StringComparison.OrdinalIgnoreCase)));

        /// <summary>
        ///     True when the command changes the machine and therefore needs administrator rights.
        ///     A dry run only reads, so it does not.
        /// </summary>
        public static bool RequiresElevation(CliArguments args) =>
            args.Command == "uninstall" && !args.DryRun;

        public static bool RequiresElevation(string[] args) => RequiresElevation(ArgumentParser.Parse(args));

        public static StartupAction Decide(string[] args, bool isElevated) =>
            Decide(ArgumentParser.Parse(args), args.Length == 0, isElevated);

        /// <summary>
        ///     Every decision is made on the parsed arguments, so that the value of an option is never
        ///     mistaken for a switch or a command.
        /// </summary>
        public static StartupAction Decide(CliArguments args, bool noArguments, bool isElevated)
        {
            if (noArguments || IsHelpRequest(args))
                return StartupAction.ShowHelp;

            if (args.Version)
                return StartupAction.ShowVersion;

            switch (args.Command)
            {
                case "list":
                case "export":
                case "junk":
                    return StartupAction.Run;
                case "uninstall":
                    // A command line with a syntax error is reported as such, whoever runs it
                    return args.IsValid && RequiresElevation(args) && !isElevated
                        ? StartupAction.NotElevated
                        : StartupAction.Run;
                default:
                    return StartupAction.UnknownCommand;
            }
        }
    }
}
