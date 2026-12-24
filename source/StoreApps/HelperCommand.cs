using System;

namespace StoreApps
{
    public enum HelperVerb
    {
        Invalid,
        Query,
        /// <summary>Original "/query": line based output, current user, main packages.</summary>
        LegacyQuery,
        /// <summary>Original "/uninstall full-name": remove for the current user.</summary>
        LegacyUninstall,
        /// <summary>Remove one package.</summary>
        Remove,
        /// <summary>Show what removing one package would do, without removing anything.</summary>
        Plan
    }

    /// <summary>
    /// Parsed helper command line.
    /// </summary>
    public sealed class HelperCommand
    {
        public HelperVerb Verb { get; private init; }
        public QueryScope Scope { get; private init; } = QueryScope.CurrentUser;
        public bool IncludeComponents { get; private init; }
        public string FullName { get; private init; }
        public RemovalScope RemovalScope { get; private init; } = RemovalScope.CurrentUser;

        /// <summary>Also stop Windows from installing the app for new users. Only valid for all users.</summary>
        public bool Deprovision { get; private init; }

        /// <summary>Largest accepted timeout. A wait handle takes the timeout as a 32-bit number of milliseconds.</summary>
        public const int MaxTimeoutSeconds = int.MaxValue / 1000;

        /// <summary>
        /// Limit a timeout to what a wait handle takes, which is a 32-bit number of milliseconds.
        /// A longer wait would throw after the removal already started.
        /// </summary>
        public static TimeSpan ClampWaitTimeout(TimeSpan timeout)
        {
            return timeout.TotalMilliseconds > int.MaxValue ? TimeSpan.FromMilliseconds(int.MaxValue) : timeout;
        }

        /// <summary>Longest time to wait for a removal.</summary>
        public TimeSpan Timeout { get; private init; } = DefaultRemovalTimeout;

        public static readonly TimeSpan DefaultRemovalTimeout = TimeSpan.FromMinutes(10);

        /// <summary>Why the command line was rejected. Set when <see cref="Verb"/> is Invalid.</summary>
        public string Problem { get; private init; }

        private static HelperCommand Invalid(string problem) => new() { Verb = HelperVerb.Invalid, Problem = problem };

        public static HelperCommand Parse(string[] args)
        {
            if (args == null || args.Length == 0)
                return Invalid("No command given");

            var verb = args[0];

            if (args.Length == 1 && verb.Equals("/query", StringComparison.OrdinalIgnoreCase))
                return new HelperCommand { Verb = HelperVerb.LegacyQuery };

            if (args.Length == 2 && verb.Equals("/uninstall", StringComparison.OrdinalIgnoreCase))
                return string.IsNullOrWhiteSpace(args[1])
                    ? Invalid("The package full name is empty")
                    : new HelperCommand { Verb = HelperVerb.LegacyUninstall, FullName = args[1] };

            if (verb.Equals("query", StringComparison.OrdinalIgnoreCase))
                return ParseQuery(args);

            if (verb.Equals("remove", StringComparison.OrdinalIgnoreCase))
                return ParseRemove(args, HelperVerb.Remove);

            if (verb.Equals("plan", StringComparison.OrdinalIgnoreCase))
                return ParseRemove(args, HelperVerb.Plan);

            return Invalid("Unknown command: " + verb);
        }

        private static HelperCommand ParseRemove(string[] args, HelperVerb verb)
        {
            string fullName = null;
            var scope = RemovalScope.CurrentUser;
            var timeout = DefaultRemovalTimeout;
            var deprovision = false;

            for (var i = 1; i < args.Length; i++)
            {
                var option = args[i];
                var hasValue = i + 1 < args.Length;

                if (option.Equals("--full-name", StringComparison.OrdinalIgnoreCase))
                {
                    if (!hasValue) return Invalid("Missing value for --full-name");
                    fullName = args[++i];
                }
                else if (option.Equals("--scope", StringComparison.OrdinalIgnoreCase))
                {
                    if (!hasValue) return Invalid("Missing value for --scope");
                    var value = args[++i];
                    if (value.Equals("user", StringComparison.OrdinalIgnoreCase)) scope = RemovalScope.CurrentUser;
                    else if (value.Equals("all", StringComparison.OrdinalIgnoreCase)) scope = RemovalScope.AllUsers;
                    else return Invalid("Unknown scope: " + value);
                }
                else if (option.Equals("--deprovision", StringComparison.OrdinalIgnoreCase))
                {
                    deprovision = true;
                }
                else if (option.Equals("--timeout-seconds", StringComparison.OrdinalIgnoreCase))
                {
                    if (!hasValue) return Invalid("Missing value for --timeout-seconds");
                    if (!int.TryParse(args[++i], System.Globalization.NumberStyles.None,
                            System.Globalization.CultureInfo.InvariantCulture, out var seconds) || seconds < 1 || seconds > MaxTimeoutSeconds)
                        return Invalid("The timeout must be between 1 and " + MaxTimeoutSeconds + " seconds");
                    timeout = TimeSpan.FromSeconds(seconds);
                }
                else
                {
                    return Invalid("Unknown option: " + option);
                }
            }

            if (string.IsNullOrWhiteSpace(fullName))
                return Invalid("The package full name is required (--full-name)");

            if (deprovision && (verb != HelperVerb.Remove || scope != RemovalScope.AllUsers))
                return Invalid("--deprovision is only valid for remove with --scope all");

            return new HelperCommand
            {
                Verb = verb, FullName = fullName, RemovalScope = scope, Timeout = timeout, Deprovision = deprovision
            };
        }

        private static HelperCommand ParseQuery(string[] args)
        {
            var scope = QueryScope.CurrentUser;
            var components = false;

            for (var i = 1; i < args.Length; i++)
            {
                var option = args[i];
                if (option.Equals("--components", StringComparison.OrdinalIgnoreCase))
                {
                    components = true;
                }
                else if (option.Equals("--scope", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length) return Invalid("Missing value for --scope");
                    var value = args[++i];
                    if (value.Equals("user", StringComparison.OrdinalIgnoreCase)) scope = QueryScope.CurrentUser;
                    else if (value.Equals("all", StringComparison.OrdinalIgnoreCase)) scope = QueryScope.AllUsers;
                    else return Invalid("Unknown scope: " + value);
                }
                else
                {
                    return Invalid("Unknown option: " + option);
                }
            }

            return new HelperCommand { Verb = HelperVerb.Query, Scope = scope, IncludeComponents = components };
        }
    }
}
