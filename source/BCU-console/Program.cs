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
        private const string HelpText = @"BCU-console [help | /? | --help | -h] - Show help (this screen)

BCU-console --version - Show the program version.

BCU-console uninstall [drive:][path]filename [/Q] [/U] [/V] [/N] [/J=<Level>] - Uninstall applications.
 [drive:][path]	– Specifies drive and directory of the uninstall list.
 filename       – Specifies filename of the .bcul uninstall list that contains information about
                  what applications to uninstall.

BCU-console uninstall <selection options> [/Q] [/U] [/V] [/N] [/J=<Level>] [--all] [--exact] - Uninstall
 the applications that the selection options match (see below) instead of a list file. A selection
 that matches nothing exits with 1168. A selection that matches more than one application changes
 nothing and exits with 4, unless --all is given. Use /N first to see exactly what would run.

BCU-console junk scan <what> [--level=<Level>] - List leftover files and registry entries (""junk"")
 with the confidence of each item. Reads only and deletes nothing. When a source of installed
 applications failed the items are still listed, for review, and the exit code is 6. <what> is a selection of installed
 applications (selection options, see below), a .bcul list file, ""--app-name <name> [--app-publisher
 <text>] [--app-location <path>]"" for an application that is not installed, or ""--orphans"". Without
 --level every item is listed. Items for a named application are for review only: removing them is
 done with the BCU window (GUI), not with ""junk remove"".
BCU-console junk pending - List the file operations that Windows runs at the next restart (the list of every
 program, not only of BCU). Reads only.
BCU-console junk pending --remove (<path> | --all) [--elevate] - Cancel entries of that list. Only entries of the kind
 delete are removed, and every other entry stays. <path> cancels the deletes of that file or folder and of
 everything below it. --all cancels the deletes that BCU queued. Needs administrator rights.
BCU-console junk remove --orphans --level=<Level> (--yes | --dry-run) [--restart-delete] - Delete the leftover folders in
 the program folders that no installed application owns (needs --level=Good or VeryGood; without
 --level a scan lists Good and above). Nothing is deleted without --yes. There is no default level.
 Registry items are exported to a backup folder first (--backup-dir <dir>, or --no-backup), files go
 to the Recycle Bin. An item that cannot be backed up is kept. System folders and drive roots are never
 deleted. A file or folder that does not fit into the Recycle Bin of its drive (or whose drive has no
 bin) is not deleted and is reported as Failed.
 ""--orphans"" is the only thing ""junk remove"" accepts. --app-name, --app-publisher, --app-location,
 --name, --publisher, --regex, --guid, --key, --source, --installed-after, --installed-before, --exact,
 --sources and a list file are refused with exit code 87: a leftover that is found by name can still
 belong to a program that is in use, and no check can know every live program.
 The other way leftovers are removed is ""uninstall ... /J=<Level>"", and only for an application whose
 uninstall is verified: its status is Completed, its uninstall key no longer exists, its MSI product
 is no longer installed, and its install folder no longer holds its uninstaller or main executable.
 An application that fails one of these stays in the list of installed applications and its leftovers
 are not offered.
 An item is reported as Protected and is never deleted when any of these is true:
  - A file or folder is not below Program Files, Program Files (x86), ProgramData, %APPDATA% or
    %LOCALAPPDATA%, or is one of these folders. This covers drive roots, Windows, and every folder of a
    user profile outside AppData (Desktop, Documents, Downloads, OneDrive, .ssh, .aws and so on).
  - It is a folder that many applications share (Temp, Programs, Packages, Common Files), a profile
    folder of a browser, or a folder of Windows or of a shared Microsoft component (""Windows..."",
    ""Microsoft..."", dotnet, NuGet, MSBuild, Reference Assemblies, ModifiableWindowsApps and similar).
  - It is inside the folder of an installed application, its uninstaller folder or its uninstall key,
    or a scan found it for an application that is installed.
  - A folder, file, key or value name in it could name an installed application, its publisher or its
    install folder. Names are compared without case, spacing, punctuation and version, architecture,
    edition or company words, with the comparison that the leftover scan itself uses, and by their
    first word. For a registry key this includes the names of all its values and of the keys below it,
    and their text data; for a registry value its name and data. A key that is too large to read is kept.
  - It is the data folder of a Store package (%LOCALAPPDATA%\Packages) that is installed, or the
    installed Store packages are not known.
 A registry value that is not text can not be exported, so it is kept (Failed) unless --no-backup is given.

BCU-console export [drive:][path]filename [/Q] [/U] [/V] [/F=<Format>] - Export installed application data to a file.
 [drive:][path]	– Specifies drive and directory to where the export should be saved.
 filename       – Specifies filename of the file to save the exported application information to
                  (xml by default, json when /F=json is passed).

BCU-console list [selection options] [--duplicates] [--fields=<f1,f2>] [--sort=<key[:desc]>] [/Q] [/U] [/V] [/F=<Format>]
 - Display a list of installed applications. With /F=csv the list is comma separated values with a
   header line (the columns of --fields, or name, version, publisher, install date, size in KB and kind).
   The field StartupEntries (JSON and --fields) lists the services, tasks, run keys and browser helpers
   that the scan assigned to each application. The field LastUsedEstimate is an estimate of the last use
   (ISO 8601 in UTC, or null) from the UserAssist list of the current user or the Prefetch folder. It covers
   only programs that the current user started from the Windows shell. It can be wrong or missing.

Helper programs: ScriptHelper.exe, StoreAppHelper.exe, SteamHelper.exe, OculusHelper.exe,
 EpicHelper.exe, WinUpdateHelper.exe, UninstallerAutomatizer.exe, UniversalUninstaller.exe and the WingetHelper folder
 (WingetHelper.exe) must sit beside BCU-console.exe. A missing ScriptHelper.exe, StoreAppHelper.exe,
 SteamHelper.exe or OculusHelper.exe is reported as a failed source (exit code 6 for ""junk scan"",
 ""junk remove"" and the leftover cleanup of ""uninstall"" with /J). Without WinUpdateHelper.exe the
 Windows updates are not listed, and without UninstallerAutomatizer.exe or UniversalUninstaller.exe the
 quiet automation and the removal of a folder do not work.

Selection options (list, uninstall and junk scan; all that are given must match; a value is written
 --name=text or --name text):
 --name <text>            - Display name contains the text, not case sensitive. When no application
                            matches by the name in the list, the DisplayName value of the uninstall
                            key is compared instead.
 --publisher <text>       - Publisher contains the text.
 --exact                  - Name and publisher must equal the text instead of containing it.
 --regex <pattern>        - Display name (the name in the list) matches the regular expression.
 --guid <guid>            - Registry key or bundle provider key equals the GUID (MSI product code).
 --key <name-or-path>     - Registry key name or registry path equals the text.
 --source <kind>          - Kind of uninstaller: Msiexec, InnoSetup, Steam, Nsis, InstallShield,
                            SdbInst, WindowsFeature, WindowsUpdate, StoreApp, SimpleDelete,
                            Chocolatey, Oculus, PowerShell, Squirrel, EpicGames, Unknown.
 --installed-after <date>, --installed-before <date>
                          - Install date (yyyy-MM-dd, inclusive). Applications with no install date
                            never match.
 --folder <path>          - The install folder of the application is this folder (a full path). The folder
                            must be one that belongs to one application: not a drive root, a program folder
                            or a folder of several applications. Used by the right-click menu of a folder.
 --exe <path>             - The program file is inside the install folder of the application (a full
                            path). Only the install folder of one application counts. Used by the
                            right-click menu of a program file. A path that matches nothing exits with
                            1168. A path that matches more than one application exits with 4.
                            --all is not valid with --folder or --exe (exit code 87).
 --all                    - uninstall only: allow a selection of more than one application.
 --include-protected      - uninstall only: also run the uninstallers of protected applications (system
                            components, applications that Windows or another application needs, and entries
                            that their installer marks as protected). The BCU window skips these unless
                            ""Disable protection"" is on, and so does the console unless this option is given.
                            An application with an invalid uninstaller is never run, and neither is the .NET runtime that the console runs on or the installation it runs from, also with this option. Both are listed as
                            Protected or Invalid, with the reason, in the output and count as not completed.

