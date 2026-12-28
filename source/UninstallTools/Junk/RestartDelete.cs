using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Security.AccessControl;
using System.Security.Principal;

namespace UninstallTools.Junk
{
    public enum RestartDeleteOutcome
    {
        /// <summary>The item is queued. Windows deletes it at the next restart. Nothing was deleted yet.</summary>
        Scheduled,

        /// <summary>Every entry of the item is already queued, for example from an earlier run.</summary>
        AlreadyScheduled,

        /// <summary>A rule forbids the delete at restart for this item. Nothing was queued.</summary>
        Refused,

        /// <summary>The item exists, but nothing in it is in use, so a delete at restart is not the answer. Nothing was queued.</summary>
        NotInUse,

        /// <summary>The queue could not be written. Entries that were queued by this call are taken back.</summary>
        Failed
    }

    public sealed class RestartDeleteResult
    {
        public RestartDeleteOutcome Outcome { get; init; }

        /// <summary>Why nothing was queued, or what went wrong. Null for a scheduled item.</summary>
        public string Reason { get; init; }

        /// <summary>Entries (files, then folders) that this call added to the queue.</summary>
        public int Queued { get; init; }

        /// <summary>Entries of the item that were queued before this call.</summary>
        public int AlreadyPending { get; init; }

        public bool IsScheduled => Outcome is RestartDeleteOutcome.Scheduled or RestartDeleteOutcome.AlreadyScheduled;
    }

    /// <summary>The list of deletes that Windows runs at the next restart.</summary>
    public interface IRestartDeleteQueue
    {
        /// <summary>The paths that are queued for deletion, as full paths without prefix.</summary>
        IReadOnlyCollection<string> PendingDeletes();

        /// <summary>Queues one file or one empty folder for deletion at the next restart.</summary>
        void QueueDelete(string fullPath);

        /// <summary>Takes back entries that were queued by this program, after a failure part way.</summary>
        void Remove(IEnumerable<string> fullPaths);

        /// <summary>The size of the list now, in characters. A list that grows too large is not extended.</summary>
        int SizeChars();
    }

    /// <summary>The place where the value of the restart list is kept. The registry in a real run, a list in memory in a test.</summary>
    public interface IPendingValueStore
    {
        /// <summary>The texts of the value, or null when the value does not exist.</summary>
        string[] Read();

        /// <summary>Writes the texts as the value. Null removes the value.</summary>
        void Write(string[] values);
    }

    /// <summary>The value PendingFileRenameOperations of the Session Manager in the registry.</summary>
    public sealed class RegistryPendingStore : IPendingValueStore
    {
        public string[] Read()
        {
            using var key = Registry.LocalMachine.OpenSubKey(PendingFileOperations.KeyPath, false);
            return key?.GetValue(PendingFileOperations.ValueName) as string[];
        }

        public void Write(string[] values)
        {
            using var key = Registry.LocalMachine.OpenSubKey(PendingFileOperations.KeyPath, true)
                            ?? throw new IOException("The key of the Session Manager can not be opened for writing");
            if (values == null)
                key.DeleteValue(PendingFileOperations.ValueName, false);
            else
                key.SetValue(PendingFileOperations.ValueName, values, RegistryValueKind.MultiString);
        }
    }

    /// <summary>One entry of the PendingFileRenameOperations value of the Session Manager.</summary>
    public sealed class PendingFileOperation
    {
        /// <summary>Full path, without the \??\ prefix.</summary>
        public string Path { get; init; }

        /// <summary>The new name of a rename. Null for a delete.</summary>
        public string NewPath { get; init; }

        public bool IsDelete => NewPath == null;
    }

    /// <summary>
    ///     Reads and edits the value that holds the file operations of the next restart. Windows writes it when a program
    ///     calls MoveFileEx with MOVEFILE_DELAY_UNTIL_REBOOT. It is a list of pairs: the file, then the new name, which
    ///     is an empty text for a delete.
    /// </summary>
    public static class PendingFileOperations
    {
        public const string KeyPath = @"SYSTEM\CurrentControlSet\Control\Session Manager";
        public const string ValueName = "PendingFileRenameOperations";
        private const string NativePrefix = @"\??\";

