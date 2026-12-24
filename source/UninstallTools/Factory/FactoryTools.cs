/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Klocman.Extensions;

namespace UninstallTools.Factory
{
    internal static class FactoryTools
    {
        /// <summary>
        /// Longest time a helper program may run before it is killed and its result discarded.
        /// </summary>
        internal static readonly TimeSpan DefaultHelperTimeout = TimeSpan.FromMinutes(3);

        /// <summary>
        /// Warning: only use with helpers that output unicode and use 0 as success return code.
        /// </summary>
        internal static string StartHelperAndReadOutput(string filename, string args)
        {
            return StartHelperAndReadOutput(filename, args, DefaultHelperTimeout);
        }

        /// <summary>
        /// Warning: only use with helpers that output unicode and use 0 as success return code.
        /// Returns null if the helper fails or does not finish within the timeout. A helper that
        /// times out is killed together with its child processes.
        /// </summary>
        internal static string StartHelperAndReadOutput(string filename, string args, TimeSpan timeout)
        {
            var result = RunHelper(filename, args, timeout);
            return result.Finished && result.ExitCode == 0 ? result.Output : null;
        }

        internal sealed record HelperRunResult(bool Started, bool Finished, int ExitCode, string Output);

        /// <summary>
        /// Run a helper that outputs unicode and return its exit code together with the output, also when the exit
        /// code is not 0. A helper that does not finish within the timeout is killed together with its child
        /// processes, and the result has Finished set to false.
        /// </summary>
        internal static HelperRunResult RunHelper(string filename, string args, TimeSpan timeout)
        {
            return RunHelper(filename, args, timeout, Encoding.Unicode);
        }

        /// <summary>
        /// Run a program that writes text in the given encoding and return its output. The program is stopped
        /// together with its child processes if it does not finish within the timeout. A timeout is passed to
        /// the error reporter, because the list of the packages of that source is missing from the scan then.
        /// With a <paramref name="source"/> the timeout is also recorded as a failure of that source.
        /// </summary>
        /// <returns>The output, also if the exit code is not 0. Null if the program did not start or did not finish.</returns>
        internal static string ReadOutputOrReportTimeout(string filename, string args, TimeSpan timeout, Encoding encoding, string source = null)
        {
            var result = RunHelper(filename, args, timeout, encoding);
            if (result.Started && !result.Finished)
            {
                var message = TimeoutMessage(Path.GetFileName(filename), timeout);
                UninstallToolsGlobalConfig.ReportError(new TimeoutException(message));
                if (source != null)
                    ApplicationUninstallerFactory.ReportSourceFailure(source, message);
            }
            return result.Finished ? result.Output : null;
        }

        private static string TimeoutMessage(string command, TimeSpan timeout) =>
            $"{command} did not finish within {timeout.TotalSeconds:0} seconds and was stopped.";

        /// <summary>
        /// Why the result of a package manager command cannot be used as the list of that source, or null if it can.
        /// </summary>
        /// <param name="command">Name of the command for the message.</param>
        /// <param name="allowEmptyOutput">False if the command always writes text when it works.</param>
        /// <param name="acceptedExitCodes">Exit codes of a command that worked. Only 0 if none is given.</param>
        internal static string CommandProblem(string command, HelperRunResult result, TimeSpan timeout, bool allowEmptyOutput,
            params int[] acceptedExitCodes)
        {
            if (!result.Started)
                return $"{command} could not be started.";
            if (!result.Finished)
                return TimeoutMessage(command, timeout);
            if (acceptedExitCodes.Length == 0 ? result.ExitCode != 0 : !acceptedExitCodes.Contains(result.ExitCode))
                return $"{command} failed with exit code {result.ExitCode}.";
            if (!allowEmptyOutput && string.IsNullOrWhiteSpace(result.Output))
                return $"{command} returned no output.";
            return null;
        }

