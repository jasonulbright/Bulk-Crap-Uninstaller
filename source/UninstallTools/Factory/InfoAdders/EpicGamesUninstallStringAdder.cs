/*
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using UninstallTools.Uninstaller;

namespace UninstallTools.Factory.InfoAdders
{
    /// <summary>
    ///     The newer Epic Games launcher adds an uninstall key to the registry for each game. Its command opens the
    ///     launcher, which then asks the user and removes the game. It has no quiet form, and it works only when the
    ///     launcher can start. For a game that the launcher records, this adder replaces that command with the
    ///     command of EpicHelper.exe (the same as the source of Epic games gives), so that the game is removed by the
    ///     same rules whichever source found it. The registry key stays on the entry, and EpicHelper.exe removes it.
    /// </summary>
    public class EpicGamesUninstallStringAdder : IMissingInfoAdder
    {
        internal const string LauncherCommandMarker = "com.epicgames.launcher://";

        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            if (!IsEpicLauncherKey(target))
                return;

            // Without the helper the command of the launcher stays: it is the only way to remove the game
            if (!File.Exists(EpicGamesFactory.HelperFilePath))
                return;

            var read = EpicGamesReader.Read(EpicGamesLocations.Default());
            var keyArtifact = target.RegistryKeyName.Substring(EpicGamesLocations.UninstallKeyPrefix.Length);
            var game = read.Games.FirstOrDefault(x =>
                string.Equals(x.ArtifactId, keyArtifact, StringComparison.OrdinalIgnoreCase) &&
                Klocman.Tools.PathTools.PathsEqual(x.InstallLocation, target.InstallLocation));
            if (game == null)
                return;

            var command = EpicGamesFactory.GetCommand(game.Id);
            target.UninstallerKind = UninstallerType.EpicGames;
            target.RatingId = game.Id;
            target.UninstallString = command;
            target.QuietUninstallString = command + " /silent";
        }

        internal static bool IsEpicLauncherKey(ApplicationUninstallerEntry target) =>
            target.UninstallerKind == UninstallerType.Unknown && target.IsRegistered &&
            !string.IsNullOrEmpty(target.RegistryKeyName) &&
            target.RegistryKeyName.StartsWith(EpicGamesLocations.UninstallKeyPrefix, StringComparison.OrdinalIgnoreCase) &&
            target.UninstallString?.Contains(LauncherCommandMarker, StringComparison.OrdinalIgnoreCase) == true;

        public string[] RequiredValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.RegistryKeyName),
            nameof(ApplicationUninstallerEntry.UninstallString)
        };

        public bool RequiresAllValues { get; } = true;
        public bool AlwaysRun { get; } = true;

        public string[] CanProduceValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.UninstallString),
            nameof(ApplicationUninstallerEntry.QuietUninstallString)
        };

        public InfoAdderPriority Priority { get; } = InfoAdderPriority.Normal;
    }
}