        /// <summary>
        ///     The largest size of the value that this program writes or extends, in characters. It is far under the limit of
        ///     the registry. An item that does not fit is refused as a whole.
        /// </summary>
        public const int MaxValueChars = 262144;

        /// <summary>The store of the value. A test replaces it.</summary>
        public static IPendingValueStore Store { get; set; } = new RegistryPendingStore();

        /// <summary>Pure: the pairs of the value as operations. A last text without a partner is ignored.</summary>
        public static List<PendingFileOperation> Parse(IReadOnlyList<string> values)
        {
            var result = new List<PendingFileOperation>();
            if (values == null)
                return result;

            for (var i = 0; i + 1 < values.Count; i += 2)
            {
                var source = Strip(values[i]);
                if (string.IsNullOrEmpty(source))
                    continue;
                var target = values[i + 1];
                result.Add(new PendingFileOperation { Path = source, NewPath = string.IsNullOrEmpty(target) ? null : Strip(target.TrimStart('!')) });
            }
            return result;
        }

        /// <summary>
        ///     The value without the flag and the native prefix, as a path that a program can open.
        ///     Windows itself writes a flag in front of some entries, for example <c>*1\??\C:\...</c>, and the
        ///     rename target of an entry starts with <c>!</c>.
        /// </summary>
        public static string Strip(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            var start = 0;
            if (text[0] == '*')
            {
                start = 1;
                while (start < text.Length && char.IsDigit(text[start]))
                    start++;
            }
            if (string.CompareOrdinal(text, start, NativePrefix, 0, NativePrefix.Length) == 0)
                start += NativePrefix.Length;
            return start == 0 ? text : text.Substring(start);
        }

        /// <summary>The key that compares two spellings of one path as equal.</summary>
        public static string Key(string path) => Strip(path)?.TrimEnd('\\').ToUpperInvariant();

        /// <summary>Reads the queue of this computer. An empty list when the value is missing.</summary>
        public static List<PendingFileOperation> Read() => Parse(Store.Read());

        /// <summary>The size of the value in characters, with one character for the end of each text.</summary>
        public static int SizeChars() => (Store.Read() ?? Array.Empty<string>()).Sum(x => (x?.Length ?? 0) + 1);

        /// <summary>
        ///     Removes the deletes of the given paths from the value. Used when a run fails part way.
        /// </summary>
        public static int RemoveDeletes(IEnumerable<string> paths)
        {
            var remove = new HashSet<string>(paths.Select(Key));
            return RemoveWhere(path => remove.Contains(Key(path)));
        }

        /// <summary>
        ///     Removes the entries of the kind delete whose path the test accepts, and no other entry. A rename and every
        ///     entry of another program stay as they are, with their flags, their prefixes and their empty texts. The value is
        ///     read again before it is written. When another program changed it in between, the work starts again once, and
        ///     then it stops with an error. Returns the number of entries that were removed. Writes the value back, or
        ///     removes the value when no text is left.
        /// </summary>
        public static int RemoveWhere(Func<string, bool> accept)
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var values = Store.Read();
                if (values == null || values.Length == 0)
                    return 0;

                var kept = new List<string>();
                var removed = 0;
                var i = 0;
                for (; i + 1 < values.Length; i += 2)
                {
                    if (string.IsNullOrEmpty(values[i + 1]) && !string.IsNullOrEmpty(values[i]) && accept(Strip(values[i])))
                    {
                        removed++;
                        continue;
                    }
                    kept.Add(values[i]);
                    kept.Add(values[i + 1]);
                }
                // A last text without a partner is not ours to drop
                for (; i < values.Length; i++)
                    kept.Add(values[i]);

                if (removed == 0)
                    return 0;

                var current = Store.Read();
                if (current == null || !current.SequenceEqual(values, StringComparer.Ordinal))
                    continue;

                Store.Write(kept.Count == 0 ? null : kept.ToArray());
                return removed;
            }

