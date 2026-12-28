/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Klocman.Tools;

namespace UninstallTools.Factory
{
    /// <summary>The two ways in which an Epic Games launcher records an installed game.</summary>
    internal enum EpicRecordKind
    {
        /// <summary>One <c>.item</c> file for each game in the folder <c>Data\Manifests</c> of the launcher.</summary>
        ItemFile,

        /// <summary>
        ///     One entry for each game in the file <c>installations.jsonl</c> in the data folder of the newer launcher
        ///     (the folder <c>com.epicgames.eglv2</c>).
        /// </summary>
        InstallationLog
    }

    /// <summary>A game that the launcher of Epic Games lists as installed.</summary>
    internal sealed class EpicGameRecord
    {
        public EpicRecordKind Kind { get; init; }

        /// <summary>Identifier of the game inside the launcher: the file name of the item, or the installation id.</summary>
        public string Id { get; init; }

        /// <summary>The name of the game for the store of Epic: "AppName" of an item, "artifactId" of an installation.</summary>
        public string ArtifactId { get; init; }

        public string DisplayName { get; init; }
        public string Publisher { get; init; }
        public string InstallLocation { get; init; }
        public string LaunchExecutable { get; init; }
        public string Version { get; init; }
        public long? SizeBytes { get; init; }

        /// <summary>The <c>.item</c> file, or the file <c>installations.jsonl</c>.</summary>
        public string RecordPath { get; init; }

        /// <summary>The data folder of the newer launcher. Null for an item file.</summary>
        public string LauncherDataFolder { get; init; }
    }

    internal sealed class EpicGamesLocations
    {
        /// <summary>Folder that holds the <c>.item</c> files. It does not have to exist.</summary>
        public string ItemFolder { get; init; }

        /// <summary>Data folder of the newer launcher. It does not have to exist.</summary>
        public string LauncherDataFolder { get; init; }

        /// <summary>
        ///     The uninstall key of the current user in the registry (below HKEY_CURRENT_USER). The newer launcher
        ///     adds one key for each game to it.
        /// </summary>
        public string UninstallKeyPath { get; init; } = DefaultUninstallKeyPath;

        public const string DefaultUninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

        /// <summary>The prefix of the name of the uninstall key of a game: "EpicGames-" and the artifact id.</summary>
        public const string UninstallKeyPrefix = "EpicGames-";

        /// <summary>Replaces the folders of this computer. Only the tests set it.</summary>
        internal static EpicGamesLocations Override { get; set; }

        public static EpicGamesLocations Default()
        {
            if (Override != null)
                return Override;

            string dataFolder = null;
            try
            {
                using var key = RegistryTools.OpenRegistryKey(@"HKEY_CURRENT_USER\SOFTWARE\Epic Games\EpicGamesLauncher");
                dataFolder = key?.GetValue("AppDataPath") as string;
            }
            catch (SystemException)
            {
                // The key is only a hint. The default folder is tried next.
            }

            if (string.IsNullOrWhiteSpace(dataFolder))
                dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "com.epicgames.eglv2");

