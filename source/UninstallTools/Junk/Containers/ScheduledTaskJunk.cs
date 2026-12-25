/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace UninstallTools.Junk.Containers
{
    /// <summary>
    /// A task of the Task Scheduler that starts a program of an application that was uninstalled.
    /// </summary>
    public class ScheduledTaskJunk : JunkResultBase
    {
        private readonly ITaskSchedulerSource _scheduler;
        private readonly string _taskXml;

        /// <summary>Full path of the task in the library, for example "\Vendor\Updater".</summary>
        public string TaskPath { get; }

        /// <summary>The actions of the task as they were read by the scan.</summary>
        public IReadOnlyList<ScheduledTaskAction> Actions { get; }

        internal ScheduledTaskJunk(ScheduledTaskData task, IReadOnlyList<ScheduledTaskAction> actions,
            ApplicationUninstallerEntry application, IJunkCreator source, ITaskSchedulerSource scheduler) : base(application, source)
        {
            ArgumentNullException.ThrowIfNull(task);
            if (string.IsNullOrWhiteSpace(task.Path))
                throw new ArgumentException(@"The task has no path", nameof(task));

            TaskPath = task.Path;
            _taskXml = task.Xml;
            Actions = actions ?? [];
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        }

        /// <summary>The name of the file that <see cref="Backup" /> writes. It differs for every task path.</summary>
        internal string GetBackupFileName() => RegistryBackupFile.CreateFileName(TaskPath, extension: ".xml");

        /// <summary>
        /// Write the registration XML of the task to a file. The task can be registered again from that file
        /// with "schtasks /Create /XML".
        /// </summary>
        public override void Backup(string backupDirectory)
        {
            var xml = ReadUnchangedXml();
            if (xml == null)
                return;

            var directory = Path.Combine(CreateBackupDirectory(backupDirectory), "ScheduledTasks");
            Directory.CreateDirectory(directory);
            var path = RegistryBackupFile.Write(directory, GetBackupFileName(), file =>
            {
                // The Task Scheduler exports and imports this encoding
                File.WriteAllText(file, xml, Encoding.Unicode);
                return true;
            });
            if (path == null)
                throw new IOException($"Cannot create a backup of the scheduled task \"{TaskPath}\".");
        }

        public override void Delete()
        {
            if (ReadUnchangedXml() == null)
                return;

            _scheduler.DeleteTask(TaskPath);
        }

        /// <summary>
        /// The XML of the task, or null when the task is gone. Throws when the task is protected, or was changed
        /// after the scan: its actions were judged from the XML that the scan read, and a task registered again
        /// under the same path can belong to something else.
        /// </summary>
        private string ReadUnchangedXml()
        {
            var reason = ScheduledTaskRules.GetProtectionReason(TaskPath, Actions);
            if (reason != null)
                throw new InvalidOperationException($"The scheduled task \"{TaskPath}\" is not removed: {reason}.");

            var current = _scheduler.ReadTaskXml(TaskPath);
            if (current == null)
                return null;

            if (!string.Equals(current, _taskXml, StringComparison.Ordinal))
                throw new InvalidOperationException($"The scheduled task \"{TaskPath}\" was changed after the scan and is not removed.");

            return current;
        }

        public override void Open()
        {
            Process.Start(new ProcessStartInfo("taskschd.msc") { UseShellExecute = true })?.Dispose();
        }

        public override string GetDisplayName()
        {
            return "Task Scheduler" + TaskPath;
        }
    }
}
