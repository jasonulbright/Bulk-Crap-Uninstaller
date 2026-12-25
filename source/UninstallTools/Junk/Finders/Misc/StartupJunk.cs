/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using UninstallTools.Junk.Containers;
using UninstallTools.Properties;
using UninstallTools.Startup;
using UninstallTools.Startup.Task;

namespace UninstallTools.Junk.Finders.Misc
{
    public sealed class StartupJunk : IJunkCreator
    {
        public void Setup(ICollection<ApplicationUninstallerEntry> allUninstallers)
        {
        }

        public string CategoryName => Localisation.Junk_Startup_GroupName;

        public IEnumerable<IJunkResult> FindJunk(ApplicationUninstallerEntry target)
        {
            if (target.StartupEntries == null)
                return Enumerable.Empty<IJunkResult>();

            var existing = target.StartupEntries.Where(x => x.StillExists()).ToList();
            return existing.Where(x => x is not ITaskStartupEntry task || IsWholeTaskOfTarget(task, existing))
                .Select(x => (IJunkResult)new StartupJunkNode(x, target, this)).ToList();
        }

        /// <summary>
        /// A scheduled task is deleted as a whole, but a startup entry is only one of its actions. True when every
        /// action of the task is a startup entry of the application and none of them starts a shared program of
        /// Windows. A task that also runs something else is not a leftover of the application.
        /// </summary>
        internal static bool IsWholeTaskOfTarget(ITaskStartupEntry task, IReadOnlyCollection<StartupEntryBase> entriesOfTarget)
        {
            var path = task.TaskPath;
            if (string.IsNullOrEmpty(path) || task.TaskActionCount < 1)
                return false;

            // The same entry can be attached two times when two uninstall entries of one application are merged
            var actionsOfTarget = entriesOfTarget
                .Where(x => x is ITaskStartupEntry other && string.Equals(other.TaskPath, path, StringComparison.OrdinalIgnoreCase))
                .Distinct(ReferenceEqualityComparer.Instance).Cast<StartupEntryBase>().ToList();

            return actionsOfTarget.Count == task.TaskActionCount
                   && actionsOfTarget.All(x => !ScheduledTaskRules.IsSharedSystemProgram(x.CommandFilePath));
        }
    }
}