        /// <summary>
        /// Return the output of a package manager command that the list of a source depends on. A command that did
        /// not start, did not finish, failed or returned nothing is recorded as a failure of the source, because its
        /// packages are missing from the scan then. A timeout also goes to the error reporter.
        /// </summary>
        /// <returns>The output, or null after a failure was recorded.</returns>
        internal static string ReadRequiredOutput(string source, string command, HelperRunResult result, TimeSpan timeout,
            bool allowEmptyOutput, params int[] acceptedExitCodes)
        {
            var problem = CommandProblem(command, result, timeout, allowEmptyOutput, acceptedExitCodes);
            if (problem == null)
                return result.Output ?? string.Empty;

            if (result.Started && !result.Finished)
                UninstallToolsGlobalConfig.ReportError(new TimeoutException(problem));
            ApplicationUninstallerFactory.ReportSourceFailure(source, problem);
            return null;
        }

        internal static HelperRunResult RunHelper(string filename, string args, TimeSpan timeout, Encoding encoding)
        {
            var notStarted = new HelperRunResult(false, false, -1, null);
            if (!File.Exists(filename)) return notStarted;

            using (var process = Process.Start(new ProcessStartInfo(filename, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = false,
                CreateNoWindow = true,
                StandardOutputEncoding = encoding
            }))
            {
                if (process == null) return notStarted;

                try
                {
                    var sw = Stopwatch.StartNew();
                    var outputTask = process.StandardOutput.ReadToEndAsync();

                    var finished = process.WaitForExit((int)timeout.TotalMilliseconds);
                    if (finished)
                    {
                        // The pipe stays open if the helper left a child process running
                        var remaining = timeout - sw.Elapsed;
                        finished = outputTask.Wait(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
                    }

                    if (!finished)
                    {
                        Trace.TraceWarning($"Helper {filename} {args} did not finish within {timeout.TotalSeconds:0}s and was stopped. Its results are skipped.");
                        KillHelper(process);
                        return new HelperRunResult(true, false, -1, null);
                    }

                    Trace.WriteLine($"[Performance] Running command {filename} {args} took {sw.ElapsedMilliseconds}ms");
                    return new HelperRunResult(true, true, process.ExitCode, outputTask.Result);
                }
                catch (Win32Exception ex)
                {
                    UninstallToolsGlobalConfig.ReportError(ex);
                    return notStarted;
                }
            }
        }

        private static void KillHelper(Process process)
        {
            try
            {
                process.Kill(true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                // Already exited or access denied, nothing left to do
                Trace.WriteLine("Failed to kill helper process: " + ex.Message);
            }
        }

        internal static IEnumerable<Dictionary<string, string>> ExtractAppDataSetsFromHelperOutput(string helperOutput)
        {
            ICollection<string> allParts = helperOutput.SplitNewlines(StringSplitOptions.None);
            while (allParts.Count > 0)
            {
                var singleAppParts = allParts.TakeWhile(x => !String.IsNullOrEmpty(x)).ToList();
                allParts = allParts.Skip(singleAppParts.Count + 1).ToList();

                if (!singleAppParts.Any())
                    continue;

                yield return singleAppParts.Where(x => x.Contains(':')).ToDictionary(
                    x => x.Substring(0, x.IndexOf(":", StringComparison.Ordinal)).Trim(),
                    x => x.Substring(x.IndexOf(":", StringComparison.Ordinal) + 1).Trim());
            }
        }

        internal static bool CheckIsValid(ApplicationUninstallerEntry target, IEnumerable<Guid> msiProducts)
        {
            if (string.IsNullOrEmpty(target.UninstallerFullFilename))
                return false;

            bool isPathRooted;
            try
            {
                isPathRooted = Path.IsPathRooted(target.UninstallerFullFilename);
            }
            catch (ArgumentException)
            {
                isPathRooted = false;
            }

            if (isPathRooted && File.Exists(target.UninstallerFullFilename))
                return true;

            if (target.UninstallerKind == UninstallerType.Msiexec)
                return msiProducts.Contains(target.BundleProviderKey);

            return !isPathRooted;
        }
    }
}