Restart delete (junk remove, uninstall with /J):
 --restart-delete         - Only for an item that could not be deleted because it is in use. After every
                            other check and the confirmation, the file or folder is added to the list
                            that Windows runs at the next restart (MoveFileEx with
                            MOVEFILE_DELAY_UNTIL_REBOOT). The item must be inside the folder of the
                            removed program (for ""--orphans"" the folder itself; for /J only a folder
                            that is trusted as the folder of this application alone), below Program Files
                            or Program Files (x86), and never a root or a system folder. It is refused
                            when a program is installed in that folder again. Files are queued first and
                            the folders last, because Windows deletes only empty folders. The result is
                            ""ScheduledForRestart"", never ""Deleted"", and the exit code is 3010 when
                            nothing failed. The program never restarts the computer.
                            WARNING: At the restart Windows deletes the path for good. It does not use the
                            Recycle Bin and it does not look at what is there then. A file at a queued path is
                            deleted too, also from a program that is installed again. Files at other paths
                            stay. To cancel,
                            run ""junk pending --remove <path>"" or ""junk pending --remove --all"". Every later
                            run of BCU-console prints one line while such deletes wait.

Backup (uninstall with /J, junk remove):
 --backup-dir <dir>       - Folder for the registry backups. Default is a time stamped folder under
                            %LOCALAPPDATA%\BCU-console\junk-backup.
 --no-backup              - Do not back up registry items before deleting them.

List output:
 --fields <list>          - Comma separated fields instead of the default columns (tab separated in
                            text, only those properties in JSON). Names are the JSON property names
                            (DisplayName, DisplayVersion, Publisher, InstallDate, RegistryKeyName, ...)
                            or name, version, size, key, kind. StartupEntries lists the services, tasks,
                            run keys and browser helpers that the scan assigned to the application.
                            LastUsedEstimate is an estimate of the last use (ISO 8601 UTC, or null; a
                            best effort that can be wrong or missing).
 --sort <keys>            - name, version, publisher, installdate, size or kind. Add :desc to reverse,
                            separate several keys with commas.
 --duplicates             - list only: show only the products that are in the list more than once:
                            several installed versions of one program, or two entries of the same
                            version. Two entries are the same product when the name without its version
                            number, the publisher, the architecture (x86, x64, arm64) and the kind (Store
                            app or desktop) are equal. Two Store packages also need the same package
                            family name. A year or an edition in the name is part of the
                            name. The selection options apply first. The entries of a product are listed
                            together, --sort orders them inside the product, and a line that starts with
                            ""=="" (a ""DuplicateGroups"" list in JSON) states what they have in common.

Scan sources (list, export, uninstall):
 --sources <list>         - Scan only the named sources: registry, drives, predefined, steam, store,
                            oculus, epic, features, updates, chocolatey, scoop. ""all"" adds Windows updates
                            to the default set, ""default"" is every source except updates.
                            ""winget"" is not a source of its own: it adds the winget package id, source
                            and newest version to the applications the other sources find. It is off
                            unless named, like ""Scan winget"" in the window, and alone it means the
                            default sources and winget. It needs the network.
 --sources is not valid with ""junk"" or with /J, because the leftover scan needs the complete list of
 installed applications.

Scan options (list, export, uninstall, junk scan; they use the defaults of the BCU window when absent):
 --winget                 - Same as naming ""winget"" in --sources, and also valid with ""junk scan"" and /J.
 --store-components       - Also list framework, resource and optional Store packages (""Scan Store app
                            components""). Packages that other packages need, or that Windows protects, are
                            listed as protected.
 --exclude-dir <path>     - Do not read this folder (and the folders below it) when looking for applications
                            on the drives (""Excluded folders""). Needs a full path. Can be given more than
                            once. Not valid with ""junk remove"" or /J: an application in a folder that is
                            not scanned would look uninstalled, and its files would look like leftovers.
                            With ""junk scan"" the list is for review only.

Switches:
 /Q             - Use quiet uninstallers wherever possible (by default only use loud). In ""list"" and
                  ""export"" it hides scan progress. ""--prefer-quiet"" is also accepted.
                  With /U, or when standard input is redirected, an application that has no quiet
                  uninstaller is not run: its own dialogs would wait for answers that nobody gives. It
                  is listed as ""Will not run, Skipped"" with the reason and counts as not completed
                  (exit code 2 or 3). Run it without /Q to use its own dialogs.
                  /U without /Q still starts the own dialogs of an uninstaller. They can wait without end
                  when nobody can answer them (for example in session 0). Use /Q for unattended runs.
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
 --elevate      - uninstall, ""junk remove"" and ""junk pending --remove"": when the command needs administrator rights and the
                  program has none, start an elevated copy in a new window (Windows asks the user) and
                  return its exit code, instead of exit code 740. Not valid with /F.
 --pause        - Wait for a key before the window closes, when the program owns its window (a double
                  click or the right-click menu).
 --quiet        - No banner and no progress messages. Results, warnings and errors are still
                  written. (Not the same as /Q.)
 /F=<Format>    - Output format, valid formats are ""json"", ""xml"" and ""csv"" (the default is a plaintext
                  table for list and an xml file for export). ""csv"" is valid for list only. ""--format=<Format>"" is also accepted, and the
                  format can be the next argument (""/F json"", ""--format json"").
                  With ""json"" the result of every command, including uninstall, dry runs and
                  errors, is one JSON document on standard output.

Output:
 Results are written to standard output. Progress, warnings and errors are written to standard
 error. Redirected output is UTF-8 without a byte order mark.

Administrator rights:
 help, --version, list, export, ""junk scan"", ""junk remove --orphans --dry-run"" and ""uninstall"" with /N are
 not stopped for missing elevation (no exit code 740). The helper programs request elevation, so without it
 their sources fail: ""junk scan"" and ""junk remove --dry-run"" then exit with 6 and need an elevated prompt for
 a complete result. The other commands print a warning, and ""uninstall"" with /J exits with 6. Without elevation some applications and details
 cannot be read, so the list can be incomplete (a note is printed and the JSON field ""Elevated"" is false).
 ""uninstall"" (without /N) and ""junk remove"" (without --dry-run) need an elevated prompt and exit with 740
 without one. Ctrl+C cancels: waiting uninstallers are skipped and running ones get up to 60 seconds to finish. Those still running after that are left running (not stopped), listed as ""Uninstalling"" in the results and in ""StillRunning"" of the JSON result, and the exit code is 1223. A second Ctrl+C reports them the same way and exits at once.

