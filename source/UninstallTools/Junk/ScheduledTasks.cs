/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Principal;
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
    /// The user whose applications are scanned: the user that runs the scan. A variable such as %LOCALAPPDATA%
    /// in the command of a task names a folder of this user only when the task runs as this user.
    /// </summary>
    internal sealed class TaskUserIdentity
    {
        private static readonly Lazy<TaskUserIdentity> CurrentLazy = new(ReadCurrent);

        private readonly Func<string, string> _accountToSid;

        /// <param name="sid">The security identifier of the user, for example "S-1-5-21-1-2-3-1001".</param>
        /// <param name="name">The account name with its domain or computer, for example "CONTOSO\user".</param>
        /// <param name="accountToSid">
        /// Gets the security identifier of an account name, or null when the name is not known. Used for a name
        /// that is written in another form than <paramref name="name" />. No name is looked up if null.
        /// </param>
        public TaskUserIdentity(string sid, string name, Func<string, string> accountToSid = null)
        {
            Sid = sid;
            Name = name;
            _accountToSid = accountToSid;
        }

        public string Sid { get; }

        public string Name { get; }

        /// <summary>The user of this process. Tests pass their own identity to the rules.</summary>
        public static TaskUserIdentity Current => CurrentLazy.Value;

        private static TaskUserIdentity ReadCurrent()
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                return new TaskUserIdentity(identity.User?.Value, identity.Name, TranslateAccount);
            }
            catch (SystemException)
            {
                // Without an identity no task is a task of the scanning user
                return new TaskUserIdentity(null, null);
            }
        }

        private static string TranslateAccount(string account)
        {
            try
            {
                return (new NTAccount(account).Translate(typeof(SecurityIdentifier)) as SecurityIdentifier)?.Value;
            }
            catch (SystemException)
            {
                return null;
            }
        }

        /// <summary>
        /// True if the user id of a task principal names this user. The Task Scheduler writes a security
        /// identifier or an account name. False for an empty id and for a name that cannot be resolved.
        /// </summary>
        public bool Is(string userId)
        {
            var id = userId?.Trim();
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(Sid))
                return false;

            if (id.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase))
                return id.Equals(Sid, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(Name) && id.Equals(Name, StringComparison.OrdinalIgnoreCase))
                return true;

            return string.Equals(_accountToSid?.Invoke(id), Sid, StringComparison.OrdinalIgnoreCase);
        }
    }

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
        /// Variables with a different value for each user. A task can run as another user (SYSTEM, a service
        /// account, a group), and then a command that holds one of them names a different file than the text
        /// expanded for the user that runs the scan.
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

        /// <summary>True if the text holds a variable that has a different value for each user.</summary>
        internal static bool HasPerUserVariable(string text) =>
            !string.IsNullOrEmpty(text) && PerUserVariables.Any(x => text.Contains(x, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// True if the actions of the task run as the given user: the principal that the actions name (or the only
        /// principal) has the user id of that user. False for SYSTEM and every other account, for a group, for a
        /// task without a principal, and when the XML cannot be read. Windows expands the variables of a command
        /// for the account that runs the task, so only then does a per-user variable name a folder of that user.
        /// </summary>
        internal static bool RunsAsUser(string taskXml, TaskUserIdentity user)
        {
            if (string.IsNullOrWhiteSpace(taskXml) || user == null)
                return false;

            try
            {
                var root = XDocument.Parse(taskXml).Root;
                if (root == null || root.Name.LocalName != "Task")
                    return false;

                var ns = root.Name.Namespace;
                var principals = root.Elements(ns + "Principals").Elements(ns + "Principal").ToList();
                var context = root.Elements(ns + "Actions").Select(x => x.Attribute("Context")?.Value).FirstOrDefault();
                if (!string.IsNullOrEmpty(context) && principals.Count > 1)
                    principals = principals.Where(x => string.Equals(x.Attribute("id")?.Value, context, StringComparison.Ordinal)).ToList();

                if (principals.Count != 1 || principals[0].Element(ns + "GroupId") != null)
                    return false;

                return user.Is(principals[0].Element(ns + "UserId")?.Value);
            }
            catch (XmlException)
            {
                return false;
            }
        }

        /// <summary>
        /// Read the actions from the registration XML of a task. Returns null when the XML cannot be read,
        /// so that such a task is never offered. A path with a variable that differs for each user is resolved
        /// only when the task runs as the user of this process.
        /// </summary>
        public static IReadOnlyList<ScheduledTaskAction> ReadActions(string taskXml) => ReadActions(taskXml, TaskUserIdentity.Current);

        /// <param name="scanningUser">The user whose folders the per-user variables are expanded to.</param>
        internal static IReadOnlyList<ScheduledTaskAction> ReadActions(string taskXml, TaskUserIdentity scanningUser)
        {
            if (string.IsNullOrWhiteSpace(taskXml))
                return null;

            var expandPerUserVariables = RunsAsUser(taskXml, scanningUser);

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
                    actions.Add(new ScheduledTaskAction(true, command ?? string.Empty, ResolveFullPath(command, expandPerUserVariables),
                        ResolveFullPath(workingDirectory, expandPerUserVariables)));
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
        /// for a text with a variable that is not defined, and for a text with a variable that differs for each
        /// user unless <paramref name="expandPerUserVariables" /> is set.
        /// </summary>
        /// <param name="expandPerUserVariables">
        /// The task runs as the user of this process, so the per-user variables have the values of this process.
        /// </param>
        internal static string ResolveFullPath(string text, bool expandPerUserVariables = false)
        {
            var value = text?.Trim().Trim('"').Trim();
            if (string.IsNullOrEmpty(value))
                return null;

            if (!expandPerUserVariables && HasPerUserVariable(value))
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
