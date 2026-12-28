/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using Klocman.Extensions;
using Klocman.Tools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Properties;
using UninstallTools.Winget;

namespace UninstallTools.Uninstaller
{
    public static class UninstallManager
    {

        /// <summary>
        ///     Rename the uninstaller entry by changing registry data. The entry is not refreshed in the process.
        /// </summary>
        public static bool Rename(this ApplicationUninstallerEntry entry, string newName)
        {
            if (string.IsNullOrEmpty(newName) || newName.ContainsAny(StringTools.InvalidPathChars))
                return false;

            using (var key = entry.OpenRegKey(true))
            {
                key.SetValue(RegistryFactory.RegistryNameDisplayName, newName);
            }
            return true;
        }

        /// <summary>
        ///     Uninstall multiple items in sequence. Items are uninstalled in order specified by the configuration.
        ///     This is a non-blocking method, a controller object is returned for monitoring of the task.
        ///     The task waits until an uninstaller fully exits before running the next one.
        /// </summary>
        /// <param name="targets">Uninstallers to run.</param>
        /// <param name="configuration">How the uninstallers should be ran.</param>
        public static BulkUninstallTask CreateBulkUninstallTask(IReadOnlyList<BulkUninstallEntry> targets,
            BulkUninstallConfiguration configuration)
        {
            return new BulkUninstallTask(targets, configuration);
        }

        /// <summary>
        ///     Start the default uninstaller with normal UI
        /// </summary>
        /// <exception cref="IOException">Uninstaller returned error code.</exception>
        /// <exception cref="NoWayToUninstallException">There are no usable ways of uninstalling this entry </exception>
        /// <exception cref="FormatException">Exception while decoding or attempting to run the uninstaller command. </exception>
        public static Process RunUninstaller(this ApplicationUninstallerEntry entry)
        {
            return RunUninstaller(entry, false, false);
        }

        /// <summary>
        ///     Error of an entry that a quiet-only run does not start, because it has no quiet uninstaller.
        /// </summary>
        public const string NoQuietUninstallerMessage =
            "The application has no quiet uninstaller, so its uninstaller was not started: it shows its own dialogs and waits for answers that an unattended run can not give. Run without /Q to use its own dialogs.";

        /// <summary>
        ///     True if a quiet run of the entry starts a quiet command: its quiet uninstall command, or winget.
        ///     False if the quiet run would fall back to the non-quiet uninstaller, which shows its own dialogs.
        /// </summary>
        public static bool HasQuietUninstaller(ApplicationUninstallerEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            return entry.QuietUninstallPossible ||
                   (entry.UninstallerKind == UninstallerType.Winget && !string.IsNullOrEmpty(entry.WingetProductCode)) ||
                   WingetFallback.IsPreferredPortable(entry);
        }

        /// <summary>
        ///     Start selected uninstaller type. If selected type is not available, fall back to the default.
        /// </summary>
        /// <param name="entry">Application to uninstall</param>
        /// <param name="silentIfAvailable">Choose quiet uninstaller if it's available.</param>
        /// <param name="simulate">If true, nothing will actually be uninstalled</param>
        /// <param name="safeMode">
        ///     If true, the uninstall command runs as it is registered. If false, a loud NSIS uninstaller runs
        ///     from a copy with the "_?=" argument, so that the process that BCU waits for is the one that
        ///     returns the real exit code. Use true for the retry after a normal run failed.
        ///     A quiet NSIS command that is only the silent switch runs from a copy in both cases.
        /// </param>
        /// <exception cref="IOException">Uninstaller returned error code.</exception>
        /// <exception cref="NoWayToUninstallException">There are no usable ways of uninstalling this entry </exception>
        /// <exception cref="FormatException">Exception while decoding or attempting to run the uninstaller command. </exception>
        public static Process RunUninstaller(this ApplicationUninstallerEntry entry, bool silentIfAvailable, bool simulate, bool safeMode = false)
        {
            return RunUninstaller(entry, silentIfAvailable, simulate, safeMode, true, out _);
        }