Exit codes:
 0	- The operation completed successfully.
 2	- Some of the selected uninstallers or junk items failed. An application that was not run because it
	  is protected or invalid, or because it has no quiet uninstaller in an unattended run with /Q, counts
	  as not completed.
 3	- All of the selected uninstallers failed (or were not run, see 2).
 4	- The selection matched more than one application and --all was not given.
 5	- ""junk remove"" found items but every one that was not already removed is protected (system folders,
	  drive roots, files of installed applications), so nothing was removed and protected items remain.
	  Items that were already gone count as ""already removed"" in the summary and do not change this.
	  The summary line counts every item once: deleted, would be deleted (dry run), failed, protected,
	  already removed and listed (scan). A dry run exits with the code the real run would give: its
	  would-be-deleted items count as deleted.
 3010	- Nothing failed, and at least one leftover is scheduled for deletion at the next restart
	  (--restart-delete). The scheduled items are not deleted yet. The program does not restart the computer.
 6	- A source of installed applications could not be read (it threw an error, or its helper program is
	  missing, failed or timed out; also a winget scan that could not finish when ""winget"" was asked for), so the list of installed applications is incomplete. ""junk remove"" (also with --dry-run) stops before it looks for leftovers, and ""uninstall""
	  with /J skips the leftover cleanup. ""junk scan"" still lists its items and exits with 6, because items
	  of an application that is missing from the list can look like leftovers. Without elevation some
	  sources can not be read at all, so this code can also mean that ""junk scan"" or ""junk remove
	  --dry-run"" needs an elevated prompt on this computer.
	  A registry key that holds the uninstall keys (in HKLM or HKCU) and could not be read is such a failed
	  source, and it also gives 6 for ""list"", ""export"" and ""uninstall"" without /J: the applications that
	  were found are still listed or uninstalled, and 6 replaces 0 and 1168. An uninstall key of a single
	  application that could not be read is a warning only.
 13	- Unexpected error.
 87	- Invalid command, option, option value or file (code 1 of earlier versions). This includes the
	  options that ""junk remove"" refuses (see above).
 740	- The command needs administrator rights and the program was not started elevated.
 1168	- No installed application matched the uninstall list or the selection.
 1223	- The operation was canceled by the user (answering no, or Ctrl+C). After Ctrl+C, uninstallers that were
	  still running are not stopped: they are listed in the result and the console exits without them.";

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

        /// <summary>Scanners chosen with --sources, null for the default set.</summary>
        private static SourceSelection _sources;
        private static bool _isElevated;

        /// <summary>Sources of installed applications that failed in the last scan.</summary>
        private static readonly List<FactoryFailure> _sourceFailures = new();

        /// <summary>The scan for installed applications. Tests replace it, so that no real scan runs.</summary>
        internal static Func<ListGenerationProgress.ListGenerationCallback, ICollection<FactoryFailure>, IList<ApplicationUninstallerEntry>> Scanner { get; set; } =
            ApplicationUninstallerFactory.GetUninstallerEntries;

        private static volatile bool _cancelRequested;
        private static volatile BulkUninstallTask _activeTask;
        private static volatile UninstallEnvelope _activeReport;
        private static volatile bool _activeQuietOnly;
        private static volatile bool _scanning;
        private static volatile bool _prompting;

        private static bool IsElevated()
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        /// <summary>True when the command was handed to an elevated copy, which waits for the key itself.</summary>
        private static bool _handedToElevatedCopy;

        internal delegate int ElevatedLaunch(string[] args, out bool started);

        /// <summary>Tells whether this process has administrator rights. A test replaces it.</summary>
        internal static Func<bool> ElevationProbe { get; set; } = IsElevated;

        /// <summary>Starts the elevated copy. A test replaces it, so that no prompt opens.</summary>
        internal static ElevatedLaunch ElevatedLauncher { get; set; } = Elevation.Relaunch;

        private static int HandToElevatedCopy(string[] args)
        {
            Console.Error.WriteLine("This command needs administrator rights. Starting an elevated copy in a new window...");
            var code = ElevatedLauncher(args, out var started);
            // The elevated copy waits for the key itself. When it did not start, this window shows the message and waits
            _handedToElevatedCopy = started;
            return code;
        }

        /// <summary>
        ///     The command as a dry run, without the administrator prompt and without output of its own. It tells whether the
        ///     path or the selection matches something that is worth an elevated copy. The errors stay visible.
        /// </summary>
        private static int PreliminaryMatchCheck()
        {
            if (_args.Command != "uninstall")
                return ExitCodes.Success;

            var dryRun = _args.DryRun;
            var level = _args.JunkLevel;
            var data = _data;
            var output = Console.Out;
            try
            {
                _args.DryRun = true;
                _args.JunkLevel = null;
                _data = TextWriter.Null;
                Console.SetOut(TextWriter.Null);
                return ProcessUninstallCommand(_args);
            }
            catch (Exception)
            {
                // Any failure of the check: the elevated copy reads again, with more rights
                return ExitCodes.IncompleteScan;
            }
            finally
            {
                _args.DryRun = dryRun;
                _args.JunkLevel = level;
                _data = data;
                Console.SetOut(output);
            }
        }

        /// <summary>One line, at the start of a run, while deletes that BCU queued wait for the restart.</summary>
        private static void NotifyPendingDeletes()
        {
            try
            {
                var count = BcuRestartLog.Pending().Count;
                if (BcuRestartLog.Problem != null)
                    Console.Error.WriteLine("Warning: " + BcuRestartLog.Problem);
                if (count > 0)
                    Console.WriteLine($"Note: {count} delete(s) that BCU queued wait for the next restart. Windows deletes these paths for good, also files that are at them then. " +
                                      "To cancel them run: BCU-console junk pending --remove --all");
            }
            catch (Exception)
            {
                // A note only
            }
        }

        private static int Main(string[] args)
        {
            _handedToElevatedCopy = false;
            var exitCode = Run(args);
            // --pause keeps the window of a double click or of the right-click menu open until a key is pressed
            if (_args is { Pause: true } && !_handedToElevatedCopy && !CommandLine.IsHelpRequest(_args))
                WaitForKeyIfStandalone();
            return exitCode;
        }

        private static int Run(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;

            _args = ArgumentParser.Parse(args);
            _format = ArgumentParser.PeekFormat(args);
            _isElevated = ElevationProbe();
            var action = CommandLine.Decide(_args, args.Length == 0, _isElevated);
            UninstallToolsGlobalConfig.SuppressDialogs = true;
            UninstallToolsGlobalConfig.SimulationDelay = 0;

            try
            {
                Console.OutputEncoding = ConsoleEncoding.Choose(Console.IsOutputRedirected,
                    Console.IsErrorRedirected, _format != OutputFormat.None);
            }
            catch (SystemException) { }

            // Setting the encoding replaces the console writers, so the reporter takes standard error afterwards.
            // Library errors must never open a dialog: they go to standard error instead.
            UninstallToolsGlobalConfig.ErrorReporter = new TextWriterErrorReporter(Console.Error, _args.Verbose);
            if (_args.Verbose)
                System.Diagnostics.Trace.Listeners.Add(new System.Diagnostics.TextWriterTraceListener(Console.Error));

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

            if (action != StartupAction.UnknownCommand)
                NotifyPendingDeletes();

            if (action == StartupAction.NotElevated && _args.Elevate)
            {
                // Look first, ask Windows for rights second: a path that matches nothing needs no prompt
                var preliminary = PreliminaryMatchCheck();
                if (preliminary != ExitCodes.Success && preliminary != ExitCodes.IncompleteScan)
                    return preliminary;
                return HandToElevatedCopy(args);
            }

            if (action == StartupAction.NotElevated)
            {
                return Fail(args[0].ToLowerInvariant(), ExitCodes.NotElevated,
                    "This command needs administrator rights. Start BCU-console from an elevated prompt. " +
                    "Without elevation help, --version, list, export and \"uninstall /N\" (dry run) are available.");
            }

            if (action == StartupAction.UnknownCommand)
                return Fail(args[0], ExitCodes.InvalidSyntax,
                    $"Invalid command \"{args[0]}\". Valid commands are list, export, uninstall, junk and help.");

            if (!_args.IsValid)
                return Fail(_args.Command, ExitCodes.InvalidSyntax, "Invalid command syntax. " + _args.Error);

            if (_args.Elevate && !_isElevated && _args.Command == "junk" &&
                ((_args.JunkAction == "remove" && !_args.DryRun) || (_args.JunkAction == "pending" && _args.Remove)))
                return HandToElevatedCopy(args);

            try
            {
                switch (_args.Command)
                {
                    case "uninstall":
                        return ProcessUninstallCommand(_args);
                    case "list":
                        return ProcessListCommand(_args);
                    case "junk":
                        return ProcessJunkCommand(_args);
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
                ReportAndExitNow(_activeTask);
            }
            _cancelRequested = true;

            var task = _activeTask;
            if (task != null)
            {
                task.StopStarting = true;
                Console.Error.WriteLine();
                Console.Error.WriteLine($"Cancelling: waiting uninstallers are skipped, running ones are allowed to finish (for up to {UninstallWait.DefaultGrace.TotalSeconds:0} seconds, then they are left running and reported). Press Ctrl+C again to exit immediately.");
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

        /// <summary>Check every option value that does not need a scan, so that mistakes fail fast.</summary>
        private static string Prepare(CliArguments args, out AppFilter filter, out List<string> fields)
        {
            filter = null;
            fields = null;

            if (!AppFilter.TryCreate(args, out filter, out var error))
                return error;
            if (!SortSpec.TryApply(new List<ApplicationUninstallerEntry>(), args.Sort, out _, out error))
                return error;
            if (args.Fields != null && !FieldSelection.TryResolve(args.Fields, out fields, out error))
                return error;
            if (args.Fields != null && args.Format == OutputFormat.Xml)
                return "--fields can not be combined with --format=xml";
            if (args.Sources != null)
            {
                if (!SourceSelection.TryParse(args.Sources, out var sources, out error))
                    return error;
                _sources = sources;
            }
            return null;
        }

        /// <summary>True when the output of the list has the field LastUsedEstimate: the JSON output without --fields, or --fields that name it.</summary>
        private static bool NeedsLastUsedEstimate(CliArguments args, List<string> fields)
        {
            if (args.Format == OutputFormat.Xml) return false;
            if (fields != null) return fields.Contains("LastUsedEstimate");
            return args.Format == OutputFormat.Json;
        }

        /// <summary>
        ///     Runs the estimate of the last use. The estimate is an extra: when it fails for a reason that nobody thought of, the list is
        ///     still correct, so the failure is traced and the field stays empty. Only a lack of memory goes on.
        /// </summary>
        internal static void EstimateLastUsedSafely(IEnumerable<ApplicationUninstallerEntry> apps, Action<IEnumerable<ApplicationUninstallerEntry>> estimate)
        {
            try
            {
                estimate(apps);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                // An application that the estimate did not reach keeps an empty value. A value that is set is a value of one application.
                System.Diagnostics.Trace.WriteLine("Last use not estimated: " + ex.Message);
            }
        }

        private static int ProcessListCommand(CliArguments args)
        {
            var problem = Prepare(args, out var filter, out var fields);
            if (problem != null)
                return Fail("list", ExitCodes.InvalidSyntax, "Invalid command syntax. " + problem);

            var apps = filter.Apply(QueryApps(args)).ToList();
            var registryProblem = JunkExecutor.RegistryScanProblem(_sourceFailures);
            var exitCode = ExitCodes.ForList(registryProblem);
            IList<DuplicateGroup> duplicateGroups = null;
            if (args.Duplicates)
            {
                // The groups stay together, so the sort order applies to the applications inside each group
                duplicateGroups = DuplicateFinder.FindGroups(apps);
                foreach (var group in duplicateGroups)
                {
                    SortSpec.TryApply(group.Entries, args.Sort, out var sortedGroup, out _);
                    group.Entries = sortedGroup.ToList();
                }
                apps = duplicateGroups.SelectMany(group => group.Entries).ToList();
            }
            else
            {
                SortSpec.TryApply(apps, args.Sort, out var sorted, out _);
                apps = sorted.ToList();
            }

            // The estimate of the last use reads the UserAssist list, and more, so it runs only when the output has the field
            if (NeedsLastUsedEstimate(args, fields))
                EstimateLastUsedSafely(apps, entries => LastUsedEstimator.EstimateAll(entries));

            if (args.Format == OutputFormat.Json)
            {
                WriteJson(JsonOutput.Fill(new ListEnvelope
                {
                    Count = apps.Count,
                    Applications = fields == null
                        ? FieldSelection.Model(apps)
                        : FieldSelection.Project(apps, fields).Cast<object>().ToList(),
                    DuplicateGroups = duplicateGroups?.Select(DuplicateGroupModel.From).ToList()
                }, "list", exitCode, _isElevated, registryProblem));
                return FinishList(exitCode, registryProblem);
            }

            if (args.Format == OutputFormat.Xml)
            {
                _data.WriteLine(ApplicationEntrySerializer.SerializeApplicationEntriesToXml(apps));
                return FinishList(exitCode, registryProblem);
            }

            if (args.Format == OutputFormat.Csv)
            {
                var csvFields = fields ?? FieldSelection.DefaultCsvFields.ToList();
                foreach (var line in FieldSelection.ToCsv(FieldSelection.Project(apps, csvFields), csvFields))
                    _data.WriteLine(line);
                return FinishList(exitCode, registryProblem);
            }

            if (fields != null)
            {
                foreach (var line in FieldSelection.ToText(FieldSelection.Project(apps, fields), fields))
                    _data.WriteLine(line);
                return FinishList(exitCode, registryProblem);
            }

            var serializer = new ApplicationEntrySerializer(apps);

            _data.WriteLine($@"{"Display Name",-40}  {"Version",-20}  {"Source",-40}");
            _data.WriteLine(new string('-', 102));

            // With --duplicates a line before each group states what its entries have in common
            var groupStarts = new Dictionary<ApplicationUninstallerEntry, DuplicateGroup>(ReferenceEqualityComparer.Instance);
            foreach (var group in duplicateGroups ?? new List<DuplicateGroup>())
                groupStarts[group.Entries[0]] = group;

            foreach (var entry in serializer.Items)
            {
                if (groupStarts.TryGetValue(entry, out var startedGroup))
                    _data.WriteLine("== " + DuplicateFinder.Describe(startedGroup));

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
            return FinishList(exitCode, registryProblem);
        }

        /// <summary>The applications are written in every case. A registry that could not be read is an error after them.</summary>
        private static int FinishList(int exitCode, string registryProblem)
        {
            if (registryProblem != null)
                Console.Error.WriteLine("Error: " + registryProblem);
            return exitCode;
        }

        private static int ProcessExportCommand(CliArguments args)
        {
            if (args.Positionals.Count != 1)
                return Fail("export", ExitCodes.InvalidSyntax, "Invalid command syntax. Missing export filename or invalid arguments");
            if (args.Sources != null)
            {
                if (!SourceSelection.TryParse(args.Sources, out var sources, out var error))
                    return Fail("export", ExitCodes.InvalidSyntax, "Invalid command syntax. " + error);
                _sources = sources;
            }

            var file = args.Positionals[0];
            Console.WriteLine($@"Starting export to {file}");
            var apps = QueryApps(args);
            var registryProblem = JunkExecutor.RegistryScanProblem(_sourceFailures);
            var exitCode = ExitCodes.ForList(registryProblem);

            Console.WriteLine(@"Exporting data...");
            var isJson = args.Format == OutputFormat.Json;
            if (isJson)
                ApplicationEntrySerializer.SerializeApplicationEntriesToJson(file, apps);
            else
                ApplicationEntrySerializer.SerializeApplicationEntries(file, apps);

            if (isJson)
                WriteJson(JsonOutput.Fill(new ExportEnvelope { File = Path.GetFullPath(file), FileFormat = "json", Count = apps.Count },
                    "export", exitCode, _isElevated, registryProblem));
            else
                _data.WriteLine($@"Exported {apps.Count} applications to {file}");
            return FinishList(exitCode, registryProblem);
        }

        private static int ProcessUninstallCommand(CliArguments args)
        {
            UninstallList list = null;
            AppFilter filter = null;

            if (args.HasSelectors)
            {
                if (args.Positionals.Count != 0)
                    return Fail("uninstall", ExitCodes.InvalidSyntax,
                        "Invalid command syntax. Use either an uninstall list file or selection options, not both");

                var problem = Prepare(args, out filter, out _);
                if (problem != null)
                    return Fail("uninstall", ExitCodes.InvalidSyntax, "Invalid command syntax. " + problem);
            }
            else
            {
                if (args.Positionals.Count != 1)
                    return Fail("uninstall", ExitCodes.InvalidSyntax,
                        "Invalid command syntax. Missing path argument or selection option (for example --name)");

                var path = args.Positionals[0];
                if (!File.Exists(path))
                    return Fail("uninstall", ExitCodes.InvalidSyntax, "Invalid command syntax. Invalid path or missing list file");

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

                if (args.Sources != null)
                {
                    if (!SourceSelection.TryParse(args.Sources, out var sources, out var error))
                        return Fail("uninstall", ExitCodes.InvalidSyntax, "Invalid command syntax. " + error);
                    _sources = sources;
                }
            }

            if (!args.Unattended && !args.DryRun && Console.IsInputRedirected)
                return Fail("uninstall", ExitCodes.InvalidSyntax,
                    "A confirmation is required but standard input is redirected. Use /U for unattended runs or /N for a dry run.");

            if (args.Unattended && !args.DryRun)
                Console.WriteLine(@"WARNING: Running in unattended mode. To abort press Ctrl+C or close the window.");

            return RunUninstall(args, list, filter);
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

        private static int RunUninstall(CliArguments args, UninstallList list, AppFilter filter)
        {
            var isDryRun = args.DryRun;
            var report = JsonOutput.Fill(new UninstallEnvelope { DryRun = isDryRun }, "uninstall", ExitCodes.Success, _isElevated);

            if (isDryRun)
                Console.WriteLine(@"DRY RUN: Nothing will be uninstalled and no files or registry entries will be deleted.");

            Console.WriteLine(@"Starting bulk uninstall...");
            var installed = QueryApps(args);
            if (_cancelRequested)
                return Finish(report, ExitCodes.Cancelled);
            var registryProblem = JunkExecutor.RegistryScanProblem(_sourceFailures);

            var apps = (list != null ? installed.Where(a => list.TestEntry(a) == true) : filter.Apply(installed))
                .OrderBy(x => x.DisplayName).ToList();

            var selection = ExitCodes.ForSelection(apps.Count, filter != null && !args.All);
            if (selection == ExitCodes.NoMatch)
            {
                var none = list != null
                    ? "No applications matched the supplied uninstall list."
                    : $"No applications matched the selection ({filter.Description}).";
                Console.WriteLine(none);
                return Finish(report, ExitCodes.WithRegistryProblem(ExitCodes.NoMatch, registryProblem),
                    registryProblem == null ? none : none + " " + registryProblem);
            }

            var quietOnly = UninstallTargets.IsQuietOnly(args.PreferQuietUninstallers, args.Unattended, Console.IsInputRedirected);
            report.Matched = apps.Select(a => UninstallTargets.Describe(a, args.PreferQuietUninstallers, quietOnly)).ToList();

            if (selection == ExitCodes.AmbiguousMatch)
            {
                // A name that matches several applications is more likely a mistake than a request
                return Finish(report, ExitCodes.AmbiguousMatch,
                    $"The selection ({filter.Description}) matched {apps.Count} applications, nothing was uninstalled. " +
                    "Narrow it down with --exact, --guid or --key, or pass --all to select all of them: " +
                    DescribeCandidates(apps));
            }

            Console.WriteLine(@"{0} application(s) were matched: {1}", apps.Count,
                          string.Join("; ", apps.Select(x => x.DisplayName)));

            var targets = UninstallTargets.Create(apps, args.IncludeProtected, quietOnly);
            foreach (var line in UninstallTargets.PreRunLines(targets, quietOnly))
                Console.WriteLine(line);

            if (!isDryRun)
                Console.WriteLine(@"These applications will now be uninstalled PERMANENTLY, except the ones listed above as ""Will not run"".");

            if (!args.Unattended && !isDryRun && !Confirm())
            {
                Console.WriteLine(@"Operation cancelled by the user.");
                return Finish(report, ExitCodes.Cancelled);
            }

            Console.WriteLine(@"Setting-up for the uninstall task...");
            var task = UninstallManager.CreateBulkUninstallTask(targets,
                new BulkUninstallConfiguration(args.IncludeProtected, args.PreferQuietUninstallers, isDryRun, true, true)
                {
                    QuietOnly = quietOnly
                });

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

            _activeReport = report;
            _activeQuietOnly = quietOnly;
            _activeTask = task;
            task.Start();
            var stillRunning = UninstallWait.Run(task, done, () => _cancelRequested, UninstallWait.DefaultGrace, TimeSpan.FromMilliseconds(200));
            _activeTask = null;

            report.Results = BuildResults(task, stillRunning, quietOnly);
            report.StillRunning = stillRunning.Select(x => x.UninstallerEntry.DisplayName).ToList();

            if (_cancelRequested)
            {
                var cancelled = Finish(report, ExitCodes.Cancelled, StillRunningMessage(report.StillRunning));
                return UninstallWait.ExitIfStillRunning(stillRunning, cancelled, FlushOutput, Environment.Exit);
            }

            var junkFailures = 0;
            var incomplete = args.JunkLevel == null ? null : JunkExecutor.IncompleteScanProblem(_sourceFailures);
            if (incomplete != null)
            {
                var uninstallCode = ExitCodes.ForUninstall(task.AllUninstallersList.Select(x => x.CurrentStatus).ToList(), false, 0);
                return Finish(report, uninstallCode == ExitCodes.Success ? ExitCodes.IncompleteScan : uninstallCode, incomplete);
            }

            if (args.JunkLevel is { } junkLevel)
            {
                // Only applications whose uninstall is verified have leftovers that are offered. A failed, skipped or
                // protected one, or one that still shows signs of being installed, stays in the live set.
                // A dry run changes nothing, so there is nothing to verify and the preview lists the completed ones.
                List<string> notVerified;
                IList<ApplicationUninstallerEntry> removed;
                if (isDryRun)
                {
                    removed = task.AllUninstallersList.Where(x => x.CurrentStatus == UninstallStatus.Completed)
                        .Select(x => x.UninstallerEntry).ToList();
                    notVerified = new List<string>();
                }
                else
                {
                    removed = UninstallVerifier.UninstalledEntries(task.AllUninstallersList, null, out notVerified);
                }
                var cancelledDuringJunk = RunJunkCleanup(args, report, removed, notVerified, installed, junkLevel, out junkFailures);
                if (cancelledDuringJunk)
                    return Finish(report, ExitCodes.Cancelled);
            }

            var statuses = task.AllUninstallersList.Select(x => x.CurrentStatus).ToList();
            var scheduledLeftovers = report.Junk?.Scheduled ?? 0;
            return Finish(report, ExitCodes.WithRegistryProblem(
                    ExitCodes.WithScheduledLeftovers(ExitCodes.ForUninstall(statuses, false, junkFailures), scheduledLeftovers), registryProblem),
                registryProblem);
        }

        /// <returns>True if the user cancelled.</returns>
        private static bool RunJunkCleanup(CliArguments args, UninstallEnvelope report,
            IList<ApplicationUninstallerEntry> removed, IList<string> notVerified,
            IList<ApplicationUninstallerEntry> installed, ConfidenceLevel junkLevel, out int failures)
        {
            failures = 0;
            var isDryRun = args.DryRun;
            report.Junk = new JunkReport { Level = junkLevel.ToString() };

            Console.WriteLine($"Starting junk cleanup with a minimum confidence level of {junkLevel}");
            if (isDryRun)
                Console.WriteLine(@"Note: The applications are still installed, so results may differ from the actual cleanup performed after they are uninstalled.");

            foreach (var line in notVerified)
                Console.WriteLine($"Leftovers not offered, the uninstall is not verified - {line}");

            if (removed.Count == 0)
            {
                Console.WriteLine(@"No application was uninstalled, so there are no leftovers to remove.");
                return false;
            }

            // The scanners see the complete list of installed applications, so that the rules for shared folders stay.
            // The packages of a bundle are removed with the bundle, so they do not protect items of the bundle.
            var lists = LeftoverScanLists.Create(removed, installed, isDryRun);
            if (isDryRun && lists.RemovedWithBundles.Count > 0)
                Console.WriteLine("Note: These packages depend only on the bundle, so they are expected to be removed with it: " +
                                  string.Join("; ", lists.RemovedWithBundles.Select(x => x.DisplayName)));
            var remainingJunk = ScanJunk(() => JunkExecutor.FindLeftoversOfUninstall(removed, lists.ForScanners, isDryRun));
            // The applications that were just uninstalled are the only ones whose files may go
            var stillInstalled = lists.StillInstalled;
            var candidates = JunkExecutor.Scan(remainingJunk, junkLevel, stillInstalled);

            if (candidates.Count == 0)
            {
                Console.WriteLine($"No remaining junk found for any target applications.");
                return false;
            }

            // The run reports the protected items too, so it runs also when nothing can be deleted
            var listing = JunkExecutor.DescribeOffered(candidates, isDryRun, out var offered);
            foreach (var line in listing)
                Console.WriteLine(line);

            if (JunkExecutor.NeedsConfirmation(offered.Count, args.Unattended, isDryRun) && !Confirm())
            {
                Console.WriteLine(@"Operation cancelled by the user.");
                return true;
            }

            var options = JunkOptions(args, junkLevel);
            options.Installed = stillInstalled;
            // A leftover is scheduled for the restart only inside the folder of the application that was removed
            options.RestartScope = RestartScopes.ForApplication;
            report.Junk.Items.AddRange(JunkExecutor.Run(remainingJunk, options, () => _cancelRequested, out var cancelled));
            failures = report.Junk.Failed;
            if (!isDryRun && !args.NoBackup && report.Junk.Items.Any(x => x.Status == JunkStatus.Deleted))
                report.Junk.BackupDirectory = options.BackupDirectory;
            return cancelled;
        }

        /// <summary>A scan can not be interrupted part way, so Ctrl+C ends the process at once while it runs.</summary>
        private static List<IJunkResult> ScanJunk(Func<List<IJunkResult>> scan)
        {
            _scanning = true;
            try
            {
                return scan();
            }
            finally
            {
                _scanning = false;
            }
        }

        private static JunkRunOptions JunkOptions(CliArguments args, ConfidenceLevel level) => new()
        {
            MinimumLevel = level,
            DryRun = args.DryRun,
            Backup = !args.NoBackup,
            BackupDirectory = args.BackupDir ?? JunkExecutor.DefaultBackupDirectory(DateTime.Now),
            RestartDelete = args.RestartDelete
        };

        private static int ProcessJunkCommand(CliArguments args)
        {
            var isRemove = args.JunkAction == "remove";
            var mode = args.JunkAction;

            if (args.JunkAction == "pending" && args.Remove && !_isElevated)
                return Fail("junk", ExitCodes.NotElevated,
                    "\"junk pending --remove\" needs administrator rights. Start BCU-console from an elevated prompt, or add --elevate.");

            if (isRemove && !args.DryRun && !_isElevated)
                return Fail("junk", ExitCodes.NotElevated,
                    "\"junk remove\" needs administrator rights. Start BCU-console from an elevated prompt. \"junk scan\" and \"junk remove --dry-run\" also need an elevated prompt when a helper program can not start without it (exit code 6).");

            if (args.JunkAction == "pending")
                return args.Remove ? ProcessPendingRemove(args) : ProcessPendingCommand();

            UninstallList list = null;
            AppFilter filter = null;
            var problem = Prepare(args, out filter, out _);
            if (problem != null)
                return Fail("junk", ExitCodes.InvalidSyntax, "Invalid command syntax. " + problem);

            if (args.Positionals.Count == 2)
            {
                var path = args.Positionals[1];
                if (!File.Exists(path))
                    return Fail("junk", ExitCodes.InvalidSyntax, "Invalid command syntax. Invalid path or missing list file");
                try
                {
                    list = UninstallList.ReadFromFile(path);
                    if (list == null || list.Filters.Count == 0)
                        throw new IOException("List is empty");
                }
                catch (SystemException ex)
                {
                    return Fail("junk", ExitCodes.InvalidSyntax,
                        $"Invalid command syntax. Invalid or damaged uninstall list file - \"{path}\" - {ex.Message}");
                }
            }

            // A folder scan has no application to tie an item to, so it starts at the safer levels unless asked
            var level = args.Level ?? (args.Orphans ? ConfidenceLevel.Good : ConfidenceLevel.Unknown);
            var report = JsonOutput.Fill(new JunkEnvelope { Mode = mode, DryRun = args.DryRun, Level = level.ToString() },
                "junk", ExitCodes.Success, _isElevated);

            Console.WriteLine($"Starting junk {mode}...");
            var installed = QueryApps(args);
            if (_cancelRequested)
                return FinishJunk(report, ExitCodes.Cancelled);

            if (args.ExcludeDirs.Count > 0)
                Console.Error.WriteLine("Warning: applications in the excluded folders are not in the list of installed applications, so their files can be listed as leftovers. Use this list for review only.");

            var incomplete = JunkExecutor.IncompleteScanProblem(_sourceFailures);
            string scanWarning = null;
            if (incomplete != null)
            {
                if (!_isElevated)
                    incomplete += " Some sources can only be read with administrator rights: start BCU-console from an elevated prompt.";
                if (isRemove)
                    return FinishJunk(report, ExitCodes.IncompleteScan, incomplete);
                scanWarning = JunkExecutor.ScanWarning(incomplete);
            }

            List<IJunkResult> found;
            if (args.Orphans)
            {
                Console.WriteLine(@"Looking for folders that no installed application owns...");
                found = ScanJunk(() => JunkManager.FindProgramFilesJunk(installed).ToList());
            }
            else
            {
                List<ApplicationUninstallerEntry> targets;
                if (args.AppName != null)
                {
                    // Leftovers of an application that is no longer installed. If it is still installed
                    // its files are live files, so the request is refused.
                    var conflict = InstalledGuard.FindConflictingApplication(args.AppName, args.AppPublisher, installed);
                    if (conflict != null)
                        return Fail("junk", ExitCodes.InvalidSyntax,
                            $"\"{args.AppName}\" matches the installed application \"{conflict.DisplayName}\" (name, publisher or install folder name; case, spacing, punctuation and version, architecture or edition words are ignored, and a name that contains the other or is a close spelling of it also matches). Uninstall it first, then remove its leftovers.");

                    var live = args.AppLocation == null ? null
                        : installed.FirstOrDefault(x => JunkExecutor.Overlaps(args.AppLocation, x.InstallLocation));
                    if (live != null)
                        return Fail("junk", ExitCodes.InvalidSyntax,
                            $"--app-location \"{args.AppLocation}\" is the folder of the installed application \"{live.DisplayName}\" (or holds it). Leftovers are searched only for applications that are not installed.");

                    targets = new List<ApplicationUninstallerEntry>
                    {
                        JunkExecutor.CreateUninstalledTarget(args.AppName, args.AppPublisher, args.AppLocation)
                    };
                }
                else
                {
                    targets = (list != null ? installed.Where(a => list.TestEntry(a) == true) : filter.Apply(installed))
                        .OrderBy(x => x.DisplayName).ToList();

                    var selection = ExitCodes.ForSelection(targets.Count, isRemove && filter != null && !args.All);
                    if (selection != null)
                    {
                        report.Targets = targets.Select(x => x.DisplayName).ToList();
                        var message = selection == ExitCodes.NoMatch
                            ? "No applications matched the selection."
                            : $"The selection matched {targets.Count} applications, nothing was removed. Narrow it down with --exact, --guid or --key, or pass --all: {DescribeCandidates(targets)}";
                        return FinishJunk(report, selection.Value, message);
                    }
                }

                report.Targets = targets.Select(x => x.DisplayName).ToList();
                Console.WriteLine($"Looking for leftovers of {targets.Count} application(s)...");
                // A target that is made from a name was checked above against every installed application
                found = ScanJunk(() => JunkManager.FindJunk(targets, installed, _ => { }, args.AppName != null).ToList());
            }

            if (_cancelRequested)
                return FinishJunk(report, ExitCodes.Cancelled);

            if (!isRemove)
            {
                report.Items = JunkExecutor.Scan(found, level, installed, args.Orphans);
                // The items are listed for review, but a list that was made without every installed application
                // can show files of a missing application as leftovers, so the exit code tells scripts about it
                return FinishJunk(report, ExitCodes.ForJunkScan(scanWarning), scanWarning);
            }

            var options = JunkOptions(args, level);
            options.Installed = installed.ToList();
            options.CheckRegistryReferences = args.Orphans;
            // An orphan folder is the location of the program that left it, so the item is its own scope
            options.RestartScope = RestartScopes.ForOrphan;
            report.Items = JunkExecutor.Run(found, options, () => _cancelRequested, out var cancelled);
            if (!args.DryRun && !args.NoBackup && report.Items.Any(x => x.Status == JunkStatus.Deleted))
                report.BackupDirectory = options.BackupDirectory;

            if (cancelled)
                return FinishJunk(report, ExitCodes.Cancelled);
            return FinishJunk(report, ExitCodes.ForJunkRun(report));
        }

        /// <summary>"junk pending --remove": cancels deletes of the restart list. Nothing else in the list changes.</summary>
        private static int ProcessPendingRemove(CliArguments args)
        {
            var report = JsonOutput.Fill(new PendingEnvelope(), "junk", ExitCodes.Success, _isElevated);
            List<PendingFileOperation> targets;
            try
            {
                var deletes = PendingFileOperations.Read().Where(x => x.IsDelete).ToList();
                if (args.All)
                {
                    var ours = new HashSet<string>(BcuRestartLog.Pending().Select(x => PendingFileOperations.Key(x.Path)));
                    targets = deletes.Where(x => ours.Contains(PendingFileOperations.Key(x.Path))).ToList();
                }
                else
                {
                    var given = args.Positionals[1].Trim().TrimEnd('\\');
                    AppFilter.TryResolveSelectorPath(args.Positionals[1], "--remove", false, out var resolved, out _);
                    var folders = new[] { given, resolved?.TrimEnd('\\') }.Where(x => !string.IsNullOrEmpty(x)).ToList();
                    targets = deletes.Where(x => folders.Any(f => PathResolver.IsSameOrInside(x.Path, f))).ToList();
                }

                var removed = targets.Count == 0
                    ? 0
                    : PendingFileOperations.RemoveDeletes(targets.Select(x => x.Path));
                BcuRestartLog.Forget(targets.Select(x => x.Path));
                foreach (var target in targets)
                    report.Operations.Add(new PendingOperationReport
                    {
                        Path = target.Path, Operation = "Delete", Exists = File.Exists(target.Path) || Directory.Exists(target.Path)
                    });
                report.Removed = removed;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return Fail("junk", ExitCodes.UnexpectedError, "The list of the next restart could not be changed: " + ex.Message);
            }

            var exitCode = report.Removed == 0 && !args.All ? ExitCodes.NoMatch : ExitCodes.Success;
            JsonOutput.Fill(report, "junk", exitCode, _isElevated,
                exitCode == ExitCodes.NoMatch ? "No delete of the next restart matches this path. Nothing was changed." : null);
            if (_format == OutputFormat.Json)
            {
                WriteJson(report);
            }
            else
            {
                foreach (var operation in report.Operations)
                    _data.WriteLine($"Cancelled: {operation.Path}");
                _data.WriteLine($"{report.Removed} delete(s) were removed from the list of the next restart. Other entries of the list were not changed.");
                if (report.Error != null)
                    Console.Error.WriteLine("Error: " + report.Error);
            }
            return exitCode;
        }

        /// <summary>"junk pending": the file operations that Windows runs at the next restart. Reads only.</summary>
        private static int ProcessPendingCommand()
        {
            var report = JsonOutput.Fill(new PendingEnvelope(), "junk", ExitCodes.Success, _isElevated);
            try
            {
                var bcu = new HashSet<string>(BcuRestartLog.Pending().Select(x => PendingFileOperations.Key(x.Path)));
                foreach (var operation in PendingFileOperations.Read())
                    report.Operations.Add(new PendingOperationReport
                    {
                        Path = operation.Path,
                        Operation = operation.IsDelete ? "Delete" : "Rename",
                        NewPath = operation.NewPath,
                        Exists = File.Exists(operation.Path) || Directory.Exists(operation.Path),
                        QueuedByBcu = operation.IsDelete && bcu.Contains(PendingFileOperations.Key(operation.Path))
                    });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return Fail("junk", ExitCodes.UnexpectedError, "The list of the next restart could not be read: " + ex.Message);
            }

            if (_format == OutputFormat.Json)
            {
                WriteJson(report);
            }
            else
            {
                foreach (var operation in report.Operations)
                    _data.WriteLine(operation.NewPath == null
                        ? $"Delete: {operation.Path}{(operation.Exists ? string.Empty : " (not found now)")}{(operation.QueuedByBcu ? " (queued by BCU)" : string.Empty)}"
                        : $"Rename: {operation.Path} -> {operation.NewPath}");
                _data.WriteLine($"{report.Count} operation(s) are waiting for the next restart. The list holds the operations of every program, not only of BCU.");
            }
            return ExitCodes.Success;
        }

        private static int FinishJunk(JunkEnvelope report, int exitCode, string error = null)
        {
            JsonOutput.Fill(report, "junk", exitCode, _isElevated, error);
            report.Cancelled = exitCode == ExitCodes.Cancelled;

            if (_format == OutputFormat.Json)
            {
                WriteJson(report);
            }
            else
            {
                foreach (var line in TextReport.Junk(report))
                    _data.WriteLine(line);
                if (error != null)
                    Console.Error.WriteLine("Error: " + error);
            }
            return exitCode;
        }

        /// <summary>The first few matches for an error message. The JSON result lists all of them.</summary>
        private static string DescribeCandidates(IList<ApplicationUninstallerEntry> apps)
        {
            const int shown = 10;
            var text = string.Join("; ", apps.Take(shown).Select(x =>
                string.IsNullOrEmpty(x.DisplayVersion) ? x.DisplayName : $"{x.DisplayName} {x.DisplayVersion}"));
            return apps.Count > shown ? $"{text}; and {apps.Count - shown} more" : text;
        }

        internal static List<UninstallResult> BuildResults(BulkUninstallTask task, IReadOnlyCollection<BulkUninstallEntry> stillRunning,
            bool quietOnly = false) =>
            task.AllUninstallersList.Select(x => stillRunning.Contains(x)
                ? new UninstallResult
                {
                    DisplayName = x.UninstallerEntry.DisplayName,
                    Status = UninstallStatus.Uninstalling.ToString(),
                    Error = UninstallWait.StillRunningNote(UninstallWait.DefaultGrace)
                }
                : new UninstallResult
                {
                    DisplayName = x.UninstallerEntry.DisplayName,
                    Status = x.CurrentStatus.ToString(),
                    Error = x.CurrentError?.Message ?? UninstallTargets.NotRunReason(x.CurrentStatus, x.UninstallerEntry, quietOnly),
                    FailedItems = x.FailedItems.Select(item => new FailedItemReport
                    {
                        Path = item.Path,
                        Reason = item.Reason.ToString(),
                        Error = item.Message
                    }).ToList()
                }).ToList();

        private static string StillRunningMessage(IReadOnlyCollection<string> names) => names.Count == 0 ? null :
            $"{names.Count} uninstaller(s) still run and were not stopped: {string.Join("; ", names)}";

        private static void FlushOutput()
        {
            try
            {
                _data.Flush();
                Console.Error.Flush();
            }
            catch (IOException) { }
        }

        private static readonly object _finishLock = new();
        private static bool _resultWritten;

        /// <summary>A second Ctrl+C: write the result with the uninstallers that still run, then exit.</summary>
        private static void ReportAndExitNow(BulkUninstallTask task)
        {
            var report = _activeReport;
            if (report != null && task != null)
            {
                var running = task.AllUninstallersList.Where(x => x.IsRunning).ToList();
                report.Results = BuildResults(task, running, _activeQuietOnly);
                report.StillRunning = running.Select(x => x.UninstallerEntry.DisplayName).ToList();
                Finish(report, ExitCodes.Cancelled, StillRunningMessage(report.StillRunning));
                FlushOutput();
            }
            Environment.Exit(ExitCodes.Cancelled);
        }

        /// <summary>Print the final result in the selected format and return the exit code.</summary>
        private static int Finish(UninstallEnvelope report, int exitCode, string error = null)
        {
            lock (_finishLock)
            {
                // The result is written once, whichever of the main thread and a second Ctrl+C gets here first
                if (_resultWritten)
                    return exitCode;
                _resultWritten = true;
            }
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
            ConfigureUninstallTools(args);

            Console.WriteLine(@"Looking for applications...");
            string previousMain = null;

            _scanning = true;
            _sourceFailures.Clear();
            try
            {
                IList<ApplicationUninstallerEntry> result;
                if (args.PreferQuietUninstallers || args.Unattended)
                {
                    result = Scanner(_ => { }, _sourceFailures);
                }
                else
                {
                    result = Scanner(report =>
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
                                }, _sourceFailures);
                }

                // A failure of the registry is printed once, as the error that every command ends with
                foreach (var failure in _sourceFailures.Where(x => x.Source != nameof(RegistryFactory)).ToList())
                    Console.Error.WriteLine($"Warning: {failure.Source} could not be read completely: {failure.Error?.Message}");

                var unreadableKeys = UninstallToolsGlobalConfig.ScanRegistry ? RegistryFactory.LastScan.UnreadableEntriesWarning : null;
                if (unreadableKeys != null)
                    Console.Error.WriteLine("Warning: " + unreadableKeys);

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

        private static void ConfigureUninstallTools(CliArguments args)
        {
            ScanConfiguration.Apply(_sources, args);
            UninstallToolsGlobalConfig.QuietAutomatizationKillStuck = true;
            UninstallToolsGlobalConfig.QuietAutomatization = true;
            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = true;
            UninstallToolsGlobalConfig.AutoDetectCustomProgramFiles = true;
            UninstallToolsGlobalConfig.EnableAppInfoCache = false;
        }
    }
}
