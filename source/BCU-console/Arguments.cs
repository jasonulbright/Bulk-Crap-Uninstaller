using System;
using System.Collections.Generic;
using System.Linq;
using UninstallTools.Junk.Confidence;

namespace BCU_console
{
    public enum OutputFormat
    {
        None,
        Json,
        Xml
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

        /// <summary>--exact: name and publisher must be equal, not only contain the text.</summary>
        public bool Exact { get; set; }

        /// <summary>--all: allow a selection that matches more than one application.</summary>
        public bool All { get; set; }

        // Output of "list"
        public string Fields { get; set; }
        public string Sort { get; set; }

        /// <summary>--sources: which scanners run.</summary>
        public string Sources { get; set; }

        public bool HasSelectors => Name != null || Publisher != null || Regex != null || Guid != null ||
                                    Key != null || Source != null || InstalledAfter != null || InstalledBefore != null;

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
            "--installed-before", "--fields", "--sort", "--sources"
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
            return format != OutputFormat.None;
        }

        /// <summary>
        ///     The format named on the command line, even when the rest of the line is invalid, so that
        ///     an error can still be reported in that format.
        /// </summary>
        public static OutputFormat PeekFormat(string[] args)
        {
            var result = OutputFormat.None;
            foreach (var arg in args)
            {
                var value = ValueOf(arg, "/F", "--format");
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
                    // "--name text": the value is the next argument, unless that is another option
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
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
                    case "/?": SetFlag(result, arg, value, v => result.Help = v); break;
                    case "--exact": SetFlag(result, arg, value, v => result.Exact = v); break;
                    case "--all": SetFlag(result, arg, value, v => result.All = v); break;

                    case "--name": result.Name = NotEmpty(result, arg, value); break;
                    case "--publisher": result.Publisher = NotEmpty(result, arg, value); break;
                    case "--regex": result.Regex = NotEmpty(result, arg, value); break;
                    case "--guid": result.Guid = NotEmpty(result, arg, value); break;
                    case "--key": result.Key = NotEmpty(result, arg, value); break;
                    case "--source": result.Source = NotEmpty(result, arg, value); break;
                    case "--installed-after": result.InstalledAfter = NotEmpty(result, arg, value); break;
                    case "--installed-before": result.InstalledBefore = NotEmpty(result, arg, value); break;
                    case "--fields": result.Fields = NotEmpty(result, arg, value); break;
                    case "--sort": result.Sort = NotEmpty(result, arg, value); break;
                    case "--sources": result.Sources = NotEmpty(result, arg, value); break;

                    case "/f":
                    case "--format":
                        if (!TryParseFormat(value, out var format))
                            Fail(result, $"Unsupported format \"{value}\", valid formats are \"json\" and \"xml\"");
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

            if (isList && a.Positionals.Count > 0)
                return $"Unexpected argument \"{a.Positionals[0]}\". Put a value that contains spaces in quotes, for example --name \"Contoso Editor\"";
            if (isUninstall && a.HasSelectors && a.Positionals.Count > 0)
                return $"Unexpected argument \"{a.Positionals[0]}\" next to the selection options. Put a value that contains spaces in quotes, or use either a list file or selection options";

            if (!isList && !isUninstall && a.HasSelectors)
                return "The selection options (--name, --publisher, --regex, --guid, --key, --source, --installed-after, --installed-before) are valid for list and uninstall only";
            if (!isList && (a.Fields != null || a.Sort != null))
                return "--fields and --sort are valid for list only";
            if (!isList && !isUninstall && !isExport && a.Sources != null)
                return "--sources is valid for list, export and uninstall only";
            if (!a.HasSelectors && (a.Exact || a.All))
                return "--exact and --all need a selection option such as --name";
            if (!isUninstall && a.All)
                return "--all is valid for uninstall only";
            return null;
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
