/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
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

        private readonly Func<bool> _isApplicationInstalled;
        private readonly Func<ComAppIdScanner.ComClassesReader> _createReader;

        /// <param name="isApplicationInstalled">Tells if the application is still installed. Required: there is no way to skip the check.</param>
        public ComAppIdJunk(string fullRegKeyPath, string installLocation, ApplicationUninstallerEntry application, IJunkCreator source,
            Func<bool> isApplicationInstalled)
            : this(fullRegKeyPath, installLocation, application, source, isApplicationInstalled, null)
        {
        }

        /// <param name="createReader">Creates the reader of the registry for the check at deletion. Null reads the real registry.</param>
        internal ComAppIdJunk(string fullRegKeyPath, string installLocation, ApplicationUninstallerEntry application, IJunkCreator source,
            Func<bool> isApplicationInstalled, Func<ComAppIdScanner.ComClassesReader> createReader)
            : base(fullRegKeyPath, application, source)
        {
            InstallLocation = installLocation;
            _isApplicationInstalled = isApplicationInstalled ?? throw new ArgumentNullException(nameof(isApplicationInstalled));
            _createReader = createReader;
        }

        /// <summary>
        /// Delete the key only if the rules still show that nothing outside the install location uses it. A program can register a class
        /// that names the AppID between the scan and the deletion.
        /// </summary>
        public override void Delete()
        {
            // The key is already gone, for example when the item of the other view of the registry was deleted first
            if (!RegKeyExists()) return;

            // The uninstall can fail and leave the application installed, and then it still needs its keys
            if (_isApplicationInstalled())
                throw new IOException($"The AppID key \"{FullRegKeyPath}\" is kept: the application is still installed");

            try
            {
                var problem = ComAppIdScanner.GetReasonToKeep(FullRegKeyPath, InstallLocation, _createReader);
                if (problem != null)
                    throw new IOException($"The AppID key \"{FullRegKeyPath}\" is kept: {problem}");

                base.Delete();
            }
            catch
            {
                // After a failure the next key is checked against a new read of the registry
                ComAppIdScanner.InvalidateSnapshot();
                throw;
            }
        }
    }
}
