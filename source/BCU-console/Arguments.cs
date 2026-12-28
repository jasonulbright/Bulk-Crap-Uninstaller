using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UninstallTools.Junk.Confidence;

namespace BCU_console
{
    public enum OutputFormat
    {
        None,
        Json,
        Xml,
        /// <summary>Comma separated values. Valid for "list" only.</summary>
        Csv
    }

    /// <summary>
    ///     Result of parsing a command line. A non-null <see cref="Error" /> means the command line is invalid.
    /// </summary>
    internal sealed class CliArguments
    {
        public string Command { get; set; }
        public List<string> Positionals { get; } = new();

        /// <summary>/Q: prefer quiet uninstallers.</summary>
        public bool PreferQuietUninstallers { get; set; }
        /// <summary>/U: no confirmation question.</summary>
        public bool Unattended { get; set; }
        public bool Verbose { get; set; }
        public bool DryRun { get; set; }
        /// <summary>--quiet: no banner and no progress.</summary>
        public bool Quiet { get; set; }
        public bool Help { get; set; }
        public bool Version { get; set; }
        public OutputFormat Format { get; set; }
        public ConfidenceLevel? JunkLevel { get; set; }

        // Selection (list, uninstall)
        public string Name { get; set; }
        public string Publisher { get; set; }
        public string Regex { get; set; }
        public string Guid { get; set; }
        public string Key { get; set; }
        public string Source { get; set; }
        public string InstalledAfter { get; set; }
        public string InstalledBefore { get; set; }

        /// <summary>--folder: the install folder of the application is this folder.</summary>
        public string Folder { get; set; }

        /// <summary>--exe: this program file is inside the install folder of the application.</summary>
        public string Exe { get; set; }

        /// <summary>--elevate: when the command needs administrator rights, start an elevated copy instead of exit code 740.</summary>
        public bool Elevate { get; set; }

        /// <summary>--pause: wait for a key before the window closes, when the program owns its console window.</summary>
        public bool Pause { get; set; }

        /// <summary>--restart-delete: schedule an item that is in use for deletion at the next restart.</summary>
        public bool RestartDelete { get; set; }

        /// <summary>"junk pending --remove": cancel entries of the restart list.</summary>
        public bool Remove { get; set; }

        /// <summary>--exact: name and publisher must be equal, not only contain the text.</summary>
        public bool Exact { get; set; }

        /// <summary>--all: allow a selection that matches more than one application.</summary>
        public bool All { get; set; }

        /// <summary>--include-protected: also run the uninstallers of protected applications (turns off protection, like the setting of the window).</summary>
        public bool IncludeProtected { get; set; }

        // Output of "list"
        public string Fields { get; set; }
        public string Sort { get; set; }

        /// <summary>--duplicates: list only the applications that share a name with another listed application.</summary>
        public bool Duplicates { get; set; }

        // junk command
        /// <summary>junk: scan or remove.</summary>
        public string JunkAction => Command == "junk" && Positionals.Count > 0 ? Positionals[0].ToLowerInvariant() : null;

        /// <summary>--level for the junk command (the uninstall command uses /J).</summary>
        public ConfidenceLevel? Level { get; set; }

        /// <summary>--yes: confirms deletion.</summary>
        public bool Yes { get; set; }
        public bool NoBackup { get; set; }
        public string BackupDir { get; set; }

        /// <summary>--orphans: look for folders in the program folders that no installed application owns.</summary>
        public bool Orphans { get; set; }

        /// <summary>--app-name, --app-publisher, --app-location: leftovers of an application that is already uninstalled.</summary>
        public string AppName { get; set; }
        public string AppPublisher { get; set; }
        public string AppLocation { get; set; }

        /// <summary>--sources: which scanners run.</summary>
        public string Sources { get; set; }

        /// <summary>--winget: add winget package data to the scan (the "Scan winget" setting).</summary>
        public bool Winget { get; set; }

        /// <summary>--store-components: also list framework, resource and optional Store packages.</summary>
        public bool StoreComponents { get; set; }

