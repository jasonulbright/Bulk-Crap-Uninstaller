/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Klocman.Tools;
using Microsoft.Win32.TaskScheduler;

namespace UninstallTools.Startup.Task
{
    public static class TaskEntryFactory
    {
        /// <summary>
        /// The program of an action as a startup entry holds it: the registered command with the variables
        /// expanded for the current user. The scan and the check before a delete both use it.
        /// </summary>
        internal static string ExpandCommand(string registeredCommand)
        {
            if (string.IsNullOrEmpty(registeredCommand))
                return string.Empty;

            return System.Environment.ExpandEnvironmentVariables(new ProcessStartCommand(registeredCommand, string.Empty).FileName ?? string.Empty);
        }

        public static IEnumerable<TaskEntry> GetTaskStartupEntries()
        {
            TaskCollection tasks;
            try { tasks = TaskService.Instance.RootFolder.Tasks; }
            catch { yield break; }

            foreach (var task in tasks)
            {
                XNamespace xmlNamespace;
                XElement actionRoot;

                try
                {
                    var rootElement = XDocument.Parse(task.Xml).Root;
                    xmlNamespace = rootElement?.Name.Namespace ?? XNamespace.None;
                    actionRoot = rootElement?.Element(xmlNamespace + "Actions");
                }
                catch
                {
                    continue;
                }

                if (actionRoot == null || actionRoot.IsEmpty || xmlNamespace == XNamespace.None) continue;

                var actionElements = actionRoot.Elements().ToList();
                foreach (var actionElement in actionElements)
                {
                    var command = actionElement.Element(xmlNamespace + "Command");

                    if (string.IsNullOrEmpty(command?.Value)) continue;

                    var arguments = actionElement.Element(xmlNamespace + "Arguments");
                    var cmdCommand = new ProcessStartCommand(command.Value, arguments?.Value ?? string.Empty);
                    var commandFile = ExpandCommand(command.Value);

                    yield return new TaskEntry(task.Name, cmdCommand.ToCommandLine(), commandFile, task, actionElements.Count);
                }
            }
        }
    }
}