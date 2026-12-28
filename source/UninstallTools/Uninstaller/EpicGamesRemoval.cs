/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.Json;
using Klocman.Tools;
using Microsoft.Win32;
using UninstallTools.Factory;

namespace UninstallTools.Uninstaller
{
    /// <summary>
    ///     Removes a game of the Epic Games launcher. The launcher has no uninstall command line, so the removal
    ///     deletes the folder of the game and then the records of the launcher. Every rule in
    ///     <see cref="GetRefusalReason(EpicGamesLocations, string, string, Func{string, string}, out EpicGameRecord)" />
    ///     runs before anything is deleted. The folder is deleted only when the records can be changed.
    /// </summary>
    public static class EpicGamesRemoval
    {
        // Exit codes of EpicHelper.exe. They are above the range of the codes that Windows uses for the usual errors.
        public const int ExitRefused = 3200;
        public const int ExitFilesLeft = 3201;
        public const int ExitRecordLeft = 3202;

        public const string NoRecordReason =
            "The Epic Games launcher has no record of this game, so its folder was not deleted.";

        public const string UnreadableRecordReason =
            "The record of the game in the Epic Games launcher could not be read, so its folder was not deleted.";

        public const string OtherLocationReason =
            "The folder of the entry is not the folder that the Epic Games launcher records for this game, so it was not deleted.";

        public const string LauncherDataReason =
            "The folder of the game holds the data of the Epic Games launcher, so it was not deleted.";

        public const string NestedGameReason =
            "The folder of the game holds the folder of another game in the Epic Games launcher, so it was not deleted.";

        public const string LibraryFolderReason =
            "The folder is a library folder for games, not the folder of one game, so it was not deleted.";

        public const string NotAGameFolderReason =
            "The folder does not look like the folder of one game that the Epic Games launcher installed (the program that starts the game or the launcher folder .egstore is missing), so it was not deleted.";

        public const string RecordNotWritableReason =
            "The records of the Epic Games launcher can not be changed now (the launcher or another program holds them), so nothing was deleted. Try again later.";

        public const string CheckFailedReason =
            "The removal could not be checked, so nothing was deleted.";

        public const string InUseFormat =
            "A program runs from the folder of the game ({0}), so the game was not removed. Close the program and try again.";

        public const string LauncherRunningNote =
            "Note: the Epic Games launcher is running. It can keep the game in its own list until it is closed or started again.";

        /// <summary>The name of the folder of a launcher library. A record that points to such a folder is not one game.</summary>
        private static readonly HashSet<string> LibraryFolderNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Epic Games", "EpicGames", "Epic", "Games", "My Games", "Program Files", "Program Files (x86)",
            "Steam", "steamapps", "common", "GOG Games", "Games Library", "Library"
        };

        /// <summary>The folder inside every game that the launcher installs. The launcher keeps its manifest there.</summary>
        internal const string LauncherMarkerFolder = ".egstore";

        /// <summary>Why the entry is not removed, or null if it is not an Epic Games entry or if it can be removed.</summary>
        public static string GetRefusalReason(ApplicationUninstallerEntry entry)
        {
            if (entry == null || entry.UninstallerKind != UninstallerType.EpicGames)
                return null;

            return GetRefusalReason(EpicGamesLocations.Default(), entry.RatingId, entry.InstallLocation,
                IsProgramRunningFrom, out _);
        }

        /// <param name="locations">Where the records of the launcher are.</param>
        /// <param name="id">Identifier of the game in the records of the launcher.</param>
        /// <param name="expectedLocation">
        ///     The folder that the caller wants to delete. It must be the folder of the record, in the same path.
        ///     Null when the caller has no folder of its own.
        /// </param>
        /// <param name="isProgramRunningFrom">Gives the path of a program that runs from the folder, or null.</param>
        /// <param name="record">The record that was checked. Only this record's folder may be deleted.</param>
        internal static string GetRefusalReason(EpicGamesLocations locations, string id, string expectedLocation,
            Func<string, string> isProgramRunningFrom, out EpicGameRecord record)
        {
            record = null;
            try
            {
                return Check(locations, id, expectedLocation, isProgramRunningFrom, out record);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Trace.WriteLine(ex);
                record = null;
                return CheckFailedReason;
            }
        }

