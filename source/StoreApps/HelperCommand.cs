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
        LegacyUninstall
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

            return Invalid("Unknown command: " + verb);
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
