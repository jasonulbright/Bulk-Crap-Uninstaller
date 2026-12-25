/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Klocman.Tools;

namespace UninstallTools.Junk
{
    /// <summary>The part of the Task Scheduler that the leftover scan uses. Tests supply tasks built in code.</summary>
    internal interface ITaskSchedulerSource
    {
        /// <summary>
        /// Every registered task of every folder of the library, except the tasks below a protected folder
        /// (see <see cref="ScheduledTaskRules.IsProtectedTaskPath" />).
        /// </summary>
        IReadOnlyList<ScheduledTaskData> ReadTasks();

        /// <summary>The XML of the task as it is registered now, or null when the task does not exist.</summary>
        string ReadTaskXml(string taskPath);

        void DeleteTask(string taskPath);
    }

    /// <param name="Path">Full path of the task in the library, for example "\Vendor\Updater".</param>
    /// <param name="Xml">The registration XML of the task.</param>
    internal sealed record ScheduledTaskData(string Path, string Xml);

    /// <param name="IsExec">False for an action that starts no program by a command line (a COM handler, a message, an e-mail).</param>
    /// <param name="Command">The command of the action as it is registered.</param>
    /// <param name="ProgramPath">Full path of the program that the command names, or null when the command does not hold one.</param>
    /// <param name="WorkingDirectory">Full path of the working directory, or null.</param>
    public sealed record ScheduledTaskAction(bool IsExec, string Command, string ProgramPath, string WorkingDirectory);

    /// <summary>
    /// Rules that decide which scheduled tasks can be offered as leftovers. Text rules only: nothing here reads the
    /// Task Scheduler, the registry or the file system.
    /// </summary>
    public static class ScheduledTaskRules
    {
        /// <summary>Tasks below this folder belong to Windows and are never offered.</summary>
        public const string WindowsTaskFolder = @"\Microsoft\Windows";

        /// <summary>
        /// Programs of Windows that run something else: a script, a library, a package or another command line.
        /// A task that starts one of them is not a task of the program named in the arguments.
        /// </summary>
        private static readonly HashSet<string> SharedProgramNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "cmd", "powershell", "powershell_ise", "pwsh", "rundll32", "regsvr32", "wscript", "cscript", "mshta",
            "msiexec", "explorer", "schtasks", "conhost", "svchost", "dllhost", "taskhostw", "forfiles", "wmic",
            "reg", "regedit", "sc", "net", "bitsadmin", "certutil", "msbuild", "installutil", "control", "start"
        };

        /// <summary>
        /// Variables with a different value for each user. A task can run as another user, so a command that holds
        /// one of them names a different file than the text expanded for the current user.
        /// </summary>
        private static readonly string[] PerUserVariables =
        {
            "%LOCALAPPDATA%", "%APPDATA%", "%USERPROFILE%", "%HOMEPATH%", "%HOMEDRIVE%", "%TEMP%", "%TMP%", "%USERNAME%",
            "%ONEDRIVE%"
        };

        private static readonly Lazy<string> WindowsDirectory = new(() => PathTools.GetWindowsDirectory().FullName);

