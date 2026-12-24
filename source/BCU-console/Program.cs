/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using Klocman.Extensions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Lists;
using UninstallTools.Uninstaller;

namespace BCU_console
{
    internal static class Program
    {
        private const string HelpText = @"BCU-console [help | /?] - Show help (this screen)

BCU-console --version - Show the program version.

BCU-console uninstall [drive:][path]filename [/Q] [/U] [/V] [/N] [/J=<Level>] - Uninstall applications.
 [drive:][path]	– Specifies drive and directory of the uninstall list.
 filename       – Specifies filename of the .bcul uninstall list that contains information about
                  what applications to uninstall.

BCU-console export [drive:][path]filename [/Q] [/U] [/V] [/F=<Format>] - Export installed application data to a file.
 [drive:][path]	– Specifies drive and directory to where the export should be saved.
 filename       – Specifies filename of the file to save the exported application information to
                  (xml by default, json when /F=json is passed).

BCU-console list [/Q] [/U] [/V] [/F=<Format>] - Display a list of installed applications.

Switches:
 /Q             - Use quiet uninstallers wherever possible (by default only use loud). In ""list"" and
                  ""export"" it hides scan progress. ""--prefer-quiet"" is also accepted.
 /U             - Unattended mode (do not ask user for confirmation). WARNING: ONLY USE AFTER
                  THOROUGH TESTING. UNINSTALL LISTS SHOULD BE AS SPECIFIC AS POSSIBLE TO AVOID
                  FALSE POSITIVES. THERE ARE NO WARRANTIES, USE WITH CAUTION. ""--unattended"" is
                  also accepted. Without /U the program asks for confirmation and refuses to run
                  when standard input is redirected.
 /J=<Level>     - Attempt to clean up leftover ""junk"" (Registry entries and files/folders) after
                  uninstall. If no level is passed then defaults to ""VeryGood"". ***WARNING***: USE
                  EXTREME CAUTION WHEN CHOOSING ANY LEVEL BELOW VeryGood. THERE ARE NO WARRANTIES.
                  Valid levels (not case sensitive, numbers are rejected) are: VeryGood, Good,
                  Questionable, Bad, Unknown. ""--junk"" is also accepted.
 /V             - Verbose logging mode (show more information about what is currently happening).
                  ""--verbose"" is also accepted.
 /N             - Dry run (preview) mode. Runs the uninstall task in simulation mode to show which
                  applications would be uninstalled and, when combined with /J, which junk items
                  would be removed, without uninstalling or deleting anything. ""--dry-run"" is
                  also accepted.
 --quiet        - No banner and no progress messages. Results, warnings and errors are still
                  written. (Not the same as /Q.)
 /F=<Format>    - Output format, valid formats are ""json"" and ""xml"" (the default is a plaintext
                  table for list and an xml file for export). ""--format=<Format>"" is also accepted.
                  With ""json"" the result of every command, including uninstall, dry runs and
                  errors, is one JSON document on standard output.

Output:
 Results are written to standard output. Progress, warnings and errors are written to standard
 error. Redirected output is UTF-8 without a byte order mark.

Administrator rights:
 help, --version, list, export and ""uninstall"" with /N work without elevation. Without
 elevation some applications and details cannot be read, so the list can be incomplete (a note is
 printed and the JSON field ""Elevated"" is false). ""uninstall"" (without /N) and junk removal need
 an elevated prompt. Ctrl+C cancels: waiting uninstallers are skipped, running ones finish.

Exit codes:
 0	- The operation completed successfully.
 2	- Some of the selected uninstallers or junk items failed.
 3	- All of the selected uninstallers failed.
 13	- Unexpected error.
 87	- Invalid command, option, option value or file (code 1 of earlier versions).
 740	- The command needs administrator rights and the program was not started elevated.
 1168	- No installed application matched the uninstall list.
 1223	- The operation was canceled by the user (answering no, or Ctrl+C).";

        private static void ShowHelp(TextWriter writer) => writer.WriteLine(HelpText);

        /// <summary>
        /// Holds the console window open after printing help, but only when doing so is both safe and useful:
        /// skipped when input is redirected (a pipe, file, Task Scheduler or CI - where ReadKey would throw),
        /// and only used when this process owns its console (a double-click) so it isn't shown to shell users.
        /// </summary>
        private static void WaitForKeyIfStandalone()
        {
            if (Console.IsInputRedirected || !LaunchedStandalone())
                return;

            Console.WriteLine();
            Console.WriteLine(@"Press any key to exit...");
            Console.ReadKey(true);
        }