            return new EpicGamesLocations
            {
                ItemFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "Epic", "EpicGamesLauncher", "Data", "Manifests"),
                LauncherDataFolder = dataFolder
            };
        }
    }

    /// <summary>Lets the helper program check an id without access to the internal reader.</summary>
    public static class EpicGamesIdCheck
    {
        public static bool IsValid(string id) => EpicGamesReader.IsValidId(id);
    }

    internal sealed class EpicReadResult
    {
        public List<EpicGameRecord> Games { get; } = new();

        /// <summary>A record file that exists but could not be read. The list of games may be incomplete.</summary>
        public List<string> Problems { get; } = new();
    }

    /// <summary>Reads the files in which the launcher of Epic Games records the installed games. Never throws.</summary>
    internal static class EpicGamesReader
    {
        public const string InstallationLogName = "installations.jsonl";

        /// <summary>
        ///     An id of a game is used in a command line, in a file name and in a registry key name. Only these
        ///     characters are accepted, and ".." is not.
        /// </summary>
        internal static bool IsValidId(string id) =>
            !string.IsNullOrEmpty(id) && id.Length <= 128 && !id.Contains("..") &&
            id.All(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '.' or '-');

        public static EpicReadResult Read(EpicGamesLocations locations)
        {
            var result = new EpicReadResult();
            ReadItemFiles(locations.ItemFolder, result);
            ReadInstallationLog(locations.LauncherDataFolder, result);
            return result;
        }

        private static void ReadItemFiles(string folder, EpicReadResult result)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return;

            string[] files;
            try
            {
                files = Directory.GetFiles(folder, "*.item");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                result.Problems.Add($"{folder}: {ex.Message}");
                return;
            }

            foreach (var file in files)
            {
                try
                {
                    using var document = JsonDocument.Parse(ReadAllTextShared(file));
                    var root = document.RootElement;
                    var appName = GetString(root, "AppName");
                    var mainGame = GetString(root, "MainGameAppName");

                    // Add-on content has its own item in the same folder as the game. It is not a game.
                    if (!string.IsNullOrEmpty(mainGame) && !string.Equals(mainGame, appName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var location = NormalizeFolder(GetString(root, "InstallLocation"));
                    if (!IsValidId(appName) || string.IsNullOrEmpty(location))
                        continue;

                    result.Games.Add(new EpicGameRecord
                    {
                        Kind = EpicRecordKind.ItemFile,
                        Id = appName,
                        ArtifactId = appName,
                        DisplayName = GetString(root, "DisplayName"),
                        InstallLocation = location,
                        LaunchExecutable = GetString(root, "LaunchExecutable"),
                        SizeBytes = GetLong(root, "InstallSize"),
                        RecordPath = file
                    });
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    result.Problems.Add($"{file}: {ex.Message}");
                }
            }
        }

        private static void ReadInstallationLog(string dataFolder, EpicReadResult result)
        {
            if (string.IsNullOrEmpty(dataFolder))
                return;

            var logPath = Path.Combine(dataFolder, InstallationLogName);
            if (!File.Exists(logPath))
                return;

            try
            {
                // The last line of an installation is its current state. An installation that is not complete is
                // still being installed or removed by the launcher, so it is not listed.
                var latest = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
                var order = new List<string>();
                foreach (var line in ReadAllLinesShared(logPath))
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    JsonElement entry;
                    try
                    {
                        using var lineDocument = JsonDocument.Parse(line.TrimStart('\uFEFF'));
                        entry = lineDocument.RootElement.Clone();
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        result.Problems.Add($"{logPath}: a line is not valid JSON");
                        continue;
                    }

                    var id = GetString(entry, "installationId");
                    if (!IsValidId(id))
                        continue;

                    if (!latest.ContainsKey(id))
                        order.Add(id);
                    latest[id] = entry;
                }

                if (order.Count == 0)
                    return;

                var catalog = ReadCatalog(dataFolder);
                foreach (var id in order)
                {
                    var entry = latest[id];
                    if (!GetBool(entry, "complete"))
                        continue;

                    var location = NormalizeFolder(GetString(entry, "dir"));
                    if (string.IsNullOrEmpty(location))
                        continue;

                    catalog.TryGetValue(GetString(entry, "itemId") ?? string.Empty, out var item);
                    result.Games.Add(new EpicGameRecord
                    {
                        Kind = EpicRecordKind.InstallationLog,
                        Id = id,
                        ArtifactId = IsValidId(GetString(entry, "artifactId")) ? GetString(entry, "artifactId") : null,
                        DisplayName = item?.Title,
                        Publisher = item?.Developer,
                        InstallLocation = location,
                        LaunchExecutable = GetString(entry, "launchExecutable"),
                        Version = GetString(entry, "version"),
                        SizeBytes = ReadInstallSize(dataFolder, id),
                        RecordPath = logPath,
                        LauncherDataFolder = dataFolder
                    });
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                result.Problems.Add($"{logPath}: {ex.Message}");
            }
        }

        /// <summary>The lines of a file that the launcher can have open.</summary>
        /// <summary>Reads a file that the launcher can have open for writing.</summary>
        internal static string ReadAllTextShared(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        internal static IEnumerable<string> ReadAllLinesShared(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var lines = new List<string>();
            string line;
            while ((line = reader.ReadLine()) != null)
                lines.Add(line);
            return lines;
        }

        private sealed record CatalogItem(string Title, string Developer);

        /// <summary>
        ///     The names of the games. The launcher keeps them in a cache of its catalog, not in the record of the
        ///     installation. A missing or unreadable cache only means that the games have no title.
        /// </summary>
        private static Dictionary<string, CatalogItem> ReadCatalog(string dataFolder)
        {
            var titles = new Dictionary<string, CatalogItem>(StringComparer.OrdinalIgnoreCase);
            var path = Path.Combine(dataFolder, "cache", "prod", "catalog-cache.json");
            try
            {
                if (!File.Exists(path))
                    return titles;

                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var document = JsonDocument.Parse(stream);
                if (!document.RootElement.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Object)
                    return titles;

                foreach (var property in items.EnumerateObject())
                {
                    if (property.Value.ValueKind == JsonValueKind.Object &&
                        property.Value.TryGetProperty("item", out var item) && item.ValueKind == JsonValueKind.Object)
                        titles[property.Name] = new CatalogItem(GetString(item, "title"), GetString(item, "developer"));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                                           or InvalidOperationException)
            {
                // The cache is optional
            }

            return titles;
        }

        private static long? ReadInstallSize(string dataFolder, string installationId)
        {
            try
            {
                var path = Path.Combine(dataFolder, "cache", "manifest-summaries", installationId + ".json");
                if (!File.Exists(path))
                    return null;

                using var document = JsonDocument.Parse(ReadAllTextShared(path));
                return GetLong(document.RootElement, "installSize");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                                           or ArgumentException)
            {
                return null;
            }
        }

        /// <summary>An absolute path with backslashes and no trailing separator, or null if the text is not a full path.</summary>
        internal static string NormalizeFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                var text = path.Trim().Replace('/', '\\');
                if (!Path.IsPathFullyQualified(text))
                    return null;

                var full = Path.GetFullPath(text);
                return PathTools.IsDriveRoot(full) ? full : full.TrimEnd('\\');
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static string GetString(JsonElement element, string name) =>
            element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

        private static bool GetBool(JsonElement element, string name) =>
            element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.True;

        private static long? GetLong(JsonElement element, string name)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value))
                return null;

            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number) && number >= 0)
                return number;
            return null;
        }
    }
}