        /// <summary>--exclude-dir: folders that the drive scan must not read. Can be given more than once.</summary>
        public List<string> ExcludeDirs { get; } = new();

        public bool HasSelectors => Name != null || Publisher != null || Regex != null || Guid != null ||
                                    Key != null || Source != null || InstalledAfter != null || InstalledBefore != null ||
                                    Folder != null || Exe != null;

        public string Error { get; set; }
        public bool IsValid => Error == null;
    }

    internal static class ArgumentParser
    {
        public const string DefaultJunkLevelName = nameof(ConfidenceLevel.VeryGood);

        /// <summary>Options that take a value, written "--name=text" or "--name text".</summary>
        private static readonly HashSet<string> ValueOptions = new(StringComparer.Ordinal)
        {
            "--name", "--publisher", "--regex", "--guid", "--key", "--source", "--installed-after",
            "--installed-before", "--folder", "--exe", "--fields", "--sort", "--sources", "--level", "--backup-dir", "--app-name",
            "--app-publisher", "--app-location", "--exclude-dir", "/f", "--format"
        };

        public static string ValidJunkLevels => string.Join(", ", Enum.GetNames<ConfidenceLevel>().Reverse());

        /// <summary>
        ///     Names only, ignoring case. Numbers, signs, lists and empty text are rejected, because
        ///     Enum.TryParse would accept "9" or "5,7" and turn them into an unintended level.
        /// </summary>
        public static bool TryParseJunkLevel(string text, out ConfidenceLevel level)
        {
            level = default;
            if (string.IsNullOrEmpty(text))
                return false;

            foreach (var name in Enum.GetNames<ConfidenceLevel>())
            {
                if (!name.Equals(text, StringComparison.OrdinalIgnoreCase))
                    continue;
                level = Enum.Parse<ConfidenceLevel>(name);
                return true;
            }
            return false;
        }

        public static bool TryParseFormat(string text, out OutputFormat format)
        {
            format = OutputFormat.None;
            if (string.Equals(text, "json", StringComparison.OrdinalIgnoreCase))
                format = OutputFormat.Json;
            else if (string.Equals(text, "xml", StringComparison.OrdinalIgnoreCase))
                format = OutputFormat.Xml;
            else if (string.Equals(text, "csv", StringComparison.OrdinalIgnoreCase))
                format = OutputFormat.Csv;
            return format != OutputFormat.None;
        }

        /// <summary>
        ///     The format named on the command line, even when the rest of the line is invalid, so that
        ///     an error can still be reported in that format.
        /// </summary>
        public static OutputFormat PeekFormat(string[] args)
        {
            var result = OutputFormat.None;
            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                var value = ValueOf(arg, "/F", "--format");
                if (value == null && i + 1 < args.Length &&
                    (arg.Equals("/F", StringComparison.OrdinalIgnoreCase) || arg.Equals("--format", StringComparison.OrdinalIgnoreCase)))
                    value = args[i + 1];
                if (value != null && TryParseFormat(value, out var format))
                    result = format;
            }
            return result;
        }

