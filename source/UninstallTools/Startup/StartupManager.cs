using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klocman.Tools;
using Microsoft.Win32.TaskScheduler;
using UninstallTools.Junk;
using UninstallTools.Properties;
using UninstallTools.Startup.Browser;
using UninstallTools.Startup.Normal;
using UninstallTools.Startup.Service;
using UninstallTools.Startup.Task;

namespace UninstallTools.Startup
{
    public static class StartupManager
    {
        static StartupManager()
        {
            Factories = new Dictionary<string, Func<IEnumerable<StartupEntryBase>>>
            {
                { Localisation.StartupEntries, StartupEntryFactory.GetStartupItems },
                { Localisation.Startup_ShortName_Task, TaskEntryFactory.GetTaskStartupEntries },
                { Localisation.Startup_Shortname_BrowserHelper, BrowserEntryFactory.GetBrowserHelpers },
                { Localisation.Startup_ShortName_Service, ServiceEntryFactory.GetServiceEntries }
            };
        }

        public static Dictionary<string, Func<IEnumerable<StartupEntryBase>>> Factories { get; }

        /// <summary>
        /// Fill in the ApplicationUninstallerEntry.StartupEntries property with a list of related StartupEntry objects.
        /// Old data is not cleared, only overwritten if necessary.
        /// </summary>
        /// <param name="allUninstallerEntries">Uninstaller entries to assign to</param>
        /// <param name="allStartupEntries">Startup entries to assign</param>
        public static void AssignStartupEntries(IEnumerable<ApplicationUninstallerEntry> allUninstallerEntries,
            IEnumerable<StartupEntryBase> allStartupEntries)
        {
            //if (startupEntries == null || uninstallers == null)
            //    return;

            var startups = allStartupEntries.ToList();
            var uninstallers = allUninstallerEntries.ToList();

            if (startups.Count == 0)
                return;

            var env = InstallLocationTrustEnvironment.Current;

            foreach (var uninstaller in uninstallers)
            {
                var instLoc = uninstaller.InstallLocation;
                var uninLoc = uninstaller.UninstallerLocation;
                bool? instLocTrusted = null;
                bool? uninLocOwned = null;

                var positives = startups.Where(startup =>
                {
                    if (startup.ProgramNameTrimmed?.Equals(uninstaller.DisplayNameTrimmed, StringComparison.OrdinalIgnoreCase) == true)
                        return true;

                    var command = startup.CommandFilePath;
                    if (command == null)
                        return false;

                    // The plain prefix test is cheap and rejects nearly all pairs, the segment test then rejects "App Pro" for "App"
                    if (!string.IsNullOrEmpty(instLoc) && command.StartsWith(instLoc, StringComparison.OrdinalIgnoreCase)
                        && PathTools.IsPathInsideInstallLocation(instLoc, command))
                    {
                        // A weak location (MSI or vendor layout like Google\Chrome) is accepted if it is below a program folder
                        // and neither shared by nature nor used by another application
                        instLocTrusted ??= uninstaller.IsInstallLocationValid() && IsLocationTrustedForStartup(uninstaller, instLoc, uninstallers, env);

                        // Don't assign if any application has a more specific location that holds the command (same depth is fine)
                        if (instLocTrusted.Value && !HasMoreSpecificLocation(uninstallers, uninstaller, instLoc, command))
                            return true;
                    }

                    // An uninstaller inside of the install location adds nothing: the trust of the location has decided
                    if (!string.IsNullOrEmpty(uninLoc) && command.StartsWith(uninLoc, StringComparison.OrdinalIgnoreCase)
                        && PathTools.IsPathInsideInstallLocation(uninLoc, command)
                        && !(PathTools.IsPathInsideInstallLocation(instLoc, uninLoc) && uninstaller.IsInstallLocationValid()))
                    {
                        // A shared uninstaller (MsiExec.exe in System32, a setup in Common Files) says nothing about its neighbours
                        uninLocOwned ??= !UninstallerFolderOwnership.IsSharedByNature(uninLoc, env)
                                         && !UninstallerFolderOwnership.IsUsedByOtherEntry(uninstaller, uninLoc, uninstallers);
                        return uninLocOwned.Value;
                    }

                    return false;
                }).ToList();

                if (positives.Count > 0)
                    uninstaller.StartupEntries = positives;
            }
        }