        /// <summary>True for a path that is not a full task path, and for a task at or below the folder of Windows.</summary>
        public static bool IsProtectedTaskPath(string taskPath)
        {
            var path = taskPath?.Trim().Replace('/', '\\');
            if (string.IsNullOrEmpty(path) || path[0] != '\\' || path.TrimEnd('\\').Length == 0)
                return true;

            var segments = path.Split('\\', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray();
            // "." and ".." are not names of the library, a path with one of them is not judged
            if (segments.Any(x => x.Length == 0 || x == "." || x == ".."))
                return true;

            return segments.Length >= 2
                   && segments[0].Equals("Microsoft", StringComparison.OrdinalIgnoreCase)
                   && segments[1].Equals("Windows", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// True if the program is a shared program of Windows: a file inside the Windows directory, or a file with
        /// the name of a program that runs something else, wherever it is. Also true when the path cannot be judged.
        /// </summary>
        public static bool IsSharedSystemProgram(string programPath) => IsSharedSystemProgram(programPath, WindowsDirectory.Value);

        internal static bool IsSharedSystemProgram(string programPath, string windowsDirectory)
        {
            if (string.IsNullOrWhiteSpace(programPath))
                return true;

            string name;
            try
            {
                name = Path.GetFileName(programPath.Trim().Trim('"').Trim());
            }
            catch (SystemException)
            {
                return true;
            }

            if (string.IsNullOrEmpty(name))
                return true;

            if (SharedProgramNames.Contains(name) || SharedProgramNames.Contains(Path.GetFileNameWithoutExtension(name)))
                return true;

            return PathTools.IsPathAtOrInside(windowsDirectory, programPath);
        }

        /// <summary>
        /// The reason why the task must never be removed whatever a scanner returned, or null: a task of Windows,
        /// a task without an action, an action that starts no program by a command line, or an action that starts a
        /// shared program of Windows.
        /// </summary>
        public static string GetProtectionReason(string taskPath, IReadOnlyCollection<ScheduledTaskAction> actions)
        {
            if (IsProtectedTaskPath(taskPath))
                return "is a task of Windows or has no valid path";

            if (actions == null || actions.Count == 0)
                return "the task has no action that can be checked";

            foreach (var action in actions)
            {
                if (!action.IsExec)
                    return "the task has an action that starts no program by a command line";

                if (IsSharedSystemProgram(action.ProgramPath ?? action.Command))
                    return $"the task starts the shared program \"{action.Command}\"";
            }

            return null;
        }

        /// <summary>
        /// Read the actions from the registration XML of a task. Returns null when the XML cannot be read,
        /// so that such a task is never offered.
        /// </summary>
        public static IReadOnlyList<ScheduledTaskAction> ReadActions(string taskXml)
        {
            if (string.IsNullOrWhiteSpace(taskXml))
                return null;

            try
            {
                var root = XDocument.Parse(taskXml).Root;
                if (root == null || root.Name.LocalName != "Task")
                    return null;

                var ns = root.Name.Namespace;
                var actionRoots = root.Elements(ns + "Actions").ToList();
                if (actionRoots.Count != 1)
                    return null;

                var actions = new List<ScheduledTaskAction>();
                foreach (var element in actionRoots[0].Elements())
                {
                    if (element.Name != ns + "Exec")
                    {
                        actions.Add(new ScheduledTaskAction(false, element.Name.LocalName, null, null));
                        continue;
                    }

                    var command = element.Element(ns + "Command")?.Value;
                    var workingDirectory = element.Element(ns + "WorkingDirectory")?.Value;
                    actions.Add(new ScheduledTaskAction(true, command ?? string.Empty, ResolveFullPath(command),
                        ResolveFullPath(workingDirectory)));
                }

                return actions;
            }
            catch (XmlException)
            {
                return null;
            }
        }

        /// <summary>
        /// The full path that the text names, or null. Null for a relative path: the Task Scheduler searches for such
        /// a program in the system folders and in the search path, not in the folder of an application. Null also
        /// for a text with a variable that differs for each user or that is not defined.
        /// </summary>
        internal static string ResolveFullPath(string text)
        {
            var value = text?.Trim().Trim('"').Trim();
            if (string.IsNullOrEmpty(value))
                return null;

            if (PerUserVariables.Any(x => value.Contains(x, StringComparison.OrdinalIgnoreCase)))
                return null;

            try
            {
                value = Environment.ExpandEnvironmentVariables(value);
                if (value.Contains('%') || value.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathFullyQualified(value))
                    return null;

                // A device path or an alternate data stream is not the path of a program file
                if (value.StartsWith(@"\\?\", StringComparison.Ordinal) || value.StartsWith(@"\\.\", StringComparison.Ordinal)
                    || value.IndexOf(':', 2) >= 0)
                    return null;

                return Path.GetFullPath(value);
            }
            catch (SystemException)
            {
                return null;
            }
        }
    }
}
