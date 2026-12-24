using StoreApps;
using UninstallTools.Properties;

namespace UninstallTools.Factory
{
    internal static class StoreAppErrors
    {
        /// <summary>
        /// Text for an exit code of the Store app helper. Returns false for codes that have no specific text.
        /// </summary>
        public static bool TryDescribe(int exitCode, out string text)
        {
            text = exitCode switch
            {
                RemovalCodes.Protected => Localisation.StoreApps_ErrorProtected,
                RemovalCodes.InUse => Localisation.StoreApps_ErrorInUse,
                RemovalCodes.HasDependents => Localisation.StoreApps_ErrorHasDependents,
                RemovalCodes.NotInstalledForUser => Localisation.StoreApps_ErrorNotInstalledForUser,
                RemovalCodes.NotFound => Localisation.StoreApps_ErrorNotFound,
                RemovalCodes.DependenciesUnknown => Localisation.StoreApps_ErrorDependenciesUnknown,
                RemovalCodes.OtherUsersNotListed => Localisation.StoreApps_ErrorOtherUsersNotListed,
                RemovalCodes.TimedOut => Localisation.StoreApps_ErrorTimedOut,
                RemovalCodes.DeprovisionFailed => Localisation.StoreApps_ErrorDeprovisionFailed,
                _ => null
            };
            return text != null;
        }
    }
}