        /// <summary>
        ///     Start the uninstaller of the entry.
        /// </summary>
        /// <param name="allowWinget">
        ///     If false, no command that starts winget is used. Only the uninstall commands of the entry
        ///     that do not start winget are considered.
        /// </param>
        /// <param name="usedWinget">True if the started command is a winget command that BCU built.</param>
        /// <param name="allowPreferredWinget">
        ///     If true, the setting to prefer winget for portable packages can replace the registered command.
        ///     The caller must then evaluate the winget exit code and handle a refusal. Other callers show
        ///     the registered command to the user, so they must start that command.
        /// </param>
        /// <exception cref="IOException">Uninstaller returned error code.</exception>
        /// <exception cref="NoWayToUninstallException">There are no usable ways of uninstalling this entry </exception>
        /// <exception cref="FormatException">Exception while decoding or attempting to run the uninstaller command. </exception>
        /// <param name="quietOnly">
        ///     If true and a quiet run is asked for, the non-quiet uninstaller is not used as a fallback.
        ///     An entry that only has a non-quiet uninstaller then throws <see cref="NoWayToUninstallException" />.
        /// </param>
        internal static Process RunUninstaller(ApplicationUninstallerEntry entry, bool silentIfAvailable, bool simulate,
            bool safeMode, bool allowWinget, out bool usedWinget, bool allowPreferredWinget = false, bool quietOnly = false)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            usedWinget = false;
            try
            {
                ProcessStartInfo startInfo = null;
                string fallBack = null;
                var runNsisFromCopy = false;
                var copyIsRequired = false;

                if (allowWinget && entry.UninstallerKind == UninstallerType.Winget && !string.IsNullOrEmpty(entry.WingetProductCode))
                {
                    // Build the command from the product code instead of re-parsing the registered string
                    startInfo = CreateWingetStartInfo(entry, silentIfAvailable, () => ExecutableResolver(WingetPathResolver.FileName));
                    usedWinget = true;
                }
                else if (allowWinget && allowPreferredWinget && WingetFallback.IsPreferredPortable(entry) &&
                         TryCreateWingetStartInfoById(entry, silentIfAvailable, () => ExecutableResolver(WingetPathResolver.FileName), out startInfo))
                {
                    usedWinget = true;
                }
                else if (silentIfAvailable && entry.QuietUninstallPossible &&
                         (allowWinget || !WingetFallback.IsWingetCommand(entry.QuietUninstallString)))
                {
                    // Use supplied quiet uninstaller if any
                    try
                    {
                        startInfo = ProcessTools.SeparateArgsFromCommand(entry.QuietUninstallString).ToProcessStartInfo();
                        if (QuietUninstallerIsCLI(entry))
                        {
                            // Safe to minimize quiet command windows
                            startInfo.WindowStyle = ProcessWindowStyle.Minimized;
                        }

                        // A silent NSIS uninstaller also starts a copy of itself and exits at once with code 0.
                        // The plain command would then look like a finished uninstall, so the retry uses the copy as well.
                        runNsisFromCopy = entry.UninstallerKind == UninstallerType.Nsis &&
                                          IsNsisSilentSwitchOnly(startInfo.Arguments) &&
                                          CanRunNsisFromCopy(startInfo.FileName);
                        copyIsRequired = runNsisFromCopy;
                    }
                    catch (FormatException)
                    {
                        fallBack = entry.QuietUninstallString;
                    }
                }
                else if (entry.UninstallPossible &&
                         (allowWinget || !WingetFallback.IsWingetCommand(entry.UninstallString)))
                {
                    // The non-quiet uninstaller waits for answers in its own windows. Nobody gives them in an unattended run
                    if (quietOnly && silentIfAvailable)
                        throw new NoWayToUninstallException(NoQuietUninstallerMessage);

                    // Fall back to the non-quiet uninstaller
                    try
                    {
                        startInfo = ProcessTools.SeparateArgsFromCommand(entry.UninstallString).ToProcessStartInfo();

                        runNsisFromCopy = entry.UninstallerKind == UninstallerType.Nsis && !safeMode;
                    }
                    catch (FormatException)
                    {
                        fallBack = entry.UninstallString;
                    }
                }
                else
                {
                    // Cant do shit, capt'n
                    throw new NoWayToUninstallException();
                }

                // Checked here as well, so that no caller can start the deletion of a folder that is refused.
                // A winget command does not delete the folder as a whole.
                if (!usedWinget && SimpleDeleteGuard.GetRefusalReason(entry) is { } refusal)
                    throw new NoWayToUninstallException(refusal);

                if (startInfo != null)
                    ResolveBareWinget(startInfo, ExecutableResolver);

                if (simulate)
                {
                    Thread.Sleep(UninstallToolsGlobalConfig.SimulationDelay);
                    if (Debugger.IsAttached && new Random().Next(0, 2) == 0)
                        throw new IOException("Random failure for debugging");
                    return null;
                }

                if (fallBack != null)
                    return ProcessStarter(new ProcessStartInfo(fallBack) { UseShellExecute = true });

                if (startInfo != null)
                {
                    startInfo.UseShellExecute = true;
                    string copyFolder = null;
                    if (runNsisFromCopy)
                    {
                        try
                        {
                            copyFolder = UpdateNsisStartInfo(startInfo);
                        }
                        catch (Exception ex) when (copyIsRequired &&
                                                   ex is IOException or UnauthorizedAccessException)
                        {
                            throw new IOException(
                                "The NSIS uninstaller was not started, because it could not be copied to the temporary folder: " +
                                ex.Message, ex);
                        }
                    }
                    return StartAndCleanUpCopy(startInfo, copyFolder);
                }

                // Cant do shit, capt'n
                throw new NoWayToUninstallException();
            }
            catch (IOException)
            {
                throw;
            }
            catch (NoWayToUninstallException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException(ex.Message, ex);
            }
        }

