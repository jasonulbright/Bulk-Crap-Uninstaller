/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using Microsoft.Win32.TaskScheduler;
using UninstallTools.Properties;

namespace UninstallTools.Startup.Task
{
    /// <summary>A startup entry that is one action of a scheduled task.</summary>
    internal interface ITaskStartupEntry
    {
        /// <summary>Full path of the task in the library, or null when it cannot be read.</summary>
        string TaskPath { get; }

        /// <summary>The number of actions of the task, with the actions that start no program by a command line.</summary>
        int TaskActionCount { get; }

        /// <summary>The registration XML of the task as it is now, read again from the Task Scheduler. Null when the task is gone.</summary>
        string ReadCurrentTaskXml();
    }

    public sealed class TaskEntry : StartupEntryBase, ITaskStartupEntry
    {
        internal TaskEntry(string name, string command, string commandFilename, Microsoft.Win32.TaskScheduler.Task task, int taskActionCount)
        {
            TaskActionCount = taskActionCount;
            ProgramName = name;
            Command = command;
            CommandFilePath = commandFilename;
            SourceTask = task;

            ParentLongName = Localisation.Startup_ShortName_Task + task.Path;
            EntryLongName = task.Name;

            FillInformationFromFile(CommandFilePath);
        }

        private Microsoft.Win32.TaskScheduler.Task SourceTask { get; }

        /// <inheritdoc cref="ITaskStartupEntry.TaskActionCount" />
        public int TaskActionCount { get; }

        /// <summary>Full path of the task in the library, or null when it cannot be read.</summary>
        public string TaskPath
        {
            get
            {
                try { return SourceTask.Path; }
                catch (SystemException) { return null; }
            }
        }

        string ITaskStartupEntry.ReadCurrentTaskXml()
        {
            var path = TaskPath;
            return string.IsNullOrEmpty(path) ? null : new Junk.TaskSchedulerSource().ReadTaskXml(path);
        }

        /// <summary>
        ///     Reads the state of the task. Returns null when the state cannot be read. <see cref="Disabled" /> gives
        ///     false in that case, so a caller that must tell the two cases apart uses this method.
        /// </summary>
        public bool? TryReadDisabled()
        {
            try { return !SourceTask.Enabled; }
            catch (FileNotFoundException) { }
            catch (InvalidCastException) { }
            catch (System.Runtime.InteropServices.COMException) { }
            return null;
        }

        public override bool Disabled
        {
            get
            {
                try { return !SourceTask.Enabled; }
                catch (FileNotFoundException) { }
                catch (InvalidCastException) { }
                catch (System.Runtime.InteropServices.COMException) { }
                // If it's impossible to check disabled state, assume not disabled
                return false;
            }
            set
            {
                try
                {
                    SourceTask.Enabled = !value;
                }
                catch (Exception e)
                {
                    UninstallToolsGlobalConfig.ReportError(e);
                }
            }
        }

        public override string ParentShortName
        {
            get { return Localisation.Startup_ShortName_Task; }
            protected set { }
        }

        public override void Delete()
        {
            SourceTask.Folder.DeleteTask(SourceTask.Name, false);
        }

        public override bool StillExists()
        {
            return TaskService.Instance.FindTask(SourceTask.Name) != null;
        }

        public override void CreateBackup(string backupPath)
        {
            File.WriteAllText(
                Path.Combine(backupPath, Localisation.Startup_ShortName_Task + " - " + EntryLongName + ".xml"),
                SourceTask.Xml);
        }
    }
}