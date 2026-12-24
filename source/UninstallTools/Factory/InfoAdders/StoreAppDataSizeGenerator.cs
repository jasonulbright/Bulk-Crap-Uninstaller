using System;
using System.Diagnostics;
using System.IO;
using Klocman.IO;

namespace UninstallTools.Factory.InfoAdders
{
    /// <summary>
    ///     Measures the data folder of a Store app for the current user. The size of the package files is
    ///     measured from the install location like for every other entry.
    /// </summary>
    public class StoreAppDataSizeGenerator : IMissingInfoAdder
    {
        private readonly Func<string> _getLocalApplicationData;
        private readonly Func<string, long> _getDirectorySize;

        public StoreAppDataSizeGenerator()
            : this(() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                DirectorySizeTools.GetDirectorySizeInBytes)
        {
        }

        internal StoreAppDataSizeGenerator(Func<string> getLocalApplicationData, Func<string, long> getDirectorySize)
        {
            _getLocalApplicationData = getLocalApplicationData;
            _getDirectorySize = getDirectorySize;
        }

        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            if (target.UninstallerKind != UninstallerType.StoreApp || target.StorePackage == null) return;

            // A size that is already set comes from the entry of an earlier scan and can be out of date
            target.StoreAppDataSize = FileSize.Empty;

            try
            {
                var folder = StoreAppDisplay.GetDataFolder(target.StorePackage, _getLocalApplicationData());
                if (folder == null || !Directory.Exists(folder)) return;

                target.StoreAppDataSize = FileSize.FromBytes(_getDirectorySize(folder));
            }
            catch (Exception ex)
            {
                // The size stays unknown
                Trace.WriteLine(ex);
            }
        }

        public string[] RequiredValueNames { get; } = { nameof(ApplicationUninstallerEntry.StorePackage) };
        public bool RequiresAllValues { get; } = true;
        public bool AlwaysRun { get; } = true;
        public string[] CanProduceValueNames { get; } = { nameof(ApplicationUninstallerEntry.StoreAppDataSize) };
        public InfoAdderPriority Priority { get; } = InfoAdderPriority.RunLast;
    }
}