        /// <summary>
        ///     Resolves a bare winget file name to a full path. Replaceable so that tests do not depend on the machine.
        /// </summary>
        internal static Func<string, string> ExecutableResolver { get; set; } = _ => WingetPathResolver.Resolve();

        /// <summary>
        ///     Starts the uninstall command. Replaceable so that tests do not start a real uninstaller.
        /// </summary>
        internal static Func<ProcessStartInfo, Process> ProcessStarter { get; set; } = Process.Start;

        /// <summary>
        ///     Replace a bare "winget" file name with the full path of winget.exe, so that the process
        ///     does not depend on how the shell resolves it. Other file names are not changed.
        /// </summary>
        /// <exception cref="NoWayToUninstallException">winget.exe could not be found.</exception>
        internal static void ResolveBareWinget(ProcessStartInfo startInfo, Func<string, string> resolve)
        {
            var fileName = startInfo.FileName;
            if (!string.Equals(fileName, "winget", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(fileName, "winget.exe", StringComparison.OrdinalIgnoreCase))
                return;

            var fullPath = resolve("winget.exe");
            if (string.IsNullOrEmpty(fullPath))
                throw new NoWayToUninstallException(Localisation.UninstallError_WingetNotFound);

            startInfo.FileName = fullPath;
        }

        /// <summary>
        ///     Start command for uninstalling a package that winget registered, using its product code.
        /// </summary>
        /// <exception cref="NoWayToUninstallException">winget.exe could not be found.</exception>
        internal static ProcessStartInfo CreateWingetStartInfo(ApplicationUninstallerEntry entry, bool silent,
            Func<string> resolveWinget)
        {
            var wingetPath = resolveWinget();
            if (string.IsNullOrEmpty(wingetPath))
                throw new NoWayToUninstallException(WingetStrings.Winget_Error_NotFound);

            var args = WingetUninstallCommand.Build(new WingetUninstallOptions
            {
                ProductCode = entry.WingetProductCode,
                Silent = silent,
                AcceptSourceAgreements = UninstallToolsGlobalConfig.WingetAcceptSourceAgreements
            });

            return new ProcessStartInfo(wingetPath, WingetUninstallCommand.ToCommandLine(args))
            {
                WindowStyle = silent ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal
            };
        }

        /// <summary>
        ///     Start command for uninstalling a package that winget knows, using its exact package id.
        /// </summary>
        /// <returns>
        ///     False if winget.exe could not be found, or the id can not be used as an argument. The entry
        ///     then keeps its own uninstaller.
        /// </returns>
        internal static bool TryCreateWingetStartInfoById(ApplicationUninstallerEntry entry, bool silent,
            Func<string> resolveWinget, out ProcessStartInfo startInfo)
        {
            startInfo = null;
            var wingetPath = resolveWinget();
            if (string.IsNullOrEmpty(wingetPath))
                return false;

            IReadOnlyList<string> args;
            try
            {
                args = BuildWingetArgumentsById(entry, silent);
            }
            catch (ArgumentException)
            {
                return false;
            }

            startInfo = new ProcessStartInfo(wingetPath, WingetUninstallCommand.ToCommandLine(args))
            {
                WindowStyle = silent ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal
            };
            return true;
        }

        private static IReadOnlyList<string> BuildWingetArgumentsById(ApplicationUninstallerEntry entry, bool silent)
        {
            return WingetUninstallCommand.Build(new WingetUninstallOptions
            {
                Id = entry.WingetId,
                Source = entry.WingetSource,
                Silent = silent,
                AcceptSourceAgreements = UninstallToolsGlobalConfig.WingetAcceptSourceAgreements
            });
        }

        public static bool QuietUninstallerIsCLI(this ApplicationUninstallerEntry entry)
        {
            if (!entry.QuietUninstallPossible) return false;
            switch (entry.UninstallerKind)
            {
                case UninstallerType.PowerShell:
                case UninstallerType.Steam:
                case UninstallerType.WindowsFeature:
                case UninstallerType.WindowsUpdate:
                case UninstallerType.StoreApp:
                case UninstallerType.Oculus:
                case UninstallerType.EpicGames:
                    return true;

                default:
                    return entry.QuietUninstallString.StartsWith("cmd ", StringComparison.OrdinalIgnoreCase) ||
                        entry.QuietUninstallString.Contains("cmd.exe", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        ///     Check if NSIS needs to be executed directly to get the return code. If yes, update the ProcessStartInfo
        ///     http://nsis.sourceforge.net/Docs/AppendixD.html#errorlevels
        /// </summary>
        /// <returns>
        ///     Folder that holds the copy of the uninstaller, to be deleted after the run. Null if the command was not changed.
        /// </returns>
        /// <summary>
        ///     Folder to pass to the NSIS copy as the original location. A drive root keeps its trailing backslash,
        ///     because "C:" would mean the current folder of that drive.
        /// </summary>
        internal static string GetNsisOriginalDirectory(string uninstallerFileName)
        {
            var parentDirectory = Path.GetDirectoryName(uninstallerFileName);
            if (string.IsNullOrEmpty(parentDirectory))
                return null;

            return string.Equals(parentDirectory, Path.GetPathRoot(parentDirectory), StringComparison.OrdinalIgnoreCase)
                ? parentDirectory
                : parentDirectory.TrimEnd('\\');
        }

        /// <summary>
        ///     Whether an NSIS uninstaller at this path can run from a temporary copy with the "_?=" argument.
        ///     The path must be absolute, so that the original folder is known. Non-standard uninstallers
        ///     that might pose problems are filtered out by their file and folder name.
        /// </summary>
        internal static bool CanRunNsisFromCopy(string uninstallerFileName)
        {
            if (string.IsNullOrWhiteSpace(uninstallerFileName))
                return false;

            try
            {
                if (!Path.IsPathFullyQualified(uninstallerFileName) ||
                    string.IsNullOrEmpty(GetNsisOriginalDirectory(uninstallerFileName)))
                    return false;

                var dirName = Path.GetFileName(Path.GetDirectoryName(uninstallerFileName));
                return Path.GetFileNameWithoutExtension(uninstallerFileName).Contains("uninst", StringComparison.InvariantCultureIgnoreCase)
                       && !string.Equals(dirName, "uninstall", StringComparison.InvariantCultureIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        internal static bool IsNsisSilentSwitchOnly(string arguments)
        {
            return string.Equals(arguments?.Trim(), NsisQuietUninstallStringGenerator.SilentSwitch, StringComparison.Ordinal);
        }

        internal static string UpdateNsisStartInfo(ProcessStartInfo startInfo)
        {
            var silent = IsNsisSilentSwitchOnly(startInfo.Arguments);
            // Only works reliably if uninstaller doesn't use any other Arguments already.
            if ((!string.IsNullOrEmpty(startInfo.Arguments) && !silent) || !CanRunNsisFromCopy(startInfo.FileName))
                return null;

            var originalDirectory = GetNsisOriginalDirectory(startInfo.FileName);

            // Every run gets its own folder, so that entries with similar names do not overwrite each other's copy
            var copyFolder = Path.Combine(NsisCopyRoot(), NsisCopyFolderPrefix + Guid.NewGuid().ToString("N").Substring(0, 12));
            var tempPath = Path.Combine(copyFolder, Path.GetFileName(startInfo.FileName));
            try
            {
                Directory.CreateDirectory(copyFolder);
                File.Copy(startInfo.FileName, tempPath, true);
            }
            catch
            {
                DeleteNsisCopyFolder(copyFolder);
                throw;
            }

            // NSIS needs "_?=" as the last argument and without quotes
            startInfo.Arguments = (silent ? NsisQuietUninstallStringGenerator.SilentSwitch + " " : string.Empty) + "_?=" + originalDirectory;
            startInfo.FileName = tempPath;
            return copyFolder;
        }

        private const string NsisCopyFolderPrefix = "BCU";

        /// <summary>
        ///     The folder that holds the copy folders. Replaceable so that tests do not share the temporary folder
        ///     with other processes.
        /// </summary>
        internal static Func<string> NsisCopyRoot { get; set; } = Path.GetTempPath;

        private static readonly Regex NsisCopyFolderName = new("^BCU[0-9a-f]{12}\\z", RegexOptions.CultureInvariant);

        private sealed record NsisCopy(string Folder, int ProcessId);

        private static readonly ConditionalWeakTable<Process, NsisCopy> CopyFolders = new();

        /// <summary>
        ///     Delete the copy of the NSIS uninstaller that the process runs from, if it has one. The exit event
        ///     does not fire for a process object that was disposed before the process ended, for example after
        ///     the process was stopped, so the caller that ends the run calls this as well.
        /// </summary>
        internal static void CleanUpNsisCopy(Process process)
        {
            if (process == null || !CopyFolders.TryGetValue(process, out var copy))
                return;

            // A process that is still running holds its file open, for example after a skip. The delete
            // then waits for the process to end. The waiter does not use the Process object, because the
            // caller disposes it.
            if (!DeleteNsisCopyFolder(copy.Folder) && Directory.Exists(copy.Folder))
                new Thread(() => DeleteNsisCopyFolderAfterExit(copy))
                {
                    Name = "NsisCopyCleanup",
                    IsBackground = true
                }.Start();
        }

        private static void DeleteNsisCopyFolderAfterExit(NsisCopy copy)
        {
            try
            {
                using var running = Process.GetProcessById(copy.ProcessId);
                running.WaitForExit();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
            {
                // The process is already gone
            }
            DeleteNsisCopyFolder(copy.Folder);
        }

        private static Process StartAndCleanUpCopy(ProcessStartInfo startInfo, string copyFolder)
        {
            if (copyFolder == null)
                return ProcessStarter(startInfo);

            Process process = null;
            try
            {
                process = ProcessStarter(startInfo);
            }
            finally
            {
                if (process == null)
                    DeleteNsisCopyFolder(copyFolder);
            }

            if (process == null)
                return null;

            CopyFolders.AddOrUpdate(process, new NsisCopy(copyFolder, process.Id));
            try
            {
                process.Exited += (_, _) => DeleteNsisCopyFolder(copyFolder);
                // Raises the event at once if the process has already exited
                process.EnableRaisingEvents = true;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                // Best effort, the copy stays in the temporary folder
                Trace.WriteLine("Could not watch the NSIS uninstaller copy for cleanup: " + ex.Message);
            }
            return process;
        }

        /// <summary>
        ///     Delete a folder made for a copy of an NSIS uninstaller. Only a folder of that kind directly in the temporary
        ///     folder is deleted. A locked file gets a few more tries, for example while a virus scanner still holds it.
        /// </summary>
        /// <returns>True if the folder does not exist afterwards.</returns>
        internal static bool DeleteNsisCopyFolder(string folder)
        {
            try
            {
                var full = Path.GetFullPath(folder).TrimEnd('\\', '/');
                var parent = Path.GetDirectoryName(full);
                if (parent == null || !NsisCopyFolderName.IsMatch(Path.GetFileName(full)) ||
                    !PathTools.PathsEqual(parent, NsisCopyRoot().TrimEnd('\\', '/')))
                    return false;

                for (var attempt = 0; attempt < 10; attempt++)
                {
                    try
                    {
                        if (Directory.Exists(full))
                            Directory.Delete(full, true);
                        return true;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        Thread.Sleep(300);
                    }
                }
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                Trace.WriteLine("Invalid NSIS copy folder: " + ex.Message);
            }
            return false;
        }

        /// <summary>
        ///     Uninstall using msiexec in selected mode. If no guid is present nothing is done and -1 is returned.
        /// </summary>
        /// <param name="entry">Application to uninstall</param>
        /// <param name="mode">Mode of the MsiExec run.</param>
        /// <param name="simulate">If true, nothing will be actually uninstalled</param>
        /// <exception cref="IOException">Uninstaller returned error code.</exception>
        /// <exception cref="NoWayToUninstallException">There are no usable ways of uninstalling this entry </exception>
        /// <exception cref="FormatException">Exception while decoding or attempting to run the uninstaller command. </exception>
        public static int UninstallUsingMsi(this ApplicationUninstallerEntry entry, MsiUninstallModes mode,
            bool simulate)
        {
            try
            {
                var uninstallPath = GetMsiString(entry.BundleProviderKey, mode);
                if (string.IsNullOrEmpty(uninstallPath))
                    return -1;

                var startInfo = ProcessTools.SeparateArgsFromCommand(uninstallPath).ToProcessStartInfo();
                startInfo.UseShellExecute = false;
                if (simulate)
                {
                    Thread.Sleep(UninstallToolsGlobalConfig.SimulationDelay);
                    return 0;
                }
                return startInfo.StartAndWait();
            }
            catch (IOException)
            {
                throw;
            }
            catch (NoWayToUninstallException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException(ex.Message, ex);
            }
        }

        internal static string GetMsiString(Guid bundleProviderKey, MsiUninstallModes mode)
        {
            if (bundleProviderKey == Guid.Empty) return string.Empty;

            switch (mode)
            {
                case MsiUninstallModes.InstallModify:
                    return $@"MsiExec.exe /I{bundleProviderKey:B}";

                case MsiUninstallModes.QuietUninstall:
                    return $@"MsiExec.exe /qb /X{bundleProviderKey:B} REBOOT=ReallySuppress /norestart";

                case MsiUninstallModes.Uninstall:
                    return $@"MsiExec.exe /X{bundleProviderKey:B}";

                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, @"Unknown mode");
            }
        }

        public static int Modify(this ApplicationUninstallerEntry entry, bool simulate)
        {
            try
            {
                if (string.IsNullOrEmpty(entry.ModifyPath)) return -1;

                var startInfo = ProcessTools.SeparateArgsFromCommand(entry.ModifyPath).ToProcessStartInfo();
                startInfo.UseShellExecute = false;
                if (simulate)
                {
                    Thread.Sleep(UninstallToolsGlobalConfig.SimulationDelay);
                    return 0;
                }
                return startInfo.StartAndWait();
            }
            catch (IOException)
            {
                throw;
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException(ex.Message, ex);
            }
        }
    }
}