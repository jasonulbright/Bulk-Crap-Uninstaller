/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Klocman.Tools;
using Microsoft.Win32.TaskScheduler;
using UninstallTools.Junk;

namespace UninstallTools.Startup.Task
{
    public static class TaskEntryFactory
    {
        /// <summary>
        /// The program of an action as a startup entry holds it: the registered command with the variables
        /// expanded for the current user. The scan and the check before a delete both use it.
        /// </summary>
        /// <param name="runsAsCurrentUser">
        /// False for a task of another account (SYSTEM, a service account, a group). Windows expands a variable
        /// such as %LOCALAPPDATA% for that account, so a command with such a variable is returned as it is
        /// registered and matches no folder of the current user.
        /// </param>
        internal static string ExpandCommand(string registeredCommand, bool runsAsCurrentUser)
        {
            if (string.IsNullOrEmpty(registeredCommand))
                return string.Empty;

            var fileName = new ProcessStartCommand(registeredCommand, string.Empty).FileName ?? string.Empty;
            if (!runsAsCurrentUser && ScheduledTaskRules.HasPerUserVariable(fileName))
                return fileName;

            return System.Environment.ExpandEnvironmentVariables(fileName);
        }

        /// <summary>One action of a task that starts a program by a command line.</summary>
        /// <param name="CommandLine">The command with its arguments.</param>
        /// <param name="CommandFile">The program, see <see cref="ExpandCommand" />.</param>
        /// <param name="TaskActionCount">The number of actions of the task, with those that start no program.</param>
        internal sealed record TaskStartupAction(string CommandLine, string CommandFile, int TaskActionCount);

        /// <summary>
        /// The actions of a task that become startup entries. Empty when the XML cannot be read.
        /// </summary>
        /// <param name="currentUser">The user whose folders the per-user variables are expanded to.</param>
        internal static IReadOnlyList<TaskStartupAction> ReadStartupActions(string taskXml, TaskUserIdentity currentUser)
        {
            var results = new List<TaskStartupAction>();
            XNamespace xmlNamespace;
            XElement actionRoot;

            try
            {
                var rootElement = XDocument.Parse(taskXml).Root;
                xmlNamespace = rootElement?.Name.Namespace ?? XNamespace.None;
                actionRoot = rootElement?.Element(xmlNamespace + "Actions");
            }
            catch
            {
                return results;
            }

            if (actionRoot == null || actionRoot.IsEmpty || xmlNamespace == XNamespace.None) return results;

            var runsAsCurrentUser = ScheduledTaskRules.RunsAsUser(taskXml, currentUser);
            var actionElements = actionRoot.Elements().ToList();
            foreach (var actionElement in actionElements)
            {
                var command = actionElement.Element(xmlNamespace + "Command");

                if (string.IsNullOrEmpty(command?.Value)) continue;

                var arguments = actionElement.Element(xmlNamespace + "Arguments");
                var cmdCommand = new ProcessStartCommand(command.Value, arguments?.Value ?? string.Empty);
                results.Add(new TaskStartupAction(cmdCommand.ToCommandLine(), ExpandCommand(command.Value, runsAsCurrentUser), actionElements.Count));
            }

            return results;
        }

        public static IEnumerable<TaskEntry> GetTaskStartupEntries()
        {
            TaskCollection tasks;
            try { tasks = TaskService.Instance.RootFolder.Tasks; }
            catch { yield break; }

            foreach (var task in tasks)
            {
                string xml;
                try { xml = task.Xml; }
                catch { continue; }

                foreach (var action in ReadStartupActions(xml, TaskUserIdentity.Current))
                    yield return new TaskEntry(task.Name, action.CommandLine, action.CommandFile, task, action.TaskActionCount);
            }
        }
    }
}