            throw new IOException("The list of the restart was changed by another program while it was edited. Nothing was removed. Run the command again.");
        }
    }

    /// <summary>The queue of Windows: MoveFileEx with MOVEFILE_DELAY_UNTIL_REBOOT, and the registry value it writes.</summary>
    public sealed class SystemRestartQueue : IRestartDeleteQueue
    {
        private const uint MoveFileDelayUntilReboot = 0x4;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string existing, string newName, uint flags);

        public IReadOnlyCollection<string> PendingDeletes() =>
            PendingFileOperations.Read().Where(x => x.IsDelete).Select(x => PendingFileOperations.Key(x.Path)).ToList();

        public void QueueDelete(string fullPath)
        {
            // The prefix lifts the limit of 260 characters. Windows stores the path as \??\...
            if (!MoveFileEx(@"\\?\" + fullPath, null, MoveFileDelayUntilReboot))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            RecordQueued(fullPath);
        }

        /// <summary>
        ///     Writes the record of a queued path. An entry that nobody recorded can not be cancelled with "--all", so it is
        ///     taken back and the call fails.
        /// </summary>
        public static void RecordQueued(string fullPath)
        {
            if (BcuRestartLog.Add(fullPath))
                return;

            var problem = BcuRestartLog.Problem ?? "the record could not be written";
            try
            {
                PendingFileOperations.RemoveDeletes(new[] { fullPath });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problem += ". The entry could not be taken back: " + ex.Message;
            }
            throw new IOException("The delete was not queued: " + problem);
        }

        public void Remove(IEnumerable<string> fullPaths)
        {
            var list = fullPaths.ToList();
            PendingFileOperations.RemoveDeletes(list);
            BcuRestartLog.Forget(list);
        }

        public int SizeChars() => PendingFileOperations.SizeChars();
    }

    /// <summary>
    ///     The paths that this program queued. The list of Windows does not say who wrote an entry, so this file does.
    ///     It is only a help: "junk pending --remove --all" removes only entries that are in both lists, and the console
    ///     tells the user that BCU entries wait. A file that is missing or damaged loses the help and changes nothing else.
    /// </summary>
    public static class BcuRestartLog
    {
        /// <summary>The place of the file. A test replaces it.</summary>
        public static string FilePath { get; set; } = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BCU-console", "restart-queue.txt");

        /// <summary>The largest file that is read, in bytes. A larger file is ignored.</summary>
        public const int MaxBytes = 1024 * 1024;

        /// <summary>Why the file was ignored at the last read, or null. The console shows it as a warning.</summary>
        public static string Problem { get; private set; }

        /// <summary>The owner of a file or folder. A test replaces it.</summary>
        public static Func<string, SecurityIdentifier> OwnerOf { get; set; } = DefaultOwnerOf;

        /// <summary>True when only administrators can write to the folder. A test replaces it.</summary>
        public static Func<string, bool> IsAdminOnlyFolder { get; set; } = DefaultIsAdminOnly;

        private static readonly SecurityIdentifier System_ = new(WellKnownSidType.LocalSystemSid, null);
        private static readonly SecurityIdentifier Administrators = new(WellKnownSidType.BuiltinAdministratorsSid, null);

        private static bool IsTrustedSid(SecurityIdentifier sid) =>
            sid != null && (sid.Equals(System_) || sid.Equals(Administrators) ||
                            sid.Value.StartsWith("S-1-5-80-", StringComparison.Ordinal));

        private static SecurityIdentifier DefaultOwnerOf(string path)
        {
            var security = Directory.Exists(path)
                ? (FileSystemSecurity)new DirectoryInfo(path).GetAccessControl()
                : new FileInfo(path).GetAccessControl();
            return security.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
        }

        private static bool DefaultIsAdminOnly(string folder) =>
            IsAdminOnly(new DirectoryInfo(folder).GetAccessControl());

        private const FileSystemRights WriteRights = FileSystemRights.WriteData | FileSystemRights.AppendData |
                                                     FileSystemRights.WriteAttributes | FileSystemRights.WriteExtendedAttributes |
                                                     FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles |
                                                     FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;

        /// <summary>Pure: true when no principal except SYSTEM, administrators and TrustedInstaller is allowed to change the folder.</summary>
        public static bool IsAdminOnly(DirectorySecurity security)
        {
            foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            {
                if (rule.AccessControlType != AccessControlType.Allow || (rule.FileSystemRights & WriteRights) == 0)
                    continue;
                // CREATOR OWNER only matters for the owner, who is checked on its own
                var sid = (SecurityIdentifier)rule.IdentityReference;
                if (!IsTrustedSid(sid) && !sid.IsWellKnown(WellKnownSidType.CreatorOwnerSid))
                    return false;
            }
            return true;
        }

        /// <summary>
        ///     True when the file and its folder belong to SYSTEM or the administrators, and only administrators can write to
        ///     the folder. A user can create folders in ProgramData, so a file from another place must not decide which
        ///     deletes of the restart list are cancelled. A missing file is trusted, because nothing is read from it.
        /// </summary>
        public static bool IsTrusted(out string problem)
        {
            problem = null;
            try
            {
                var folder = System.IO.Path.GetDirectoryName(FilePath);
                if (Directory.Exists(folder))
                {
                    if (!IsTrustedSid(OwnerOf(folder)))
                        problem = $"the folder \"{folder}\" is not owned by SYSTEM or the administrators";
                    else if (!IsAdminOnlyFolder(folder))
                        problem = $"users can write to the folder \"{folder}\"";
                }
                if (problem == null && File.Exists(FilePath) && !IsTrustedSid(OwnerOf(FilePath)))
                    problem = $"the file \"{FilePath}\" is not owned by SYSTEM or the administrators";
            }
            catch (Exception ex)
            {
                problem = "its owner or its access rights can not be read: " + ex.Message;
            }
            return problem == null;
        }

        /// <summary>Records a path that was queued. False when the record could not be written. The caller then takes the entry back.</summary>
        public static bool Add(string path)
        {
            try
            {
                var folder = System.IO.Path.GetDirectoryName(FilePath);
                if (!Directory.Exists(folder))
                {
                    // Created with its own rights: only SYSTEM and the administrators, no rights from ProgramData
                    var security = new DirectorySecurity();
                    security.SetAccessRuleProtection(true, false);
                    foreach (var sid in new[] { System_, Administrators })
                        security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                    FileSystemAclExtensions.CreateDirectory(security, folder);
                }
                if (!IsTrusted(out var problem))
                {
                    Problem = problem;
                    return false;
                }
                File.AppendAllText(FilePath, PendingFileOperations.Key(path) + Environment.NewLine);
                return true;
            }
            catch (Exception ex)
            {
                Problem = "the record of the queued paths could not be written: " + ex.Message;
                return false;
            }
        }

        public static void Forget(IEnumerable<string> paths)
        {
            var forget = new HashSet<string>(paths.Select(PendingFileOperations.Key));
            var current = Read();
            if (Problem == null)
                Write(current.Where(x => !forget.Contains(x)).ToList());
        }

        /// <summary>The recorded keys. An untrusted, too large or damaged file gives an empty list and sets Problem.</summary>
        public static List<string> Read()
        {
            Problem = null;
            try
            {
                if (!File.Exists(FilePath))
                    return new List<string>();
                if (!IsTrusted(out var problem))
                {
                    Problem = "The record of the deletes that BCU queued is ignored: " + problem + ".";
                    return new List<string>();
                }
                if (new FileInfo(FilePath).Length > MaxBytes)
                {
                    Problem = "The record of the deletes that BCU queued is ignored: the file is larger than " + MaxBytes + " bytes.";
                    return new List<string>();
                }
                return File.ReadAllLines(FilePath).Where(x => x.Length > 0 && x.Length < 32768).Distinct(StringComparer.Ordinal).ToList();
            }
            catch (Exception ex)
            {
                Problem = "The record of the deletes that BCU queued is ignored: " + ex.Message;
                return new List<string>();
            }
        }

        private static void Write(List<string> keys)
        {
            try
            {
                if (keys.Count == 0)
                    File.Delete(FilePath);
                else
                    File.WriteAllLines(FilePath, keys);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        /// <summary>
        ///     The delete entries of the list of Windows that this program queued. A path that Windows already handled is
        ///     dropped from the file.
        /// </summary>
        public static List<PendingFileOperation> Pending()
        {
            var logged = Read();
            if (logged.Count == 0)
                return new List<PendingFileOperation>();

            var deletes = PendingFileOperations.Read().Where(x => x.IsDelete).ToList();
            var live = new HashSet<string>(deletes.Select(x => PendingFileOperations.Key(x.Path)));
            if (logged.Any(x => !live.Contains(x)))
                Write(logged.Where(live.Contains).ToList());
            var ours = new HashSet<string>(logged);
            return deletes.Where(x => ours.Contains(PendingFileOperations.Key(x.Path))).ToList();
        }
    }

    /// <summary>
    ///     Looks for a program that is installed in a folder, in the uninstall keys of the registry. A delete at restart is
    ///     refused for the folder of such a program, because the program was installed again after the uninstall.
    /// </summary>
    public static class ReinstalledProgram
    {
        /// <summary>The paths of the uninstall keys (install folder, icon, uninstall command). A test replaces it.</summary>
        public static Func<IEnumerable<string>> PathSource { get; set; } = ReadRegistry;

        public static bool IsInstalledAt(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
                return false;
            try
            {
                return PathSource().Any(x => !string.IsNullOrWhiteSpace(x) && PathResolver.IsSameOrInside(x, folder.Trim().TrimEnd((char)92)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                // When the registry can not be read, nobody can say that no program is installed. Refuse
                return true;
            }
        }

        private static readonly string[] ValueNames = { "InstallLocation", "DisplayIcon", "UninstallString", "QuietUninstallString", "ModifyPath" };

        private static IEnumerable<string> ReadRegistry()
        {
            const string uninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";
            var hives = new[]
            {
                (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32),
                (RegistryHive.CurrentUser, RegistryView.Registry64), (RegistryHive.CurrentUser, RegistryView.Registry32)
            };
            foreach (var (hive, view) in hives)
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var root = baseKey.OpenSubKey(uninstall, false);
                if (root == null)
                    continue;
                foreach (var name in root.GetSubKeyNames())
                {
                    using var key = root.OpenSubKey(name, false);
                    if (key == null)
                        continue;
                    foreach (var valueName in ValueNames)
                        if (key.GetValue(valueName) is string text)
                        {
                            var path = LeadingPath(text);
                            if (path != null)
                                yield return path;
                        }
                }
            }
        }

        /// <summary>The path at the start of a command line or an icon value: quoted, or up to ".exe", without an icon index.</summary>
        public static string LeadingPath(string text)
        {
            text = text?.Trim();
            if (string.IsNullOrEmpty(text))
                return null;
            if (text[0] == '"')
            {
                var end = text.IndexOf('"', 1);
                text = end > 1 ? text.Substring(1, end - 1) : text.Substring(1);
            }
            else
            {
                var exe = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (exe > 0)
                    text = text.Substring(0, exe + 4);
                else if (text.LastIndexOf(',') > 2 && int.TryParse(text.Substring(text.LastIndexOf(',') + 1), out _))
                    text = text.Substring(0, text.LastIndexOf(','));
            }
            text = Environment.ExpandEnvironmentVariables(text.Trim());
            return Path.IsPathFullyQualified(text) ? text : null;
        }
    }

    /// <summary>The places that are allowed or forbidden for a delete at restart. Replaceable, so that tests use their own folders.</summary>
    public sealed class RestartDeleteEnvironment
    {
        /// <summary>
        ///     The folders that hold the files of programs and that only administrators can write to: Program Files and
        ///     Program Files (x86). An item must be inside one of them, and not be one of them. ProgramData and the application
        ///     data folders are not on the list: a user can write there, and can put a junction in place of a folder after the
        ///     item was queued. Windows would then delete the target of the junction at the restart.
        /// </summary>
        public IReadOnlyList<string> TrustedRoots { get; init; } = Array.Empty<string>();

        /// <summary>True for a folder that Windows or the user owns (a known folder, a system folder, a drive root).</summary>
        public Func<string, bool> IsProtectedFolder { get; init; } = _ => false;

        /// <summary>True when the path is on a local fixed drive. A delete at restart can not reach a network or a removable drive.</summary>
        public Func<string, bool> IsFixedDrive { get; init; } = _ => true;

        /// <summary>True when a program is installed in the folder now. Checked when the item is queued.</summary>
        public Func<string, bool> IsInstalledAgain { get; init; } = _ => false;

        public static RestartDeleteEnvironment Current => new()
        {
            TrustedRoots = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    Environment.GetEnvironmentVariable("ProgramW6432"),
                    Environment.GetEnvironmentVariable("ProgramFiles(Arm)")
                }.Where(x => !string.IsNullOrEmpty(x)).Select(PathResolver.ResolvePath).Where(x => x != null)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            IsInstalledAgain = ReinstalledProgram.IsInstalledAt,
            IsProtectedFolder = path => UninstallToolsGlobalConfig.IsSystemDirectory(path) ||
                                        UninstallToolsGlobalConfig.IsKnownFolder(path),
            IsFixedDrive = path =>
            {
                try
                {
                    return new DriveInfo(Path.GetPathRoot(path)).DriveType == DriveType.Fixed;
                }
                catch (Exception ex) when (ex is ArgumentException or IOException)
                {
                    return false;
                }
            }
        };
    }

    /// <summary>
    ///     Schedules the delete of a leftover file or folder at the next restart of Windows, for an item that is in use and
    ///     can not be deleted now. This is the last step after the other checks of the leftover cleanup: the caller has
    ///     verified the item as junk, the user has confirmed it, and no rule protects it. This class adds its own rules.
    ///     <list type="bullet">
    ///         <item>The item must be inside the program location that was given, and inside a trusted folder. Never a root or a system folder.</item>
    ///         <item>Nothing is queued unless a file or folder of the item is in use now.</item>
    ///         <item>Windows deletes a folder at the restart only when it is empty. The files are queued first, then the folders from the deepest to the item.</item>
    ///         <item>A link inside the item is queued as a link. It is never followed.</item>
    ///         <item>It never restarts the computer.</item>
    ///     </list>
    /// </summary>
    public static class RestartDelete
    {
        /// <summary>The largest number of files and folders for one item. More than this are not queued.</summary>
        public const int MaxEntriesPerItem = 4096;

        private const int ErrorSharingViolation = 32;
        private const int ErrorLockViolation = 33;

        /// <summary>
        ///     Checks the rules for an item and queues it.
        /// </summary>
        /// <param name="item">The file or folder that could not be deleted.</param>
        /// <param name="programLocation">The folder of the removed program. The item must be in it, or be it.</param>
        public static RestartDeleteResult Schedule(FileSystemInfo item, string programLocation,
            IRestartDeleteQueue queue = null, RestartDeleteEnvironment environment = null)
        {
            queue ??= new SystemRestartQueue();
            environment ??= RestartDeleteEnvironment.Current;

            var refusal = Refusal(item, programLocation, environment);
            if (refusal != null)
                return new RestartDeleteResult { Outcome = RestartDeleteOutcome.Refused, Reason = refusal };

            if (!item.Exists)
                return new RestartDeleteResult { Outcome = RestartDeleteOutcome.NotInUse, Reason = "the item does not exist any more" };

            var plan = Plan(item, out var tooMany);
            if (tooMany)
                return new RestartDeleteResult
                {
                    Outcome = RestartDeleteOutcome.Refused,
                    Reason = $"the item holds more than {MaxEntriesPerItem} files and folders. Delete it by hand after you close the program that uses it"
                };

            if (!plan.Any(IsInUse))
                return new RestartDeleteResult
                {
                    Outcome = RestartDeleteOutcome.NotInUse,
                    Reason = "no file or folder of the item is in use, so the delete failed for another reason. A delete at restart would not help"
                };

            IReadOnlyCollection<string> pending;
            try
            {
                var newChars = plan.Sum(x => x.Path.Length + 8);
                if (queue.SizeChars() + newChars > PendingFileOperations.MaxValueChars)
                    return new RestartDeleteResult
                    {
                        Outcome = RestartDeleteOutcome.Refused,
                        Reason = "the list of the restart would grow too large. Restart the computer first, or delete the item by hand after you close the program that uses it"
                    };
                pending = queue.PendingDeletes();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return new RestartDeleteResult { Outcome = RestartDeleteOutcome.Failed, Reason = "the list of the restart could not be read: " + ex.Message };
            }

            var already = new HashSet<string>(pending ?? Array.Empty<string>(), StringComparer.Ordinal);
            var queued = new List<string>();
            var alreadyCount = 0;
            try
            {
                foreach (var entry in plan)
                {
                    if (already.Contains(PendingFileOperations.Key(entry.Path)))
                    {
                        alreadyCount++;
                        continue;
                    }
                    queue.QueueDelete(entry.Path);
                    queued.Add(entry.Path);
                }
            }
            catch (Exception ex) when (ex is Win32Exception or IOException or UnauthorizedAccessException)
            {
                var reason = $"the restart list could not be written after {queued.Count} of {plan.Count} entries: {ex.Message}";
                try
                {
                    queue.Remove(queued);
                }
                catch (Exception undo) when (undo is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                    reason += ". The entries that were queued could not be taken back: " + undo.Message;
                }
                return new RestartDeleteResult { Outcome = RestartDeleteOutcome.Failed, Reason = reason };
            }

            return new RestartDeleteResult
            {
                Outcome = queued.Count == 0 ? RestartDeleteOutcome.AlreadyScheduled : RestartDeleteOutcome.Scheduled,
                Queued = queued.Count,
                AlreadyPending = alreadyCount
            };
        }

        /// <summary>
        ///     The rules for the place of an item. Returns the reason for a refusal, or null when the item may be queued.
        /// </summary>
        public static string Refusal(FileSystemInfo item, string programLocation, RestartDeleteEnvironment environment)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.FullName))
                return "there is no item";
            if (string.IsNullOrWhiteSpace(programLocation))
                return "the program location of the item is not known";
            if (!Path.IsPathFullyQualified(item.FullName) || !Path.IsPathFullyQualified(programLocation))
                return "the path is not a full path";

            string full, scope;
            try
            {
                full = Path.GetFullPath(item.FullName).TrimEnd('\\');
                scope = Path.GetFullPath(programLocation.Trim().Trim('"')).TrimEnd('\\');
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return "the path is not valid";
            }

            if (full.StartsWith(@"\\", StringComparison.Ordinal) || scope.StartsWith(@"\\", StringComparison.Ordinal))
                return "a path on the network or with a device prefix can not be deleted at restart";
            if (PathResolver_IsRoot(full) || PathResolver_IsRoot(scope))
                return "the root of a drive is never deleted";
            if (!environment.IsFixedDrive(full))
                return "the item is not on a fixed drive of this computer";

            // The real place of both paths must be the place that was named. A link or a short name on the way would
            // move the delete to another folder than the one that the checks looked at.
            var resolvedItem = PathResolver.ResolvePath(full);
            var resolvedScope = PathResolver.ResolvePath(scope);
            if (resolvedItem == null || resolvedScope == null ||
                !string.Equals(resolvedItem, full, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(resolvedScope, scope, StringComparison.OrdinalIgnoreCase))
                return "the path goes through a link, a junction or a short name";

            if (!PathResolver.IsSameOrInside(full, scope))
                return $"the item is not inside the program location \"{scope}\"";

            var root = environment.TrustedRoots.Where(x => PathResolver.IsSameOrInside(scope, x))
                .OrderByDescending(x => x.Length).FirstOrDefault();
            if (root == null)
                return "the program location is not below Program Files or Program Files (x86)";
            if (string.Equals(scope, root, StringComparison.OrdinalIgnoreCase))
                return "the program location is a folder that holds many programs";
            if (environment.IsProtectedFolder(scope))
                return "the program location is a system folder or a known folder";
            if (environment.IsProtectedFolder(full) && item is DirectoryInfo)
                return "the item is a system folder or a known folder";
            if (environment.IsInstalledAgain(scope))
                return "a program is installed in the program location now. The program was installed again after the uninstall, and a delete at restart would delete the new files";

            try
            {
                if (item.Exists && item.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    return "the item is a link. A link is not followed";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return "the item can not be read: " + ex.Message;
            }

            return null;
        }

        private static bool PathResolver_IsRoot(string path)
        {
            var root = Path.GetPathRoot(path)?.TrimEnd('\\');
            return string.IsNullOrEmpty(root) || string.Equals(path.TrimEnd('\\'), root, StringComparison.OrdinalIgnoreCase);
        }

        internal sealed class Entry
        {
            public string Path { get; init; }
            public bool IsDirectory { get; init; }
            public bool IsLink { get; init; }
        }

        /// <summary>
        ///     The entries to queue, in the order that Windows must run them: every file and link to a file first, then the
        ///     folders from the deepest to the item itself. A folder is deleted at the restart only when it is empty by then.
        ///     A link to a folder is queued as an entry, and its content is not read.
        /// </summary>
        internal static List<Entry> Plan(FileSystemInfo item, out bool tooMany)
        {
            tooMany = false;
            var files = new List<Entry>();
            var folders = new List<Entry>();

            if (item is DirectoryInfo root)
            {
                var stack = new Stack<DirectoryInfo>();
                stack.Push(root);
                while (stack.Count > 0)
                {
                    var directory = stack.Pop();
                    folders.Add(new Entry { Path = directory.FullName.TrimEnd('\\'), IsDirectory = true });

                    IEnumerable<FileSystemInfo> children;
                    try
                    {
                        children = directory.EnumerateFileSystemInfos().ToList();
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        // A folder that can not be read can not be emptied, so the item as a whole can not be planned
                        tooMany = true;
                        return new List<Entry>();
                    }

                    foreach (var child in children)
                    {
                        var isLink = child.Attributes.HasFlag(FileAttributes.ReparsePoint);
                        if (child is DirectoryInfo sub && !isLink)
                            stack.Push(sub);
                        else if (child is DirectoryInfo link)
                            files.Add(new Entry { Path = link.FullName.TrimEnd('\\'), IsDirectory = true, IsLink = true });
                        else
                            files.Add(new Entry { Path = child.FullName, IsLink = isLink });

                        if (files.Count + folders.Count > MaxEntriesPerItem)
                        {
                            tooMany = true;
                            return new List<Entry>();
                        }
                    }
                }
            }
            else
            {
                files.Add(new Entry { Path = item.FullName });
            }

            // The deepest folder first: a child folder is listed after its parent in the walk, so the order is reversed
            folders.Reverse();
            return files.Concat(folders).ToList();
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
            uint disposition, uint flags, IntPtr template);

        private const uint Delete = 0x00010000;
        private const uint GenericWrite = 0x40000000;
        private const uint ShareAll = 7;
        private const uint OpenExisting = 3;
        private const uint BackupSemantics = 0x02000000;
        private const uint OpenReparsePoint = 0x00200000;

        /// <summary>
        ///     True when another program holds the file or folder so that it can not be deleted now. The test opens the item with
        ///     the right to delete it, and a file also with the right to write to it. A program that runs from a file, or that
        ///     loaded a library, also blocks the write. Nothing is changed.
        /// </summary>
        internal static bool IsInUse(Entry entry)
        {
            var path = @"\\?\" + entry.Path;
            using (var handle = CreateFile(path, Delete, ShareAll, IntPtr.Zero, OpenExisting, BackupSemantics | OpenReparsePoint, IntPtr.Zero))
            {
                if (handle.IsInvalid)
                    return IsSharingError(Marshal.GetLastWin32Error());
            }

            if (entry.IsDirectory)
                return false;

            using (var handle = CreateFile(path, GenericWrite, ShareAll, IntPtr.Zero, OpenExisting, OpenReparsePoint, IntPtr.Zero))
            {
                return handle.IsInvalid && IsSharingError(Marshal.GetLastWin32Error());
            }
        }

        private static bool IsSharingError(int error) => error is ErrorSharingViolation or ErrorLockViolation;
    }
}
