/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Win32.TaskScheduler;

namespace UninstallTools.Junk
{
    /// <summary>Reads and deletes the tasks of the Task Scheduler of this computer.</summary>
    internal sealed class TaskSchedulerSource : ITaskSchedulerSource
    {
        /// <summary>Folders nested deeper than this are not read. The value is a configured limit, not a measurement.</summary>
        internal const int MaxFolderDepth = 16;

        public IReadOnlyList<ScheduledTaskData> ReadTasks()
        {
            var results = new List<ScheduledTaskData>();
            try
            {
                ReadFolder(TaskService.Instance.RootFolder, 0, results);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("Failed to read the Task Scheduler library, the results are not complete. Error: " + ex);
            }

            return results;
        }

        private static void ReadFolder(TaskFolder folder, int depth, List<ScheduledTaskData> results)
        {
            if (depth > 0 && ScheduledTaskRules.IsProtectedTaskPath(folder.Path))
                return;

            try
            {
                foreach (var task in folder.Tasks)
                {
                    try
                    {
                        results.Add(new ScheduledTaskData(task.Path, task.Xml));
                    }
                    catch (Exception ex)
                    {
                        // One task that cannot be read must not stop the scan of the other tasks
                        Trace.WriteLine("Failed to read a scheduled task: " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to read the tasks of the folder \"{folder.Path}\": {ex.Message}");
            }

            if (depth >= MaxFolderDepth)
                return;

            try
            {
                foreach (var subFolder in folder.SubFolders)
                    ReadFolder(subFolder, depth + 1, results);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to read the folders below \"{folder.Path}\": {ex.Message}");
            }
        }

        public string ReadTaskXml(string taskPath)
        {
            return TaskService.Instance.GetTask(taskPath)?.Xml;
        }

        public void DeleteTask(string taskPath)
        {
            var task = TaskService.Instance.GetTask(taskPath);
            task?.Folder.DeleteTask(task.Name, false);
        }
    }
}
