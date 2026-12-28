/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System.IO;
using UninstallTools.Junk.Finders.Registry;

namespace UninstallTools.Junk.Containers
{
    /// <summary>
    /// An AppID key below a classes key. Other classes can name an AppID, so the key is checked again at the moment it is deleted.
    /// </summary>
    public class ComAppIdJunk : RegistryKeyJunk
    {
        /// <summary>The install location of the application that the key was found for.</summary>
        public string InstallLocation { get; }

        public ComAppIdJunk(string fullRegKeyPath, string installLocation, ApplicationUninstallerEntry application, IJunkCreator source)
            : base(fullRegKeyPath, application, source)
        {
            InstallLocation = installLocation;
        }

        /// <summary>
        /// Delete the key only if the rules still show that nothing outside the install location uses it. A program can register a class
        /// that names the AppID between the scan and the deletion.
        /// </summary>
        public override void Delete()
        {
            // The key is already gone, for example when the item of the other view of the registry was deleted first
            if (!RegKeyExists()) return;

            var problem = ComAppIdScanner.GetReasonToKeep(FullRegKeyPath, InstallLocation);
            if (problem != null)
                throw new IOException($"The AppID key \"{FullRegKeyPath}\" is kept: {problem}");

            base.Delete();
        }
    }
}
