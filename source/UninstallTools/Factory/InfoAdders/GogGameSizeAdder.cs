/*
    Apache License Version 2.0
*/

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using Klocman.IO;
using Klocman.Tools;

namespace UninstallTools.Factory.InfoAdders
{
    /// <summary>
    ///     Gives a game that GOG Galaxy installed its real size. The Inno Setup uninstaller of such a game
    ///     registers the size of the files that the installer itself wrote, not the game data that Galaxy
    ///     downloaded into the same folder. The registered size is a few megabytes for a game of many gigabytes.
    /// </summary>
    public class GogGameSizeAdder : IMissingInfoAdder
    {
        /// <summary>The file that GOG puts in the folder of every game it installs: "goggame-" and the product id.</summary>
        internal const string InfoFilePattern = "goggame-*.info";

        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            try
            {
                if (!IsGogGameFolder(target.InstallLocation) || UninstallToolsGlobalConfig.IsSystemDirectory(target.InstallLocation))
                    return;

                var folderSize = FileSize.FromBytes(DirectorySizeTools.GetDirectorySizeInBytes(target.InstallLocation));

                // Never make the size smaller than what the uninstaller registered
                if (folderSize.GetKbSize() > target.EstimatedSize.GetKbSize())
                    target.EstimatedSize = folderSize;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
                Trace.WriteLine(ex);
            }
        }

        internal static bool IsGogGameFolder(string installLocation)
        {
            if (string.IsNullOrWhiteSpace(installLocation) || !Directory.Exists(installLocation))
                return false;

            try
            {
                foreach (var file in Directory.EnumerateFiles(installLocation, InfoFilePattern, SearchOption.TopDirectoryOnly))
                {
                    // "goggame-" + digits + ".info"
                    var id = Path.GetFileNameWithoutExtension(file).Substring("goggame-".Length);
                    if (id.Length > 0 && id.All(char.IsDigit))
                        return true;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                // A folder that can not be read is not changed
            }

            return false;
        }

        public string[] RequiredValueNames { get; } = { nameof(ApplicationUninstallerEntry.InstallLocation) };
        public bool RequiresAllValues { get; } = true;
        public bool AlwaysRun { get; } = true;
        public string[] CanProduceValueNames { get; } = { nameof(ApplicationUninstallerEntry.EstimatedSize) };
        public InfoAdderPriority Priority { get; } = InfoAdderPriority.RunLast;
    }
}
