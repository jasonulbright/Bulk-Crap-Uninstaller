/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using Klocman.Tools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;
using UninstallTools.Properties;
using UninstallTools.Startup.Task;

namespace UninstallTools.Junk.Finders.Misc
{
    /// <summary>
    /// Finds tasks of the Task Scheduler, in every folder of the library, whose actions all start a program inside
    /// the install location or the uninstaller folder of an application that was uninstalled.
    /// </summary>
    public class ScheduledTaskScanner : JunkCreatorBase
    {
        private static readonly Lazy<string> WindowsDirectory = new(() => PathTools.GetWindowsDirectory().FullName);

        private Lazy<IReadOnlyList<ScheduledTaskData>> _tasks;

        /// <summary>The Task Scheduler of this computer if null.</summary>
        internal ITaskSchedulerSource Scheduler { get; set; }

        /// <summary>The folders that hold applications. The folders of the running system if null.</summary>
        internal InstallLocationTrustEnvironment TrustEnvironment { get; set; }

        /// <summary>
        /// Whether an application is still installed. An application without a registry key counts as installed.
        /// </summary>
        internal Func<ApplicationUninstallerEntry, bool> IsStillPresent { get; set; } = x => x.IsStillPresent();

        /// <summary>The user whose folders the per-user variables of a command name. The user of this process if null.</summary>
        internal TaskUserIdentity ScanningUser { get; set; }

        /// <summary>
        /// The caller states that no target is installed, so a target is not asked whether it is still present.
        /// A target that is made from a name and a folder has no registry key, and would count as installed.
        /// The other applications are still asked.
        /// </summary>
        internal bool TargetsAreNotInstalled { get; set; }

        public override string CategoryName => Localisation.Junk_Startup_GroupName;

        public override void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
            base.Setup(allUninstallers);

            Scheduler ??= new TaskSchedulerSource();
            // The library is read only when a target that is uninstalled and has a usable folder is scanned
            _tasks = new Lazy<IReadOnlyList<ScheduledTaskData>>(() => Scheduler.ReadTasks());
        }

        public override IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (_tasks == null || GetOwnedLocations(target) == null)
                return [];

            // The Startup scanner offers the tasks that are attached to the application as startup entries
            var attached = target.StartupEntries?.OfType<TaskEntry>().Select(x => x.TaskPath)
                .Where(x => !string.IsNullOrEmpty(x)).ToHashSet(StringComparer.OrdinalIgnoreCase);

