/*
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    /// <summary>
    ///     Lists the games that the Epic Games launcher records as installed. The launcher has no command line to
    ///     uninstall a game, so the entry runs EpicHelper.exe. The helper deletes the folder of the game and then
    ///     the record of the launcher (see <see cref="Uninstaller.EpicGamesRemoval" />).
    /// </summary>
    public class EpicGamesFactory : IIndependantUninstallerFactory
    {
        public const string HelperName = "EpicHelper.exe";

        internal static string HelperFilePath => HelperPath;

        private static string HelperPath { get; } = Path.Combine(UninstallToolsGlobalConfig.AssemblyLocation, HelperName);

        public IList<ApplicationUninstallerEntry> GetUninstallerEntries(ListGenerationProgress.ListGenerationCallback progressCallback)
        {
            var read = EpicGamesReader.Read(EpicGamesLocations.Default());
            foreach (var problem in read.Problems)
                ApplicationUninstallerFactory.ReportSourceFailure(nameof(EpicGamesFactory), "A record of the Epic Games launcher could not be read: " + problem);

            if (read.Games.Count > 0 && !File.Exists(HelperPath))
                ApplicationUninstallerFactory.ReportSourceFailure(nameof(EpicGamesFactory), HelperName + " is missing, the games of the Epic Games launcher are listed but they can not be removed");

            return CreateEntries(read.Games, HelperPath);
        }

        internal static IList<ApplicationUninstallerEntry> CreateEntries(IEnumerable<EpicGameRecord> games, string helperPath)
        {
            var results = new List<ApplicationUninstallerEntry>();
            foreach (var game in games)
            {
                // The helper is the only way to remove the game. Without it the entry is listed but not removable.
                var command = GetCommand(game.Id, helperPath);
                var entry = new ApplicationUninstallerEntry
                {
                    RatingId = game.Id,
                    UninstallString = command,
                    QuietUninstallString = command + " /silent",
                    IsValid = true,
                    UninstallerKind = UninstallerType.EpicGames,
                    InstallLocation = game.InstallLocation,
                    DisplayVersion = ApplicationEntryTools.CleanupDisplayVersion(game.Version),
                    Publisher = game.Publisher
                };

                if (game.SizeBytes is { } size)
                    entry.EstimatedSize = Klocman.IO.FileSize.FromBytes(size);

                var executable = string.IsNullOrEmpty(game.LaunchExecutable) || !Directory.Exists(game.InstallLocation)
                    ? null
                    : Path.Combine(game.InstallLocation, game.LaunchExecutable);
                if (executable != null && File.Exists(executable))
                {
                    ExecutableAttributeExtractor.FillInformationFromFileAttribs(entry, executable, true);
                    entry.DisplayIcon = executable;
                }

                // The launcher gives the name. The file attributes of the program are the fallback.
                if (!string.IsNullOrWhiteSpace(game.DisplayName))
                    entry.RawDisplayName = game.DisplayName;
                else if (string.IsNullOrEmpty(entry.RawDisplayName))
                    entry.RawDisplayName = !string.IsNullOrEmpty(game.LaunchExecutable)
                        ? Path.GetFileNameWithoutExtension(game.LaunchExecutable)
                        : Path.GetFileName(game.InstallLocation);

                if (Directory.Exists(game.InstallLocation))
                    entry.InstallDate = Directory.GetCreationTime(game.InstallLocation);

                results.Add(entry);
            }

            return results;
        }

        internal static string GetCommand(string gameId) => GetCommand(gameId, HelperPath);

        internal static string GetCommand(string gameId, string helperPath) => $"\"{helperPath}\" remove \"{gameId}\"";

        public bool IsEnabled() => UninstallToolsGlobalConfig.ScanEpic;
        public string DisplayName => Localisation.Progress_AppStores_Epic;
    }
}