        public static CliArguments Parse(string[] args)
        {
            var result = new CliArguments();

            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (arg.Equals("-h", StringComparison.OrdinalIgnoreCase))
                {
                    result.Help = true;
                    continue;
                }

                if (!IsSwitch(arg))
                {
                    if (i == 0)
                        result.Command = arg.Normalize().ToLowerInvariant();
                    else
                        result.Positionals.Add(arg);
                    continue;
                }

                var equals = arg.IndexOf('=');
                var name = (equals < 0 ? arg : arg.Substring(0, equals)).ToLowerInvariant();
                var value = equals < 0 ? null : arg.Substring(equals + 1);

                if (value == null && ValueOptions.Contains(name))
                {
                    // "--name text": the value is the next argument, unless that is another option. A format
                    // is never a path or a switch, so a "/" or "-" start means the value is missing.
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal) &&
                        !(name is "/f" or "--format" && (args[i + 1].StartsWith("/") || args[i + 1].StartsWith("-"))))
                        value = args[++i];
                    else
                    {
                        Fail(result, $"The option \"{arg}\" needs a value");
                        continue;
                    }
                }

                switch (name)
                {
                    case "/q": case "--prefer-quiet": SetFlag(result, arg, value, v => result.PreferQuietUninstallers = v); break;
                    case "/u": case "--unattended": SetFlag(result, arg, value, v => result.Unattended = v); break;
                    case "/v": case "--verbose": SetFlag(result, arg, value, v => result.Verbose = v); break;
                    case "/n": case "--dry-run": SetFlag(result, arg, value, v => result.DryRun = v); break;
                    case "--quiet": SetFlag(result, arg, value, v => result.Quiet = v); break;
                    case "--version": SetFlag(result, arg, value, v => result.Version = v); break;
                    case "/?": case "--help": SetFlag(result, arg, value, v => result.Help = v); break;
                    case "--exact": SetFlag(result, arg, value, v => result.Exact = v); break;
                    case "--all": SetFlag(result, arg, value, v => result.All = v); break;
                    case "--include-protected": SetFlag(result, arg, value, v => result.IncludeProtected = v); break;
                    case "--yes": SetFlag(result, arg, value, v => result.Yes = v); break;
                    case "--no-backup": SetFlag(result, arg, value, v => result.NoBackup = v); break;
                    case "--orphans": SetFlag(result, arg, value, v => result.Orphans = v); break;
                    case "--winget": SetFlag(result, arg, value, v => result.Winget = v); break;
                    case "--duplicates": SetFlag(result, arg, value, v => result.Duplicates = v); break;
                    case "--store-components": SetFlag(result, arg, value, v => result.StoreComponents = v); break;
                    case "--elevate": SetFlag(result, arg, value, v => result.Elevate = v); break;
                    case "--pause": SetFlag(result, arg, value, v => result.Pause = v); break;
                    case "--restart-delete": SetFlag(result, arg, value, v => result.RestartDelete = v); break;
                    case "--remove": SetFlag(result, arg, value, v => result.Remove = v); break;

                    case "--level":
                        if (TryParseJunkLevel(value, out var scanLevel))
                            result.Level = scanLevel;
                        else
                            Fail(result, $"An invalid junk confidence level was passed: \"{value}\". Valid levels are: {ValidJunkLevels}");
                        break;
                    case "--backup-dir": result.BackupDir = NotEmpty(result, arg, value); break;
                    case "--app-name": result.AppName = NotEmpty(result, arg, value); break;
                    case "--app-publisher": result.AppPublisher = NotEmpty(result, arg, value); break;
                    case "--app-location": result.AppLocation = NotEmpty(result, arg, value); break;

                    case "--name": result.Name = NotEmpty(result, arg, value); break;
                    case "--publisher": result.Publisher = NotEmpty(result, arg, value); break;
                    case "--regex": result.Regex = NotEmpty(result, arg, value); break;
                    case "--guid": result.Guid = NotEmpty(result, arg, value); break;
                    case "--key": result.Key = NotEmpty(result, arg, value); break;
                    case "--source": result.Source = NotEmpty(result, arg, value); break;
                    case "--installed-after": result.InstalledAfter = NotEmpty(result, arg, value); break;
                    case "--installed-before": result.InstalledBefore = NotEmpty(result, arg, value); break;
                    case "--folder": result.Folder = NotEmpty(result, arg, value); break;
                    case "--exe": result.Exe = NotEmpty(result, arg, value); break;
                    case "--fields": result.Fields = NotEmpty(result, arg, value); break;
                    case "--sort": result.Sort = NotEmpty(result, arg, value); break;
                    case "--sources": result.Sources = NotEmpty(result, arg, value); break;
                    case "--exclude-dir":
                        var excluded = NotEmpty(result, arg, value);
                        if (excluded != null)
                        {
                            // Quotes are trimmed here, as the scan does, so that the check sees the same path
                            var trimmed = excluded.Trim().Trim('"').Trim();
                            if (trimmed.Length == 0)
                                Fail(result, $"The option \"{arg}\" needs a value");
                            else
                                result.ExcludeDirs.Add(trimmed);
                        }
                        break;

                    case "/f":
                    case "--format":
                        if (!TryParseFormat(value, out var format))
                            Fail(result, $"Unsupported format \"{value}\", valid formats are \"json\", \"xml\" and \"csv\"");
                        else
                            result.Format = format;
                        break;

                    case "/j":
                    case "--junk":
                        if (value == null)
                            result.JunkLevel = ConfidenceLevel.VeryGood;
                        else if (TryParseJunkLevel(value, out var level))
                            result.JunkLevel = level;
                        else
                            Fail(result, $"An invalid junk confidence level was passed: \"{value}\". Valid levels are: {ValidJunkLevels}");
                        break;

                    default:
                        Fail(result, $"Unknown option \"{arg}\"");
                        break;
                }
            }

            if (result.Error == null)
                result.Error = Validate(result);

            return result;
        }

        /// <summary>Checks that the options make sense for the command. Returns the first problem, or null.</summary>
        public static string Validate(CliArguments a)
        {
            var isList = a.Command == "list";
            var isUninstall = a.Command == "uninstall";
            var isExport = a.Command == "export";
            var isJunk = a.Command == "junk";

            if (isUninstall && a.JunkLevel != null && a.Sources != null)
                return "--sources can not be combined with /J: the leftover scan needs the complete list of installed applications";

            var scanOptions = ScanOptionsProblem(a);
            if (scanOptions != null)
                return scanOptions;

            if (!isUninstall && a.IncludeProtected)
                return "--include-protected is valid for uninstall only";
            if (a.Elevate && !isUninstall && !(isJunk && (a.JunkAction == "remove" || (a.JunkAction == "pending" && a.Remove))))
                return "--elevate is valid for uninstall, \"junk remove\" and \"junk pending --remove\" only";
            if (a.Remove && !(isJunk && a.JunkAction == "pending"))
                return "--remove is valid for \"junk pending\" only";
            if (a.Elevate && a.Format != OutputFormat.None)
                return "--elevate can not be combined with --format: the elevated copy writes to its own window";
            if (a.RestartDelete && !(isJunk && a.JunkAction == "remove") && !(isUninstall && a.JunkLevel != null))
                return "--restart-delete is valid for \"junk remove\" and for uninstall with /J only";
            // A bad path is a syntax error before anything else happens, also when the program is not elevated yet
            if (a.Folder != null && !AppFilter.TryResolveSelectorPath(a.Folder, "--folder", false, out _, out var folderProblem))
                return folderProblem;
            if (a.Exe != null && !AppFilter.TryResolveSelectorPath(a.Exe, "--exe", true, out _, out var exeProblem))
                return exeProblem;
            if ((a.Folder != null || a.Exe != null) && a.All)
                return "--all can not be combined with --folder or --exe: a path must select one application, and a path that selects several is never guessed";
            if (a.Format == OutputFormat.Csv && !isList)
                return "--format=csv is valid for list only";

            if (isJunk)
                return ValidateJunk(a);
            if (a.Level != null || a.Yes || a.Orphans || a.AppName != null || a.AppPublisher != null || a.AppLocation != null)
                return "--level, --yes, --orphans and the --app-* options are valid for the junk command only (uninstall uses /J=<level>)";
            if ((a.NoBackup || a.BackupDir != null) && !isUninstall)
                return "--no-backup and --backup-dir are valid for uninstall and junk only";

            if (isList && a.Positionals.Count > 0)
                return $"Unexpected argument \"{a.Positionals[0]}\". Put a value that contains spaces in quotes, for example --name \"Contoso Editor\"";
            if (isUninstall && a.HasSelectors && a.Positionals.Count > 0)
                return $"Unexpected argument \"{a.Positionals[0]}\" next to the selection options. Put a value that contains spaces in quotes, or use either a list file or selection options";

            if (!isList && !isUninstall && a.HasSelectors)
                return "The selection options (--name, --publisher, --regex, --guid, --key, --source, --installed-after, --installed-before, --folder, --exe) are valid for list and uninstall only";
            if (!isList && (a.Fields != null || a.Sort != null))
                return "--fields and --sort are valid for list only";
            // A selection of every installed version of a program is never passed to "uninstall" by this option
            if (!isList && a.Duplicates)
                return "--duplicates is valid for list only";
            if (!isList && !isUninstall && !isExport && a.Sources != null)
                return "--sources is valid for list, export and uninstall only";
            if (!a.HasSelectors && (a.Exact || a.All))
                return "--exact and --all need a selection option such as --name";
            if (!isUninstall && a.All)
                return "--all is valid for uninstall only";
            return null;
        }

        /// <summary>The options that change what the scan for installed applications reads.</summary>
        private static string ScanOptionsProblem(CliArguments a)
        {
            var isScan = a.Command is "list" or "export" or "uninstall" or "junk";
            var given = a.Winget || a.StoreComponents || a.ExcludeDirs.Count > 0;
            if (!given)
                return null;
            if (!isScan)
                return "--winget, --store-components and --exclude-dir are valid for list, export, uninstall and junk only";

            foreach (var dir in a.ExcludeDirs)
            {
                // A relative folder would depend on the current directory, and the scan ignores it
                if (!Path.IsPathFullyQualified(dir))
                    return $"--exclude-dir needs a full path such as D:\\Music, not \"{dir}\" (a drive is written D:\\)";
            }

            var isRemove = a.Command == "junk" && a.JunkAction == "remove";
            var cleansUp = a.Command == "uninstall" && a.JunkLevel != null;
            if ((isRemove || cleansUp) && a.ExcludeDirs.Count > 0)
                return "--exclude-dir can not be combined with \"junk remove\" or /J: an application in a folder that is not scanned would look uninstalled, and its files would look like leftovers";
            if (isRemove && a.Winget)
                return "--winget is not valid for \"junk remove\": it adds package data to the list and removes nothing";
            return null;
        }

        private static string ValidateJunk(CliArguments a)
        {
            var action = a.JunkAction;
            if (action == "pending")
            {
                if (a.Positionals.Count > 2 || a.HasSelectors || a.Orphans || a.AppName != null || a.Level != null || a.JunkLevel != null ||
                    a.Sources != null || a.Yes || a.NoBackup || a.BackupDir != null || a.Exact || a.Fields != null || a.Sort != null ||
                    a.Duplicates || a.RestartDelete)
                    return "\"junk pending\" lists the file operations of the next restart. Its only other options are --remove (with a path or with --all), --elevate, --pause and --format";
                var hasPath = a.Positionals.Count == 2;
                if (!a.Remove)
                    return hasPath || a.All
                        ? "A path or --all is valid with \"junk pending --remove\" only"
                        : null;
                if (hasPath == a.All)
                    return "\"junk pending --remove\" needs one path (the folder or file to cancel) or --all (every delete that BCU queued), not both and not none";
                if (hasPath && !AppFilter.TryResolveSelectorPath(a.Positionals[1], "--remove", false, out _, out var removeProblem))
                    return removeProblem;
                return null;
            }
            if (action != "scan" && action != "remove")
                return "The junk command needs an action: \"junk scan\", \"junk remove\" or \"junk pending\"";

            // The list file, if any, is the second positional argument
            if (a.Positionals.Count > 2)
                return $"Unexpected argument \"{a.Positionals[2]}\". Put a value that contains spaces in quotes";

            var hasList = a.Positionals.Count == 2;

            // Name based removal can not know every live program, so removal is limited to --orphans
            // (and to the cleanup after "uninstall /J"). "junk scan" keeps all selection options and only reads.
            if (action == "remove")
            {
                var removed = RemovedOptionsGiven(a, hasList);
                if (removed.Count > 0)
                    return $"\"junk remove\" no longer accepts {string.Join(", ", removed)}: a leftover found by name can still belong to a program that is in use. " +
                           "It supports --orphans only, and \"uninstall ... /J=<level>\" removes the leftovers of an application it has verifiably uninstalled. " +
                           "Use \"junk scan\" to review the leftovers of a named application and remove them with the BCU window";
                if (!a.Orphans)
                    return "\"junk remove\" needs --orphans (folders in the program folders that no installed application owns). Use \"junk scan\" to review leftovers of a named application";
            }
            var sources = (a.HasSelectors ? 1 : 0) + (hasList ? 1 : 0) + (a.AppName != null ? 1 : 0) + (a.Orphans ? 1 : 0);
            if (sources != 1)
                return "Choose exactly one of: selection options (such as --name), an uninstall list file, --app-name for an application that is already uninstalled, or --orphans";

            // Leftovers are told apart from the files of installed applications by the complete list of
            // installed applications. A limited scan would unprotect the others and would hide that an application is installed.
            if (a.Sources != null)
                return "--sources is not valid for the junk command: the scan needs the complete list of installed applications";
            if (a.JunkLevel != null)
                return "Use --level=<level> with the junk command, /J is for uninstall";
            if ((a.AppPublisher != null || a.AppLocation != null) && a.AppName == null)
                return "--app-publisher and --app-location need --app-name";
            if (a.Fields != null || a.Sort != null)
                return "--fields and --sort are valid for list only";
            if (a.Duplicates)
                return "--duplicates is valid for list only";
            if (a.All && !a.HasSelectors && !hasList)
                return "--all needs a selection";
            if (a.Exact && !a.HasSelectors)
                return "--exact needs a selection option such as --name";

            if (action == "scan")
            {
                if (a.Yes || a.NoBackup || a.BackupDir != null)
                    return "--yes, --no-backup and --backup-dir are valid for \"junk remove\" only";
                return null;
            }

            if (a.Level == null)
                return "\"junk remove\" needs --level=<level>, there is no default. Run \"junk scan\" first to see the confidence of each item";
            if (a.NoBackup && a.BackupDir != null)
                return "--no-backup and --backup-dir can not be combined";
            // A folder that no uninstall entry names has no application to compare it with, so a low score is all there is
            if (a.Orphans && a.Level < ConfidenceLevel.Good)
                return "\"junk remove --orphans\" needs --level=Good or --level=VeryGood. Use \"junk scan --orphans --level=<level>\" to look at the items below Good";
            if (!a.Yes && !a.DryRun)
                return "\"junk remove\" deletes files and registry entries. Pass --yes to confirm, or --dry-run to preview";
            return null;
        }

        private static List<string> RemovedOptionsGiven(CliArguments a, bool hasList)
        {
            var given = new List<string>();
            void Add(bool present, string name)
            {
                if (present)
                    given.Add(name);
            }
            Add(a.AppName != null, "--app-name");
            Add(a.AppPublisher != null, "--app-publisher");
            Add(a.AppLocation != null, "--app-location");
            Add(a.Name != null, "--name");
            Add(a.Publisher != null, "--publisher");
            Add(a.Regex != null, "--regex");
            Add(a.Guid != null, "--guid");
            Add(a.Key != null, "--key");
            Add(a.Source != null, "--source");
            Add(a.InstalledAfter != null, "--installed-after");
            Add(a.InstalledBefore != null, "--installed-before");
            Add(a.Folder != null, "--folder");
            Add(a.Exe != null, "--exe");
            Add(a.Exact, "--exact");
            Add(a.Sources != null, "--sources");
            Add(hasList, "a list file");
            return given;
        }

        private static string NotEmpty(CliArguments result, string arg, string value)
        {
            if (!string.IsNullOrEmpty(value))
                return value;
            Fail(result, $"The option \"{arg}\" needs a value");
            return null;
        }

        private static bool IsSwitch(string arg) =>
            arg.Length > 1 && (arg[0] == '/' || arg.StartsWith("--", StringComparison.Ordinal));

        private static void SetFlag(CliArguments result, string arg, string value, Action<bool> set)
        {
            if (value != null)
                Fail(result, $"The option \"{arg}\" does not take a value");
            else
                set(true);
        }

        private static void Fail(CliArguments result, string message)
        {
            // Keep the first problem, it is the one the user should fix first
            result.Error ??= message;
        }

        private static string ValueOf(string arg, string shortName, string longName)
        {
            foreach (var name in new[] { shortName, longName })
            {
                if (arg.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
                    return arg.Substring(name.Length + 1);
            }
            return null;
        }
    }
}
