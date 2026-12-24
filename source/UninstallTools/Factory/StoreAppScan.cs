using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using StoreApps;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    /// <summary>
    /// Result of asking the Store app helper for the installed packages.
    /// </summary>
    internal sealed class StoreAppScanResult
    {
        public List<PackageRecord> Packages { get; } = [];

        /// <summary>
        /// Problems that the user should know about, for example a list that is incomplete. Localised.
        /// </summary>
        public List<string> Messages { get; } = [];

        /// <summary>
        /// Not localised reason why the list is not the complete list of packages, null when it is complete.
        /// </summary>
        public string Incomplete { get; set; }
    }

    internal static class StoreAppScan
    {
        private const int BadArgumentsExitCode = 160;

        /// <summary>
        /// Ask the helper for packages. The newest command is tried first. An older helper that does not know
        /// the command line is asked again with the commands it does know. If the helper is refused access to
        /// the packages of other users, the current user is listed instead and a message says so.
        /// </summary>
        /// <param name="allUsers">List the packages of all users.</param>
        /// <param name="includeComponents">Also list framework, resource and optional packages.</param>
        /// <param name="runHelper">Runs the helper with the given arguments. Never called for a missing helper.</param>
        public static StoreAppScanResult Scan(bool allUsers, bool includeComponents, Func<string, FactoryTools.HelperRunResult> runHelper)
        {
            var result = new StoreAppScanResult();

            var suffix = includeComponents ? " --components" : "";
            string[] commands = allUsers
                ? ["query --scope all" + suffix, "query" + suffix, "/query"]
                : ["query" + suffix, "/query"];
            var restrictedToCurrentUser = false;
            FactoryTools.HelperRunResult run = null;

            foreach (var command in commands)
            {
                run = runHelper(command);

                var isProtocol = StoreAppProtocol.IsProtocolOutput(run.Output);
                if (run.Started && run.Finished && !isProtocol && run.ExitCode == BadArgumentsExitCode)
                    continue; // The helper does not know this command

                if (run.Started && run.Finished && isProtocol && run.ExitCode != 0 && command.StartsWith("query --scope all", StringComparison.Ordinal))
                {
                    var error = StoreAppProtocol.Read(run.Output).Error;
                    if (error?.Kind == "AccessDenied")
                    {
                        restrictedToCurrentUser = true;
                        Trace.TraceWarning("Store app helper was denied access to the packages of other users");
                        continue;
                    }
                }

                break;
            }

            if (restrictedToCurrentUser && run.Started && run.Finished && run.ExitCode == 0)
                result.Messages.Add(Localisation.StoreApps_ScanCurrentUserOnly);

            if (restrictedToCurrentUser)
                result.Incomplete = "the helper was denied access to the packages of other users";

            if (!run.Started)
            {
                result.Incomplete = "the helper could not be started";
                return result;
            }

            if (!run.Finished)
            {
                result.Incomplete = "the helper timed out";
                Trace.TraceWarning("Store app helper timed out");
                result.Messages.Add(Localisation.StoreApps_ScanTimedOut);
                return result;
            }

            if (StoreAppProtocol.IsProtocolOutput(run.Output))
            {
                var output = StoreAppProtocol.Read(run.Output);
                result.Packages.AddRange(output.Packages);
                if (output.SkippedLines > 0)
                    Trace.TraceWarning($"Store app helper wrote {output.SkippedLines} lines that were not understood");

                if (run.ExitCode != 0)
                {
                    result.Messages.Add(DescribeFailure(output.Error, run.ExitCode));
                    result.Incomplete = "the helper failed with exit code " + run.ExitCode.ToString(CultureInfo.InvariantCulture);
                }
            }
            else if (run.ExitCode == 0)
            {
                result.Packages.AddRange(FactoryTools.ExtractAppDataSetsFromHelperOutput(run.Output ?? "")
                    .Select(data => LegacyAppFormat.Parse(data)).Where(p => p != null));
            }
            else
            {
                result.Messages.Add(DescribeFailure(null, run.ExitCode));
                result.Incomplete = "the helper failed with exit code " + run.ExitCode.ToString(CultureInfo.InvariantCulture);
            }

            foreach (var message in result.Messages)
                Trace.TraceWarning(message);

            return result;
        }

        private static string DescribeFailure(ProtocolError error, int exitCode)
        {
            var detail = error == null
                ? StoreAppProtocol.FormatHResult(exitCode)
                : string.IsNullOrWhiteSpace(error.Text) ? error.HResult : $"{error.HResult} {error.Text}";
            return string.Format(CultureInfo.CurrentCulture, Localisation.StoreApps_ScanFailed, detail);
        }
    }
}
