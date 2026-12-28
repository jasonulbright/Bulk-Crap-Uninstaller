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
    ///     deletes the folder of the game and then the record of the launcher. The rules in
    ///     <see cref="GetRefusalReason(EpicGamesLocations, string, string, Func{string, bool})" /> run before anything is deleted.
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

        public const string InUseFormat =
            "A program runs from the folder of the game ({0}), so the game was not removed. Close the program and try again.";

        /// <summary>Why the entry is not removed, or null if it is not an Epic Games entry or if it can be removed.</summary>
        public static string GetRefusalReason(ApplicationUninstallerEntry entry)
        {
            if (entry == null || entry.UninstallerKind != UninstallerType.EpicGames)
                return null;

            return GetRefusalReason(EpicGamesLocations.Default(), entry.RatingId, entry.InstallLocation, IsProgramRunningFrom);
        }

        /// <param name="locations">Where the records of the launcher are.</param>
        /// <param name="id">Identifier of the game in the records of the launcher.</param>
        /// <param name="expectedLocation">
        ///     The folder that the caller wants to delete. It must be the folder of the record, in the same path.
        ///     Null when the caller has no folder of its own.
        /// </param>
        /// <param name="isProgramRunningFrom">Gives the path of a program that runs from the folder, or null.</param>
        internal static string GetRefusalReason(EpicGamesLocations locations, string id, string expectedLocation,
            Func<string, string> isProgramRunningFrom)
        {
            var read = EpicGamesReader.Read(locations);
            var record = string.IsNullOrEmpty(id)
                ? null
                : read.Games.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
            if (record == null)
                return read.Problems.Count > 0 ? UnreadableRecordReason : NoRecordReason;

            if (expectedLocation != null)
            {
                var expected = EpicGamesReader.NormalizeFolder(expectedLocation);
                if (expected == null || !PathTools.PathsEqual(expected, record.InstallLocation))
                    return OtherLocationReason;
            }

            // The checks for a drive root, the folders of Windows and of the user, a link, and a folder that holds
            // several applications are the same as for every application that is removed by deleting its folder
            if (SimpleDeleteGuard.GetRefusalReason(record.InstallLocation) is { } folderReason)
                return folderReason;

            foreach (var dataFolder in new[] { locations.LauncherDataFolder, locations.ItemFolder })
            {
                if (!string.IsNullOrEmpty(dataFolder) && PathTools.IsPathAtOrInside(record.InstallLocation, dataFolder))
                    return LauncherDataReason;
            }

            if (read.Games.Any(x => !ReferenceEquals(x, record) &&
                                    !PathTools.PathsEqual(x.InstallLocation, record.InstallLocation) &&
                                    PathTools.IsPathAtOrInside(record.InstallLocation, x.InstallLocation)))
                return NestedGameReason;

            if (Directory.Exists(record.InstallLocation) && isProgramRunningFrom?.Invoke(record.InstallLocation) is { } running)
                return string.Format(InUseFormat, Path.GetFileName(running));

            return null;
        }

        /// <summary>The message of an exit code of EpicHelper.exe, or false if the code is not one of its codes.</summary>
        internal static bool TryDescribe(int exitCode, out string message)
        {
            switch (exitCode)
            {
                case ExitRefused:
                    message = "The removal of the Epic Games game was refused. Nothing was deleted. Run EpicHelper.exe by hand to see the reason.";
                    return true;
                case ExitFilesLeft:
                    message = "Some files of the Epic Games game could not be deleted. The launcher record was kept, so the launcher still lists the game.";
                    return true;
                case ExitRecordLeft:
                    message = "The folder of the Epic Games game was deleted, but its record in the launcher could not be removed.";
                    return true;
                default:
                    message = null;
                    return false;
            }
        }

        /// <summary>
        ///     Checks the rules, deletes the folder of the game, and then removes its record. The record stays when
        ///     the folder could not be deleted completely.
        /// </summary>
        /// <returns>0 or one of the exit codes of this class. The reason is written to <paramref name="log" />.</returns>
        public static int Remove(string id, TextWriter log) =>
            Remove(EpicGamesLocations.Default(), id, log, IsProgramRunningFrom);

        internal static int Remove(EpicGamesLocations locations, string id, TextWriter log,
            Func<string, string> isProgramRunningFrom)
        {
            var refusal = GetRefusalReason(locations, id, null, isProgramRunningFrom);
            if (refusal != null)
            {
                log.WriteLine(refusal);
                return ExitRefused;
            }

            var record = EpicGamesReader.Read(locations).Games
                .First(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));

            if (Directory.Exists(record.InstallLocation))
            {
                try
                {
                    DeleteFolder(record.InstallLocation);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                    log.WriteLine($"The folder of the game was not deleted completely: {ex.Message}");
                    return ExitFilesLeft;
                }
            }

            try
            {
                RemoveRecord(locations, record);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException
                                           or JsonException or ArgumentException)
            {
                log.WriteLine($"The record of the game in the launcher was not removed: {ex.Message}");
                return ExitRecordLeft;
            }

            return 0;
        }

        private static void DeleteFolder(string path)
        {
            try
            {
                Directory.Delete(path, true);
            }
            catch (UnauthorizedAccessException)
            {
                // Read-only files stop the delete. The attribute is cleared for the files inside the folder only.
                foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(path, true);
            }
        }

        private static void RemoveRecord(EpicGamesLocations locations, EpicGameRecord record)
        {
            RemoveUninstallKey(locations, record);

            if (record.Kind == EpicRecordKind.ItemFile)
            {
                // Content that is added to the game has its own item with the same folder
                foreach (var file in Directory.GetFiles(locations.ItemFolder, "*.item"))
                {
                    if (ItemHasLocation(file, record.InstallLocation))
                        File.Delete(file);
                }
                return;
            }

            RemoveInstallationLines(record.RecordPath, record.Id);

            var summary = Path.Combine(record.LauncherDataFolder, "cache", "manifest-summaries", record.Id + ".json");
            if (File.Exists(summary))
                File.Delete(summary);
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
                using var document = JsonDocument.Parse(File.ReadAllText(itemFile, Encoding.UTF8));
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

        /// <summary>
        ///     Writes the file again without the lines of one installation. The other lines, the line order and the
        ///     line ends stay as they are. The new file replaces the old file in one step.
        /// </summary>
        internal static void RemoveInstallationLines(string logPath, string installationId)
        {
            var original = File.ReadAllText(logPath, new UTF8Encoding(false));
            var lineEnd = original.Contains("\r\n") ? "\r\n" : "\n";
            var kept = new List<string>();
            foreach (var line in original.Split('\n').Select(x => x.TrimEnd('\r')))
            {
                if (line.Length == 0)
                    continue;

                if (!IsLineOfInstallation(line, installationId))
                    kept.Add(line);
            }

            var temporary = logPath + ".bcu-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            try
            {
                File.WriteAllText(temporary, kept.Count == 0 ? string.Empty : string.Join(lineEnd, kept) + lineEnd,
                    new UTF8Encoding(false));
                File.Replace(temporary, logPath, null);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        private static bool IsLineOfInstallation(string line, string installationId)
        {
            try
            {
                using var document = JsonDocument.Parse(line);
                return document.RootElement.ValueKind == JsonValueKind.Object &&
                       document.RootElement.TryGetProperty("installationId", out var value) &&
                       value.ValueKind == JsonValueKind.String &&
                       string.Equals(value.GetString(), installationId, StringComparison.OrdinalIgnoreCase);
            }
            catch (JsonException)
            {
                // A line that is not understood is never removed
                return false;
            }
        }

        /// <summary>The path of a program that runs from the folder, or null. A process that can not be read is skipped.</summary>
        internal static string IsProgramRunningFrom(string folder)
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (!string.IsNullOrEmpty(path) && PathTools.IsPathAtOrInside(folder, path))
                        return path;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // Access is denied for system processes. They do not run from the folder of a game.
                }
                finally
                {
                    process.Dispose();
                }
            }

            return null;
        }
    }
}