        private static bool LaunchedStandalone()
        {
            // When double-clicked the process gets its own console, so it is the only one attached (count 1).
            // When launched from a shell the console is shared, so more than one process is attached.
            try
            {
                var processIds = new uint[2];
                var count = GetConsoleProcessList(processIds, (uint)processIds.Length);
                // count 0 means the call failed (e.g. no console); don't pause in that case.
                return count == 1;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetConsoleProcessList(uint[] lpdwProcessList, uint dwProcessCount);

        private static TextWriter _data;
        private static CliArguments _args;

        /// <summary>The format named on the command line, valid or not, so that errors use it too.</summary>
        private static OutputFormat _format;
        private static bool _isElevated;

        private static volatile bool _cancelRequested;
        private static volatile BulkUninstallTask _activeTask;
        private static volatile bool _scanning;
        private static volatile bool _prompting;

        private static bool IsElevated()
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            _args = ArgumentParser.Parse(args);
            _format = ArgumentParser.PeekFormat(args);
            _isElevated = IsElevated();
            var action = CommandLine.Decide(_args, args.Length == 0, _isElevated);

            try
            {
                Console.OutputEncoding = ConsoleEncoding.Choose(Console.IsOutputRedirected,
                    Console.IsErrorRedirected, _format != OutputFormat.None);
            }
            catch (SystemException) { }

            // Setting the encoding replaces the console writers, so the reporter takes standard error afterwards.
            // Library errors must never open a dialog: they go to standard error instead.
            UninstallToolsGlobalConfig.ErrorReporter = new TextWriterErrorReporter(Console.Error, _args.Verbose);

            // Standard output carries results only. Everything written with Console.WriteLine is
            // progress and goes to standard error, or nowhere with --quiet.
            _data = Console.Out;
            Console.SetOut(_args.Quiet ? TextWriter.Null : Console.Error);

            Console.CancelKeyPress += OnCancelKeyPress;

            var info = Assembly.GetExecutingAssembly();
            if (action == StartupAction.ShowVersion)
            {
                _data.WriteLine(info.GetName().Version);
                return ExitCodes.Success;
            }

            Console.WriteLine(info.FullName);
            Console.WriteLine();

            if (action == StartupAction.ShowHelp)
            {
                ShowHelp(_data);
                WaitForKeyIfStandalone();
                return ExitCodes.Success;
            }

            if (action == StartupAction.NotElevated)
            {
                return Fail(args[0].ToLowerInvariant(), ExitCodes.NotElevated,
                    "This command needs administrator rights. Start BCU-console from an elevated prompt. " +
                    "Without elevation help, --version, list, export and \"uninstall /N\" (dry run) are available.");
            }

            if (action == StartupAction.UnknownCommand)
                return Fail(args[0], ExitCodes.InvalidSyntax,
                    $"Invalid command \"{args[0]}\". Valid commands are list, export, uninstall and help.");

            if (!_args.IsValid)
                return Fail(_args.Command, ExitCodes.InvalidSyntax, "Invalid command syntax. " + _args.Error);

            try
            {
                switch (_args.Command)
                {
                    case "uninstall":
                        return ProcessUninstallCommand(_args);
                    case "list":
                        return ProcessListCommand(_args);
                    default:
                        return ProcessExportCommand(_args);
                }
            }
            catch (Exception ex)
            {
                return Fail(_args.Command, ExitCodes.UnexpectedError,
                    "Encountered an unexpected error: " + (_args.Verbose ? ex.ToString() : ex.Message));
            }
        }

        /// <summary>
        ///     Report an error: text on standard error and, with --format=json, a JSON document on standard output.
        /// </summary>
        private static int Fail(string command, int exitCode, string message)
        {
            Console.Error.WriteLine("Error: " + message);
            if (_format == OutputFormat.Json)
                WriteJson(JsonOutput.Fill(new StatusEnvelope(), command, exitCode, _isElevated, message));
            return exitCode;
        }

        private static void WriteJson(Envelope envelope) => _data.WriteLine(JsonOutput.Serialize(envelope));

        private static void OnCancelKeyPress(object sender, ConsoleCancelEventArgs e)
        {
            // Keep the process alive, so that a running uninstaller is not left half way through
            e.Cancel = true;

            if (_cancelRequested)
            {
                Console.Error.WriteLine("Second cancel request: exiting now.");
                Environment.Exit(ExitCodes.Cancelled);
            }
            _cancelRequested = true;

            var task = _activeTask;
            if (task != null)
            {
                task.Aborted = true;
                Console.Error.WriteLine();
                Console.Error.WriteLine("Cancelling: waiting uninstallers are skipped, running ones are allowed to finish. Press Ctrl+C again to exit immediately.");
            }
            else if (_scanning || _prompting)
            {
                // Nothing is changed while scanning or waiting for an answer, it is safe to stop at any point
                Console.Error.WriteLine("Cancelled.");
                if (_format == OutputFormat.Json)
                    WriteJson(JsonOutput.Fill(new StatusEnvelope(), _args.Command, ExitCodes.Cancelled, _isElevated, "Cancelled by the user."));
                Environment.Exit(ExitCodes.Cancelled);
            }
        }

        private static int ProcessListCommand(CliArguments args)
        {
            var apps = QueryApps(args);

            if (args.Format == OutputFormat.Json)
            {
                WriteJson(JsonOutput.Fill(new ListEnvelope
                {
                    Count = apps.Count,
                    Applications = ApplicationEntrySerializer.ToJsonModel(apps)
                }, "list", ExitCodes.Success, _isElevated));
                return ExitCodes.Success;
            }

            if (args.Format == OutputFormat.Xml)
            {
                _data.WriteLine(ApplicationEntrySerializer.SerializeApplicationEntriesToXml(apps));
                return ExitCodes.Success;
            }

            var serializer = new ApplicationEntrySerializer(apps);

            _data.WriteLine($@"{"Display Name",-40}  {"Version",-20}  {"Source",-40}");
            _data.WriteLine(new string('-', 102));

            foreach (var entry in serializer.Items)
            {
                var displayName = entry.DisplayNameTrimmed;
                if (displayName.Length > 40)
                {
                    displayName = displayName.Substring(0, 40);
                }

                var version = entry.DisplayVersion ?? string.Empty;
                if (version.Length > 20)
                {
                    version = version.Substring(0, 20);
                }

                var source = entry.AboutUrl ?? string.Empty;
                if (source.Length > 40)
                {
                    source = source.Substring(0, 40);
                }

                _data.WriteLine($@"{displayName,-40}  {version,-20}  {source,-40}");
            }
            return ExitCodes.Success;
        }

        private static int ProcessExportCommand(CliArguments args)
        {
            if (args.Positionals.Count != 1)
                return Fail("export", ExitCodes.InvalidSyntax, "Invalid command syntax. Missing export filename or invalid arguments");

            var file = args.Positionals[0];
            Console.WriteLine($@"Starting export to {file}");
            var apps = QueryApps(args);

            Console.WriteLine(@"Exporting data...");
            var isJson = args.Format == OutputFormat.Json;
            if (isJson)
                ApplicationEntrySerializer.SerializeApplicationEntriesToJson(file, apps);
            else
                ApplicationEntrySerializer.SerializeApplicationEntries(file, apps);

            if (isJson)
                WriteJson(JsonOutput.Fill(new ExportEnvelope { File = Path.GetFullPath(file), FileFormat = "json", Count = apps.Count },
                    "export", ExitCodes.Success, _isElevated));
            else
                _data.WriteLine($@"Exported {apps.Count} applications to {file}");
            return ExitCodes.Success;
        }

        private static int ProcessUninstallCommand(CliArguments args)
        {
            if (args.Positionals.Count != 1)
                return Fail("uninstall", ExitCodes.InvalidSyntax, "Invalid command syntax. Missing path argument");

            var path = args.Positionals[0];
            if (!File.Exists(path))
                return Fail("uninstall", ExitCodes.InvalidSyntax, "Invalid command syntax. Invalid path or missing list file");

            UninstallList list;
            try
            {
                list = UninstallList.ReadFromFile(path);
                if (list == null || list.Filters.Count == 0)
                    throw new IOException("List is empty");
            }
            catch (SystemException ex)
            {
                return Fail("uninstall", ExitCodes.InvalidSyntax,
                    $"Invalid command syntax. Invalid or damaged uninstall list file - \"{path}\" - {ex.Message}");
            }

            if (!args.Unattended && !args.DryRun && Console.IsInputRedirected)
                return Fail("uninstall", ExitCodes.InvalidSyntax,
                    "A confirmation is required but standard input is redirected. Use /U for unattended runs or /N for a dry run.");

            if (args.Unattended && !args.DryRun)
                Console.WriteLine(@"WARNING: Running in unattended mode. To abort press Ctrl+C or close the window.");

            return RunUninstall(args, list);
        }

        private static bool Confirm()
        {
            Console.Error.WriteLine(@"Do you want to continue? [Y]es/[N]o");
            _prompting = true;
            try
            {
                return Console.ReadKey(true).Key == ConsoleKey.Y;
            }
            finally
            {
                _prompting = false;
            }
        }

        private static int RunUninstall(CliArguments args, UninstallList list)
        {
            var isDryRun = args.DryRun;
            var report = JsonOutput.Fill(new UninstallEnvelope { DryRun = isDryRun }, "uninstall", ExitCodes.Success, _isElevated);

            if (isDryRun)
                Console.WriteLine(@"DRY RUN: Nothing will be uninstalled and no files or registry entries will be deleted.");

            Console.WriteLine(@"Starting bulk uninstall...");
            var apps = QueryApps(args);
            if (_cancelRequested)
                return Finish(report, ExitCodes.Cancelled);

            apps = apps.Where(a => list.TestEntry(a) == true).OrderBy(x => x.DisplayName).ToList();

            if (apps.Count == 0)
            {
                Console.WriteLine(@"No applications matched the supplied uninstall list.");
                return Finish(report, ExitCodes.NoMatch, "No applications matched the supplied uninstall list.");
            }

            report.Matched = apps.Select(a => new MatchedApplication
            {
                DisplayName = a.DisplayName,
                DisplayVersion = a.DisplayVersion,
                Publisher = a.Publisher,
                RegistryKeyName = a.RegistryKeyName,
                UninstallerKind = a.UninstallerKind.ToString(),
                Command = args.PreferQuietUninstallers && a.QuietUninstallPossible ? a.QuietUninstallString : a.UninstallString
            }).ToList();

            Console.WriteLine(@"{0} application(s) were matched by the list: {1}", apps.Count,
                          string.Join("; ", apps.Select(x => x.DisplayName)));

            if (!isDryRun)
                Console.WriteLine(@"These applications will now be uninstalled PERMANENTLY.");

            if (!args.Unattended && !isDryRun && !Confirm())
            {
                Console.WriteLine(@"Operation cancelled by the user.");
                return Finish(report, ExitCodes.Cancelled);
            }

            Console.WriteLine(@"Setting-up for the uninstall task...");
            var targets = apps.Select(a => new BulkUninstallEntry(a, a.QuietUninstallPossible, UninstallStatus.Waiting))
                .ToList();
            var task = UninstallManager.CreateBulkUninstallTask(targets,
                new BulkUninstallConfiguration(false, args.PreferQuietUninstallers, isDryRun, true, true));

            using var done = new ManualResetEventSlim(false);
            var progressLock = new object();
            task.OnStatusChanged += (sender, e) =>
            {
                lock (progressLock)
                {
                    var running = task.AllUninstallersList.Count(x => x.IsRunning);
                    var waiting = task.AllUninstallersList.Count(x => x.CurrentStatus == UninstallStatus.Waiting);
                    var finished = task.AllUninstallersList.Count(x => x.Finished);
                    var errors = task.AllUninstallersList.Count(x => x.CurrentStatus == UninstallStatus.Failed ||
                        x.CurrentStatus == UninstallStatus.Invalid);
                    WriteProgressLine(string.Format("Running: {0}, Waiting: {1}, Finished: {2}, Failed: {3}",
                        running, waiting, finished, errors));

                    if (task.Finished)
                    {
                        Console.WriteLine();
                        Console.WriteLine(@"Uninstall task Finished.");
                        done.Set();
                    }
                }
            };

            _activeTask = task;
            task.Start();
            done.Wait();
            _activeTask = null;

            report.Results = task.AllUninstallersList.Select(x => new UninstallResult
            {
                DisplayName = x.UninstallerEntry.DisplayName,
                Status = x.CurrentStatus.ToString(),
                Error = x.CurrentError?.Message
            }).ToList();

            if (_cancelRequested)
                return Finish(report, ExitCodes.Cancelled);

            var junkFailures = 0;
            if (args.JunkLevel is { } junkLevel)
            {
                var cancelledDuringJunk = RunJunkCleanup(args, report, apps, junkLevel, out junkFailures);
                if (cancelledDuringJunk)
                    return Finish(report, ExitCodes.Cancelled);
            }

            var statuses = task.AllUninstallersList.Select(x => x.CurrentStatus).ToList();
            return Finish(report, ExitCodes.ForUninstall(statuses, false, junkFailures));
        }

        /// <returns>True if the user cancelled.</returns>
        private static bool RunJunkCleanup(CliArguments args, UninstallEnvelope report,
            IList<ApplicationUninstallerEntry> apps, ConfidenceLevel junkLevel, out int failures)
        {
            failures = 0;
            var isDryRun = args.DryRun;
            report.Junk = new JunkReport { Level = junkLevel.ToString() };

            Console.WriteLine($"Starting junk cleanup with a minimum confidence level of {junkLevel}");
            if (isDryRun)
                Console.WriteLine(@"Note: The applications are still installed, so results may differ from the actual cleanup performed after they are uninstalled.");

            var remainingJunk = JunkManager.FindJunk(apps, apps, _ => { })
                .Where(j => j.Confidence.GetConfidence() >= junkLevel)
                .ToList();

            if (!remainingJunk.Any())
            {
                Console.WriteLine($"No remaining junk found for any target applications.");
                return false;
            }

            Console.WriteLine(isDryRun
                ? "The following junk items would be permanently deleted:"
                : "The following junk items will be permanently deleted:");
            foreach (var junk in remainingJunk)
                Console.WriteLine(junk);

            if (!args.Unattended && !isDryRun && !Confirm())
            {
                Console.WriteLine(@"Operation cancelled by the user.");
                return true;
            }

            foreach (var junk in remainingJunk)
            {
                if (_cancelRequested)
                    return true;

                var item = new JunkItemReport
                {
                    Application = junk.Application?.DisplayName,
                    Item = junk.GetDisplayName(),
                    Type = junk.GetType().Name,
                    Confidence = junk.Confidence.GetConfidence().ToString(),
                    Status = isDryRun ? JunkStatus.WouldDelete : JunkStatus.Deleted
                };

                if (!isDryRun)
                {
                    try
                    {
                        junk.Delete();
                    }
                    catch (Exception ex)
                    {
                        item.Status = JunkStatus.Failed;
                        item.Error = ex.Message;
                        failures++;
                    }
                }
                report.Junk.Items.Add(item);
            }

            return false;
        }

        /// <summary>Print the final result in the selected format and return the exit code.</summary>
        private static int Finish(UninstallEnvelope report, int exitCode, string error = null)
        {
            JsonOutput.Fill(report, "uninstall", exitCode, _isElevated, error);
            report.Cancelled = exitCode == ExitCodes.Cancelled;

            if (_args.Format == OutputFormat.Json)
            {
                WriteJson(report);
            }
            else
            {
                foreach (var line in TextReport.Uninstall(report))
                    _data.WriteLine(line);
                if (exitCode != ExitCodes.Success && error != null)
                    Console.Error.WriteLine("Error: " + error);
            }
            return exitCode;
        }

        private static void WriteProgressLine(string text)
        {
            if (_args.Quiet)
                return;

            if (Console.IsErrorRedirected)
            {
                Console.Error.WriteLine(text);
                return;
            }

            // Rewrite the status line in place
            int width;
            try { width = Console.WindowWidth - 1; }
            catch (IOException) { width = text.Length; }
            Console.Error.Write("\r" + text.PadRight(Math.Max(text.Length, width)));
        }

        private static IList<ApplicationUninstallerEntry> QueryApps(CliArguments args)
        {
            ConfigureUninstallTools();

            Console.WriteLine(@"Looking for applications...");
            string previousMain = null;

            _scanning = true;
            try
            {
                IList<ApplicationUninstallerEntry> result;
                if (args.PreferQuietUninstallers || args.Unattended)
                {
                    result = ApplicationUninstallerFactory.GetUninstallerEntries(_ => { });
                }
                else
                {
                    result = ApplicationUninstallerFactory.GetUninstallerEntries(report =>
                                {
                                    if (previousMain != report.Message)
                                    {
                                        previousMain = report.Message;
                                        Console.WriteLine(report.Message);
                                    }
                                    if (args.Verbose)
                                    {
                                        if (!string.IsNullOrEmpty(report.Inner?.Message))
                                        {
                                            Console.Write("-> ");
                                            Console.WriteLine(report.Inner.Message);
                                        }
                                    }
                                });
                }

                Console.WriteLine("Found {0} applications.", result.Count);
                if (!_isElevated)
                    Console.WriteLine(@"Note: not running elevated. Some applications and details may be missing from this scan.");
                return result;
            }
            finally
            {
                _scanning = false;
            }
        }

        private static void ConfigureUninstallTools()
        {
            UninstallToolsGlobalConfig.ScanWinUpdates = false;
            UninstallToolsGlobalConfig.QuietAutomatizationKillStuck = true;
            UninstallToolsGlobalConfig.QuietAutomatization = true;
            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = true;
            UninstallToolsGlobalConfig.AutoDetectCustomProgramFiles = true;
            UninstallToolsGlobalConfig.EnableAppInfoCache = false;
        }
    }
}