            return FindMatches(target, _tasks.Value.Where(x => attached == null || !attached.Contains(x.Path)));
        }

        /// <summary>
        /// The folders whose programs are programs of the target, or null when nothing can be connected to the
        /// target: it is still installed, or it has no folder that belongs to it alone.
        /// </summary>
        private OwnedLocations GetOwnedLocations(ApplicationUninstallerEntry target)
        {
            if (target == null || (!TargetsAreNotInstalled && IsStillPresent(target)))
                return null;

            var env = TrustEnvironment ?? InstallLocationTrustEnvironment.Current;
            ICollection<ApplicationUninstallerEntry> all = AllUninstallers ?? [];

            string installLocation = null;
            if (target.GetInstallLocationTrust() == InstallLocationTrust.Strong
                && !FileAssociationScanner.IsSystemLocation(target.InstallLocation, WindowsDirectory.Value))
                installLocation = target.InstallLocation;

            // The same rules as for the uninstaller folder that is offered as a leftover
            string uninstallerLocation = null;
            var uninLoc = target.UninstallerLocation;
            if (!string.IsNullOrWhiteSpace(uninLoc)
                && env.ProgramRoots.Any(x => PathTools.IsPathInsideInstallLocation(x, uninLoc))
                && !UninstallerFolderOwnership.IsSharedByNature(uninLoc, env)
                && !CheckIfDirIsStillUsed(uninLoc, GetOtherInstallLocations(target))
                && !UninstallerFolderOwnership.IsUsedByOtherEntry(target, uninLoc, all))
                uninstallerLocation = uninLoc;

            return installLocation == null && uninstallerLocation == null ? null : new OwnedLocations(installLocation, uninstallerLocation);
        }

        internal IEnumerable<IJunkResult> FindMatches(ApplicationUninstallerEntry target, IEnumerable<ScheduledTaskData> tasks)
        {
            var results = new List<IJunkResult>();
            var owned = GetOwnedLocations(target);
            if (owned == null)
                return results;

            var others = (AllUninstallers ?? []).Where(x => x != null && !ReferenceEquals(x, target)).ToList();
            var installedOthers = new Dictionary<ApplicationUninstallerEntry, bool>();

            // The registry is asked only for an application whose folder holds the path
            bool IsInsideOtherApplication(string path) =>
                path != null && others.Any(x =>
                    (PathTools.IsPathInsideInstallLocation(x.InstallLocation, path) || PathTools.IsPathInsideInstallLocation(x.UninstallerLocation, path))
                    && (installedOthers.TryGetValue(x, out var installed) ? installed : installedOthers[x] = IsStillPresent(x)));

            foreach (var task in tasks)
            {
                if (task == null || ScheduledTaskRules.IsProtectedTaskPath(task.Path))
                    continue;

                var actions = ScheduledTaskRules.ReadActions(task.Xml, ScanningUser ?? TaskUserIdentity.Current);
                if (ScheduledTaskRules.GetProtectionReason(task.Path, actions) != null)
                    continue;

                var matches = actions.Select(x => Match(x, owned, IsInsideOtherApplication)).ToList();
                if (matches.Contains(ActionMatch.None))
                    continue;

                var junk = new ScheduledTaskJunk(task, actions, target, this, Scheduler ?? new TaskSchedulerSource());
                if (matches.Contains(ActionMatch.WorkingDirectory))
                {
                    junk.Confidence.Add(ConfidenceRecords.ScheduledTaskWorkingDirectoryOnly);
                }
                else
                {
                    junk.Confidence.Add(ConfidenceRecords.ExplicitConnection);
                    if (matches.All(x => x == ActionMatch.ProgramInInstallLocation))
                        junk.Confidence.Add(ConfidenceRecords.ScheduledTaskStartsProgramOfApplication);
                }

                results.Add(junk);
            }

            return results;
        }

        private static ActionMatch Match(ScheduledTaskAction action, OwnedLocations owned, Func<string, bool> isInsideOtherApplication)
        {
            if (isInsideOtherApplication(action.ProgramPath) || isInsideOtherApplication(action.WorkingDirectory))
                return ActionMatch.None;

            if (PathTools.IsPathInsideInstallLocation(owned.InstallLocation, action.ProgramPath))
                return ActionMatch.ProgramInInstallLocation;

            if (PathTools.IsPathInsideInstallLocation(owned.UninstallerLocation, action.ProgramPath))
                return ActionMatch.ProgramInUninstallerLocation;

            // The program is outside of the folders of the application, so nothing shows that the application owns it.
            // A program without a known full path is searched for in the system folders, and a program of Windows is shared
            if (action.ProgramPath == null || ScheduledTaskRules.IsSharedSystemProgram(action.ProgramPath))
                return ActionMatch.None;

            if (PathTools.IsPathInsideInstallLocation(owned.InstallLocation, action.WorkingDirectory)
                || PathTools.IsPathInsideInstallLocation(owned.UninstallerLocation, action.WorkingDirectory))
                return ActionMatch.WorkingDirectory;

            return ActionMatch.None;
        }

        private enum ActionMatch
        {
            None,
            WorkingDirectory,
            ProgramInUninstallerLocation,
            ProgramInInstallLocation
        }

        private sealed record OwnedLocations(string InstallLocation, string UninstallerLocation);
    }
}