        private static bool IsLocationTrustedForStartup(ApplicationUninstallerEntry entry, string location,
            IEnumerable<ApplicationUninstallerEntry> all, InstallLocationTrustEnvironment env)
        {
            switch (entry.GetInstallLocationTrust())
            {
                case InstallLocationTrust.Strong:
                    return true;
                case InstallLocationTrust.Weak:
                    return env.ProgramRoots.Any(x => PathTools.IsPathInsideInstallLocation(x, location))
                           && !UninstallerFolderOwnership.IsSharedByNature(location, env)
                           && !UninstallerFolderOwnership.IsUsedByOtherEntry(entry, location, all);
                default:
                    return false;
            }
        }

        /// <summary>
        /// True if another application has its install location or its uninstaller inside of the location, and that folder holds the command.
        /// </summary>
        private static bool HasMoreSpecificLocation(IEnumerable<ApplicationUninstallerEntry> uninstallers, ApplicationUninstallerEntry owner,
            string location, string command)
        {
            return uninstallers.Where(x => !ReferenceEquals(x, owner))
                .SelectMany(x => new[] { x.InstallLocation, x.UninstallerLocation })
                .Any(x => PathTools.IsPathInsideInstallLocation(x, command)
                          && PathTools.IsPathInsideInstallLocation(location, x)
                          && !PathTools.PathsEqual(location, x));
        }

        /// <summary>
        /// Look for and return all of the startup items present on this computer.
        /// </summary>
        public static IEnumerable<StartupEntryBase> GetAllStartupItems()
        {
            return Factories.Values.Aggregate(Enumerable.Empty<StartupEntryBase>(),
                (result, factory) => result.Concat(factory()));
        }

        /// <summary>
        /// Open locations of the startup entries in respective applications. (regedit, win explorer, task scheduler)
        /// </summary>
        public static void OpenStartupEntryLocations(IEnumerable<StartupEntryBase> selection)
        {
            var startupEntryBases = selection as IList<StartupEntryBase> ?? selection.ToList();
            var regOpened = false;

            if (startupEntryBases.Any(x => x is TaskEntry))
                TaskService.Instance.StartSystemTaskSchedulerManager();

            var browserAddon = startupEntryBases.OfType<BrowserHelperEntry>().FirstOrDefault();
            if (browserAddon != null)
            {
                RegistryTools.OpenRegKeyInRegedit(browserAddon.FullLongName);
                regOpened = true;
            }

            foreach (var item in startupEntryBases)
            {
                if (item is StartupEntry s && s.IsRegKey)
                {
                    if (!regOpened)
                    {
                        RegistryTools.OpenRegKeyInRegedit(item.ParentLongName);
                        regOpened = true;
                    }
                }
                else
                {
                    var target = GetExplorerTarget(item);
                    if (target != null)
                        WindowsTools.OpenExplorerFocusedOnObject(target);
                }
            }
        }

        /// <summary>
        /// Get the file or folder to show in Explorer for a startup entry, or null if the entry has none.
        /// The long name is a path only for entries that are files (startup folder links). For a task or a service it is
        /// a name like "Service\Name", and Explorer opens an unrelated folder when it gets a path that does not exist.
        /// </summary>
        internal static string GetExplorerTarget(StartupEntryBase entry)
        {
            if (entry == null) return null;

            foreach (var path in new[] { entry.FullLongName, entry.CommandFilePath })
            {
                if (string.IsNullOrWhiteSpace(path)) continue;

                try
                {
                    if (Path.IsPathFullyQualified(path) && (File.Exists(path) || Directory.Exists(path)))
                        return path;
                }
                catch (ArgumentException)
                {
                    // Not a path at all
                }
            }

            return null;
        }
    }
}