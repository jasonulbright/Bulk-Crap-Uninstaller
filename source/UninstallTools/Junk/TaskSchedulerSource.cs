/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Win32.TaskScheduler;

namespace UninstallTools.Junk
{
    /// <summary>
    /// Reads and deletes the tasks of the Task Scheduler of this computer. Every call makes its own connection
    /// and releases it with the folders and tasks that it read.
    /// </summary>
    internal sealed class TaskSchedulerSource : ITaskSchedulerSource
    {
        /// <summary>Folders nested deeper than this are not read. The value is a configured limit, not a measurement.</summary>
        internal const int MaxFolderDepth = 16;

        public IReadOnlyList<ScheduledTaskData> ReadTasks()
        {
            var results = new List<ScheduledTaskData>();
            try
            {
                using var service = new TaskService();
                using var root = service.RootFolder;
                ReadFolder(root, 0, results);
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
                using var tasks = folder.Tasks;
                foreach (var task in tasks)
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
                    finally
                    {
                        task.Dispose();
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
                using var subFolders = folder.SubFolders;
                foreach (var subFolder in subFolders)
                {
                    using (subFolder)
                        ReadFolder(subFolder, depth + 1, results);
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Failed to read the folders below \"{folder.Path}\": {ex.Message}");
            }
        }

        public string ReadTaskXml(string taskPath)
        {
            using var service = new TaskService();
            using var task = service.GetTask(taskPath);
            return task?.Xml;
        }

        public void DeleteTask(string taskPath)
        {
            using var service = new TaskService();
            using var task = service.GetTask(taskPath);
            if (task == null)
                return;

            using var folder = task.Folder;
            folder.DeleteTask(task.Name, false);
        }
    }
}