        /// <summary>The same as above, for the callers that do not need the record.</summary>
        internal static string GetRefusalReason(EpicGamesLocations locations, string id, string expectedLocation,
            Func<string, string> isProgramRunningFrom) =>
            GetRefusalReason(locations, id, expectedLocation, isProgramRunningFrom, out _);

        private static string Check(EpicGamesLocations locations, string id, string expectedLocation,
            Func<string, string> isProgramRunningFrom, out EpicGameRecord record)
        {
            record = null;
            var read = EpicGamesReader.Read(locations);
            var found = EpicGamesReader.IsValidId(id)
                ? read.Games.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase))
                : null;
            if (found == null)
                return read.Problems.Count > 0 ? UnreadableRecordReason : NoRecordReason;

            if (expectedLocation != null)
            {
                var expected = EpicGamesReader.NormalizeFolder(expectedLocation);
                if (expected == null || !PathTools.PathsEqual(expected, found.InstallLocation))
                    return OtherLocationReason;
            }

            // The checks for a drive root, the folders of Windows and of the user, a link, and a folder that holds
            // several applications are the same as for every application that is removed by deleting its folder
            if (SimpleDeleteGuard.GetRefusalReason(found.InstallLocation) is { } folderReason)
                return folderReason;

            foreach (var dataFolder in new[] { locations.LauncherDataFolder, locations.ItemFolder })
            {
                if (!string.IsNullOrEmpty(dataFolder) && PathTools.IsPathAtOrInside(found.InstallLocation, dataFolder))
                    return LauncherDataReason;
            }

            if (read.Games.Any(x => !ReferenceEquals(x, found) &&
                                    !PathTools.PathsEqual(x.InstallLocation, found.InstallLocation) &&
                                    PathTools.IsPathAtOrInside(found.InstallLocation, x.InstallLocation)))
                return NestedGameReason;

            if (Directory.Exists(found.InstallLocation))
            {
                // A folder that holds one game and other files passes the rules above. The folder of one game that
                // the launcher installed has the program that starts it and the launcher folder .egstore. Anything
                // else is refused, also when the record is wrong. The same rule covers an item file that a user
                // without administrator rights could have written into the folder of the older launcher.
                if (LibraryFolderNames.Contains(Path.GetFileName(found.InstallLocation)))
                    return LibraryFolderReason;

                if (!HasLauncherMarkers(found))
                    return NotAGameFolderReason;
            }

            if (CannotWriteRecord(locations, found) is { } notWritable)
                return notWritable;

            if (Directory.Exists(found.InstallLocation) && isProgramRunningFrom?.Invoke(found.InstallLocation) is { } running)
                return string.Format(InUseFormat, Path.GetFileName(running));

            record = found;
            return null;
        }

        private static bool HasLauncherMarkers(EpicGameRecord game)
        {
            var executable = game.LaunchExecutable;
            if (string.IsNullOrWhiteSpace(executable) || Path.IsPathRooted(executable) ||
                executable.Split('/', '\\').Any(x => x == ".."))
                return false;

            return Directory.Exists(Path.Combine(game.InstallLocation, LauncherMarkerFolder)) &&
                   File.Exists(Path.Combine(game.InstallLocation, executable.Replace('/', '\\')));
        }

        /// <summary>
        ///     The reason why the records can not be changed, or null. This is checked before the folder is deleted:
        ///     a game that has no folder and a record that stays would be listed again by the launcher.
        /// </summary>
        private static string CannotWriteRecord(EpicGamesLocations locations, EpicGameRecord game)
        {
            try
            {
                if (game.Kind == EpicRecordKind.InstallationLog)
                {
                    using var stream = new FileStream(game.RecordPath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
                }
                else
                {
                    foreach (var file in Directory.GetFiles(locations.ItemFolder, "*.item"))
                    {
                        if (ItemHasLocation(file, game.InstallLocation))
                        {
                            using var stream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
                        }
                    }
                }

                // A file can be created and deleted beside the record (the swap needs both)
                var recordFolder = Path.GetDirectoryName(game.Kind == EpicRecordKind.InstallationLog ? game.RecordPath : locations.ItemFolder + @"\x");
                using (new FileStream(Path.Combine(recordFolder, ".bcu-probe-" + Guid.NewGuid().ToString("N")),
                           FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
                {
                }

                if (!string.IsNullOrEmpty(locations.UninstallKeyPath))
                {
                    using var parent = Registry.CurrentUser.OpenSubKey(locations.UninstallKeyPath, true);
                }

                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                return RecordNotWritableReason;
            }
        }

        /// <summary>The message of an exit code of EpicHelper.exe, or false if the code is not one of its codes.</summary>
        internal static bool TryDescribe(int exitCode, out string message)
        {
            switch (exitCode)
            {
                case ExitRefused:
                    message = "The removal of the Epic Games game was refused. Nothing was deleted. The reason is in the output of EpicHelper.exe.";
                    return true;
                case ExitFilesLeft:
                    message = "Some files of the Epic Games game could not be deleted. The launcher record was kept, so the launcher still lists the game. Close the programs that use the files, and then uninstall the game again.";
                    return true;
                case ExitRecordLeft:
                    message = "The folder of the Epic Games game was deleted, but its record in the launcher could not be removed. Uninstall the game again to remove the record. The second run does not need the folder.";
                    return true;
                case 87:
                    message = "EpicHelper.exe did not accept its arguments, so nothing was deleted.";
                    return true;
                default:
                    message = null;
                    return false;
            }
        }

        /// <summary>
        ///     Checks the rules, deletes the folder of the game, and then removes its records. The records stay when
        ///     the folder could not be deleted completely.
        /// </summary>
        /// <returns>0 or one of the exit codes of this class. The reason is written to <paramref name="log" />.</returns>
        public static int Remove(string id, TextWriter log) =>
            Remove(EpicGamesLocations.Default(), id, log, IsProgramRunningFrom);

        internal static int Remove(EpicGamesLocations locations, string id, TextWriter log,
            Func<string, string> isProgramRunningFrom)
        {
            // Stage 1: nothing is deleted. Every failure here, also an unexpected one, gives 3200.
            EpicGameRecord record;
            RecordLock held = null;
            try
            {
                var refusal = GetRefusalReason(locations, id, null, isProgramRunningFrom, out record);
                if (refusal != null || record == null)
                {
                    log.WriteLine(refusal ?? CheckFailedReason);
                    return ExitRefused;
                }

                // The records are held from here until the removal is done, so that the launcher can not write
                // to them in between. This happens before the first delete.
                held = RecordLock.TryAcquire(locations, record);
                if (held == null)
                {
                    log.WriteLine(RecordNotWritableReason);
                    return ExitRefused;
                }

                // The check runs again at once before the delete: a program can have started in between
                if (Directory.Exists(record.InstallLocation) &&
                    isProgramRunningFrom?.Invoke(record.InstallLocation) is { } running)
                {
                    held.Dispose();
                    log.WriteLine(string.Format(InUseFormat, Path.GetFileName(running)));
                    return ExitRefused;
                }

                if (Directory.Exists(record.InstallLocation) && IsLauncherRunning())
                    log.WriteLine(LauncherRunningNote);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                held?.Dispose();
                log.WriteLine($"{CheckFailedReason} {ex.Message}");
                return ExitRefused;
            }

            using (held)
            {
                // Stage 2: the folder
                try
                {
                    if (Directory.Exists(record.InstallLocation))
                        DeleteFolder(record.InstallLocation);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.WriteLine($"The folder of the game was not deleted completely: {ex.Message}");
                    return ExitFilesLeft;
                }

                // Stage 3: the records
                try
                {
                    RemoveRecord(locations, record, held);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.WriteLine($"The record of the game in the launcher was not removed: {ex.Message}");
                    return ExitRecordLeft;
                }
            }

            return 0;
        }

        /// <summary>True when the launcher program runs. The removal goes on: this is the normal case.</summary>
        internal static bool IsLauncherRunning()
        {
            try
            {
                foreach (var name in new[] { "EpicGamesLauncher", "EpicWebHelper" })
                {
                    var processes = Process.GetProcessesByName(name);
                    var any = processes.Length > 0;
                    foreach (var process in processes)
                        process.Dispose();
                    if (any)
                        return true;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                // The note is only a hint
            }

            return false;
        }

        /// <summary>The recursive delete. The tests replace it to look at the folder just before it.</summary>
        internal static Action<string> DeleteTree { get; set; } = path => Directory.Delete(path, true);

        internal static void DeleteFolder(string path)
        {
            RemoveLinks(path);
            try
            {
                DeleteTree(path);
            }
            catch (UnauthorizedAccessException)
            {
                // Read-only files stop the delete. The attribute is cleared for the files inside the folder only.
                // Links are not followed: the delete removes a link and never what it points to.
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    AttributesToSkip = FileAttributes.ReparsePoint,
                    IgnoreInaccessible = true
                };
                foreach (var file in Directory.EnumerateFiles(path, "*", options))
                    File.SetAttributes(file, FileAttributes.Normal);
                DeleteTree(path);
            }
        }

        /// <summary>
        ///     Removes the records. The uninstall key goes last, so that a record that could not be changed keeps the
        ///     entry of the game in the list of installed programs.
        /// </summary>
        private static void RemoveRecord(EpicGamesLocations locations, EpicGameRecord record, RecordLock held)
        {
            if (record.Kind == EpicRecordKind.ItemFile)
            {
                // Content that is added to the game has its own item with the same folder
                held.ReleaseItemFiles();
                foreach (var file in Directory.GetFiles(locations.ItemFolder, "*.item"))
                {
                    if (ItemHasLocation(file, record.InstallLocation))
                        File.Delete(file);
                }
            }
            else
            {
                RewriteWithoutInstallation(held.LogStream, record.RecordPath, record.Id);

                var summary = Path.Combine(record.LauncherDataFolder, "cache", "manifest-summaries", record.Id + ".json");
                if (File.Exists(summary))
                    File.Delete(summary);
            }

            RemoveUninstallKey(locations, record);
        }

        /// <summary>
        ///     The files of a record, held open from before the delete of the folder until the records are changed.
        ///     The handles allow reading and deleting by this program, and no writing by another program.
        /// </summary>
        private sealed class RecordLock : IDisposable
        {
            private List<FileStream> _itemFiles = new();

            public FileStream LogStream { get; private set; }

            /// <summary>The held files, or null when one of them can not be held.</summary>
            public static RecordLock TryAcquire(EpicGamesLocations locations, EpicGameRecord record)
            {
                var result = new RecordLock();
                try
                {
                    if (record.Kind == EpicRecordKind.InstallationLog)
                    {
                        result.LogStream = Open(record.RecordPath);
                    }
                    else
                    {
                        foreach (var file in Directory.GetFiles(locations.ItemFolder, "*.item"))
                        {
                            if (ItemHasLocation(file, record.InstallLocation))
                                result._itemFiles.Add(Open(file));
                        }
                    }

                    return result;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                    result.Dispose();
                    return null;
                }
            }

            private static FileStream Open(string path) =>
                new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

            public void ReleaseItemFiles()
            {
                foreach (var stream in _itemFiles)
                    stream.Dispose();
                _itemFiles = new List<FileStream>();
            }

            public void Dispose()
            {
                LogStream?.Dispose();
                ReleaseItemFiles();
            }
        }

        /// <summary>
        ///     Removes each link (junction or symbolic link) inside the folder, and never what it points to. Some
        ///     computers refuse a recursive delete of a folder that holds a link, so the links go first.
        ///     The walk does not enter a link.
        /// </summary>
        private static void RemoveLinks(string root)
        {
            var options = new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = true };
            var links = new List<string>();
            var pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                foreach (var directory in Directory.EnumerateDirectories(pending.Pop(), "*", options))
                {
                    if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0)
                        pending.Push(directory);
                    else if (new DirectoryInfo(directory).LinkTarget != null)
                        links.Add(directory);
                    else
                        // A reparse point that is not a junction or a symbolic link (for example a cloud placeholder)
                        throw new IOException($"The folder contains an item that is not a normal folder or link: {directory}. Nothing was deleted.");
                }
            }

            foreach (var link in links)
            {
                try
                {
                    File.SetAttributes(link, File.GetAttributes(link) & ~FileAttributes.ReadOnly);
                    Directory.Delete(link, false);
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new IOException($"A link in the folder could not be removed: {link}. {ex.Message}", ex);
                }
            }
        }

        /// <summary>
        ///     Removes the entry of the game in the list of installed programs. The key is removed only when it
        ///     belongs to this game: its name has the artifact id, and its install location is the folder of the game.
        /// </summary>
        private static void RemoveUninstallKey(EpicGamesLocations locations, EpicGameRecord record)
        {
            if (string.IsNullOrEmpty(record.ArtifactId) || string.IsNullOrEmpty(locations.UninstallKeyPath))
                return;

            using var parent = Registry.CurrentUser.OpenSubKey(locations.UninstallKeyPath, true);
            if (parent == null)
                return;

            var name = EpicGamesLocations.UninstallKeyPrefix + record.ArtifactId;
            using (var key = parent.OpenSubKey(name))
            {
                if (key == null)
                    return;

                var keyLocation = EpicGamesReader.NormalizeFolder(key.GetValue("InstallLocation") as string);
                if (keyLocation == null || !PathTools.PathsEqual(keyLocation, record.InstallLocation))
                    return;
            }

            parent.DeleteSubKeyTree(name, false);
        }

        private static bool ItemHasLocation(string itemFile, string location)
        {
            try
            {
                using var document = JsonDocument.Parse(EpicGamesReader.ReadAllTextShared(itemFile));
                return document.RootElement.TryGetProperty("InstallLocation", out var value) &&
                       value.ValueKind == JsonValueKind.String &&
                       EpicGamesReader.NormalizeFolder(value.GetString()) is { } itemLocation &&
                       PathTools.PathsEqual(itemLocation, location);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return false;
            }
        }

        /// <summary>The swap of the files. The tests replace it to simulate a stop inside the swap.</summary>
        internal static Action<string, string, string> ReplaceFile { get; set; } =
            (temp, target, backup) => File.Replace(temp, target, backup, true);

        /// <summary>The tests set this to stop the rewrite between two steps.</summary>
        internal static Action BeforeSwap { get; set; }

        /// <summary>Opens the file so that no other program can write to it, and removes the lines of one installation.</summary>
        internal static void RemoveInstallationLines(string logPath, string installationId)
        {
            using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            RewriteWithoutInstallation(stream, logPath, installationId);
        }

        /// <summary>
        ///     Writes the file again without the lines of one installation. The other lines stay byte for byte: the
        ///     byte order mark, blank lines, the line ends, a line that is not understood and the state of the end
        ///     of the file are not changed.
        ///     The new content is written to a second file in the same folder, and then File.Replace swaps it in.
        ///     The swap is atomic, so a stop of the program or of the computer leaves the old file or the new file,
        ///     never an empty or partial file. The old file stays as a ".bcu-bak" file until the swap worked.
        ///     <paramref name="held" /> is the open file. It does not allow writing by other programs. The size
        ///     and the time of the last write are compared again just before the swap, and the call throws and
        ///     changes nothing when they differ.
        /// </summary>
        private static void RewriteWithoutInstallation(FileStream held, string logPath, string installationId)
        {
            held.Position = 0;
            var original = new byte[held.Length];
            held.ReadExactly(original, 0, original.Length);
            var before = new FileInfo(logPath);
            var length = before.Length;
            var written = before.LastWriteTimeUtc;

            var kept = new MemoryStream(original.Length);
            var start = 0;
            var removed = 0;
            while (start < original.Length)
            {
                var end = Array.IndexOf(original, (byte)'\n', start);
                end = end < 0 ? original.Length : end + 1;
                if (IsLineOfInstallation(original, start, end - start, installationId))
                    removed++;
                else
                    kept.Write(original, start, end - start);
                start = end;
            }

            if (removed == 0)
                return;

            var content = kept.ToArray();
            // The byte order mark is part of the first line. It stays when that line is removed.
            if (HasBom(original) && !HasBom(content))
                content = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(content).ToArray();

            var temp = logPath + ".bcu-new";
            var backup = logPath + ".bcu-bak";
            // The file to change exists (it is held open), so files from an earlier stop can go
            TryDelete(temp);
            TryDelete(backup);
            try
            {
                using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    output.Write(content, 0, content.Length);
                    output.Flush(true);
                }

                BeforeSwap?.Invoke();

                var now = new FileInfo(logPath);
                if (now.Length != length || now.LastWriteTimeUtc != written || held.Length != length)
                    throw new IOException("The file of the launcher changed while it was read. Nothing was changed.");

                ReplaceFile(temp, logPath, backup);
            }
            catch (Exception)
            {
                // ReplaceFile can stop after it renamed the old file to the backup name and before the new file
                // took its place (error 1176). Then the old file goes back first, and the new file stays until it has.
                if (!File.Exists(logPath) && File.Exists(backup))
                {
                    try
                    {
                        File.Move(backup, logPath);
                    }
                    catch (Exception moveError) when (moveError is IOException or UnauthorizedAccessException)
                    {
                        Trace.WriteLine($"The record could not be put back from {backup}: {moveError}");
                    }
                }

                if (File.Exists(logPath))
                    TryDelete(temp);
                throw;
            }

            if (File.Exists(logPath))
                TryDelete(backup);
        }

        private static bool HasBom(byte[] bytes) =>
            bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A file that is left over is not an error
            }
        }

        private static bool IsLineOfInstallation(byte[] buffer, int offset, int count, string installationId)
        {
            // A byte order mark is only at the start of the file
            if (count >= 3 && buffer[offset] == 0xEF && buffer[offset + 1] == 0xBB && buffer[offset + 2] == 0xBF)
            {
                offset += 3;
                count -= 3;
            }

            try
            {
                var text = new UTF8Encoding(false, true).GetString(buffer, offset, count).Trim();
                if (text.Length == 0)
                    return false;

                using var document = JsonDocument.Parse(text);
                return document.RootElement.ValueKind == JsonValueKind.Object &&
                       document.RootElement.TryGetProperty("installationId", out var value) &&
                       value.ValueKind == JsonValueKind.String &&
                       string.Equals(value.GetString(), installationId, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is JsonException or DecoderFallbackException or ArgumentException)
            {
                // A line that is not understood is never removed
                return false;
            }
        }

        /// <summary>A running program. The path is read when needed, and the read can throw.</summary>
        internal sealed record RunningProgram(string Name, Func<string> GetPath);

        /// <summary>
        ///     The path of a program that runs from the folder, or null. A process whose path can not be read counts
        ///     as running when its name is the name of a program file in the folder.
        /// </summary>
        internal static string IsProgramRunningFrom(string folder) => FindRunningProgram(folder, EnumeratePrograms());

        private static IEnumerable<RunningProgram> EnumeratePrograms()
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    yield return new RunningProgram(process.ProcessName, () => process.MainModule?.FileName);
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        internal static string FindRunningProgram(string folder, IEnumerable<RunningProgram> programs)
        {
            HashSet<string> names = null;
            foreach (var program in programs)
            {
                try
                {
                    var path = program.GetPath();
                    if (!string.IsNullOrEmpty(path) && PathTools.IsPathAtOrInside(folder, path))
                        return path;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    names ??= ProgramNamesIn(folder);
                    if (names.Contains(program.Name))
                        return program.Name + ".exe";
                }
            }

            return null;
        }

        /// <summary>The names of the program files in the folder, without ".exe". Links are not followed.</summary>
        private static HashSet<string> ProgramNamesIn(string folder)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                AttributesToSkip = FileAttributes.ReparsePoint,
                IgnoreInaccessible = true
            };
            try
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*.exe", options))
                    names.Add(Path.GetFileNameWithoutExtension(file));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                // Without the list the unreadable process is not counted
            }

            return names;
        }
    }
}
