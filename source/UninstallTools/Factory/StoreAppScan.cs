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
    }

    internal static class StoreAppScan
    {
        private const int BadArgumentsExitCode = 160;

        /// <summary>
        /// Ask the helper for packages. The new JSON command is tried first, the original line based command is
        /// used if the helper does not know it.
        /// </summary>
        /// <param name="runHelper">Runs the helper with the given arguments. Never called for a missing helper.</param>
        public static StoreAppScanResult Scan(Func<string, FactoryTools.HelperRunResult> runHelper)
        {
            var result = new StoreAppScanResult();

            var run = runHelper("query");
            if (run.Started && run.Finished && run.ExitCode == BadArgumentsExitCode && !StoreAppProtocol.IsProtocolOutput(run.Output))
                run = runHelper("/query");

            if (!run.Started)
                return result;

            if (!run.Finished)
            {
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
                    result.Messages.Add(DescribeFailure(output.Error, run.ExitCode));
            }
            else if (run.ExitCode == 0)
            {
                result.Packages.AddRange(FactoryTools.ExtractAppDataSetsFromHelperOutput(run.Output ?? "")
                    .Select(data => LegacyAppFormat.Parse(data)).Where(p => p != null));
            }
            else
            {
                result.Messages.Add(DescribeFailure(null, run.ExitCode));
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
