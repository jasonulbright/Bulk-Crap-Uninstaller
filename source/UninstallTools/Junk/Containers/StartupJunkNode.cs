/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UninstallTools.Junk.Confidence;
using UninstallTools.Properties;
using UninstallTools.Startup;
using UninstallTools.Startup.Normal;
using UninstallTools.Startup.Task;

namespace UninstallTools.Junk.Containers
{
    public class StartupJunkNode : JunkResultBase
    {
        public static readonly ConfidenceRecord ConfidenceStartupIsRunOnce = new(-5, Localisation.Confidence_Startup_IsRunOnce);

        public static readonly ConfidenceRecord ConfidenceStartupMatched = new(6, Localisation.Confidence_Startup_StartupMatched);

        internal StartupEntryBase Entry { get; }

        public override void Backup(string backupDirectory)
        {
            if (Entry is ITaskStartupEntry task && !IsTaskStillOfApplication(task))
                return;

            var p = Path.Combine(CreateBackupDirectory(backupDirectory), "Startup");
            Directory.CreateDirectory(p);
            Entry.CreateBackup(p);
        }

        public override void Delete()
        {
            if (Entry is ITaskStartupEntry task && !IsTaskStillOfApplication(task))
                return;

            Entry.Delete();
        }

        /// <summary>
        /// A task is deleted as a whole, and it can change between the scan and the delete: the uninstaller runs
        /// in between. The task is read again here. False when the task is gone. Throws, so that the task is kept,
        /// when the number of its actions is not the number that the scan offered, when an action starts no
        /// program by a command line or starts a shared program of Windows, and when an action starts a program
        /// that is not a startup entry of the application for this task.
        /// </summary>
        /// <remarks>
        /// The check and the delete are two calls to the Task Scheduler. A change of the task between them is not
        /// seen: the Task Scheduler has no call that deletes a task only when it is unchanged.
        /// </remarks>
        private bool IsTaskStillOfApplication(ITaskStartupEntry task)
        {
            var path = task.TaskPath;
            if (string.IsNullOrEmpty(path))
                throw new InvalidOperationException("A scheduled task without a path is not removed.");

            var xml = task.ReadCurrentTaskXml();
            if (xml == null)
                return false;

            var reason = GetTaskChangeReason(task, path, ScheduledTaskRules.ReadActions(xml),
                ScheduledTaskRules.RunsAsUser(xml, TaskUserIdentity.Current));
            if (reason != null)
                throw new InvalidOperationException($"The scheduled task \"{path}\" is not removed: {reason}.");

            return true;
        }

        private string GetTaskChangeReason(ITaskStartupEntry task, string path, IReadOnlyList<ScheduledTaskAction> actions,
            bool runsAsCurrentUser)
        {
            if (actions == null || actions.Count == 0)
                return "the task has no action that can be checked";

            if (actions.Count != task.TaskActionCount)
                return $"the task had {task.TaskActionCount} action(s) at the scan and has {actions.Count} now";

            var reason = ScheduledTaskRules.GetProtectionReason(path, actions);
            if (reason != null)
                return reason;

            var programsOfApplication = (Application?.StartupEntries ?? Enumerable.Empty<StartupEntryBase>())
                .Append(Entry)
                .Where(x => x is ITaskStartupEntry other && string.Equals(other.TaskPath, path, StringComparison.OrdinalIgnoreCase))
                .Select(x => NormalizeProgram(x.CommandFilePath))
                .Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var action in actions)
            {
                // The same text as the scan made: TaskEntryFactory expands the variables for the current user,
                // and only for a task that runs as the current user
                var program = NormalizeProgram(TaskEntryFactory.ExpandCommand(action.Command, runsAsCurrentUser));
                if (program.Length == 0 || !programsOfApplication.Contains(program))
                    return $"the task now starts \"{action.Command}\", which the scan did not match to the application";

                if (ScheduledTaskRules.IsSharedSystemProgram(program))
                    return $"the task starts the shared program \"{action.Command}\"";
            }

            return null;
        }

        private static string NormalizeProgram(string program) => program?.Trim().Trim('"').Trim() ?? string.Empty;

        public override void Open()
        {
            StartupManager.OpenStartupEntryLocations(new[] { Entry });
        }

        public override string GetDisplayName()
        {
            return Entry.ToString();
        }

        public StartupJunkNode(StartupEntryBase entry, ApplicationUninstallerEntry application, IJunkCreator source) 
            : base(application, source)
        {
            Entry = entry ?? throw new ArgumentNullException(nameof(entry));

            Confidence.Add(ConfidenceStartupMatched);

            if (entry is StartupEntry normalStartupEntry && normalStartupEntry.IsRunOnce)
            {
                // If the entry is RunOnce, give it some negative points to keep it out of automatic removal.
                // It might be used to clean up after uninstall on next boot.
                Confidence.Add(ConfidenceStartupIsRunOnce);
            }
        }
    }
}