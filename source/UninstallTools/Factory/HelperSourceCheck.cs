/*
    Apache License Version 2.0
*/

using System;
using Klocman.Tools;

namespace UninstallTools.Factory
{
    /// <summary>
    /// Tells a store that is not installed apart from a store whose applications could not be listed.
    /// </summary>
    internal static class HelperSourceCheck
    {
        /// <summary>
        /// Why the list of a helper based source is incomplete, or null when it is complete.
        /// </summary>
        /// <param name="helperName">File name of the helper.</param>
        /// <param name="helperExists">The helper executable is present.</param>
        /// <param name="storeFound">The helper found the store.</param>
        /// <param name="listRead">The helper returned the list of applications.</param>
        /// <param name="storeIsRegistered">True when the store is installed according to the registry. Only called when the helper did not find the store.</param>
        public static string Problem(string helperName, bool helperExists, bool storeFound, bool listRead, Func<bool> storeIsRegistered)
        {
            if (!helperExists)
                return helperName + " is missing, the applications of this source are not listed";
            if (!storeFound)
                return storeIsRegistered() ? helperName + " failed although the store is installed" : null;
            return listRead ? null : helperName + " failed or timed out while it listed the applications";
        }

        public static bool AnyKeyExists(params string[] keyPaths)
        {
            foreach (var path in keyPaths)
            {
                try
                {
                    using var key = RegistryTools.OpenRegistryKey(path);
                    if (key != null)
                        return true;
                }
                catch (SystemException)
                {
                    // A key that can not be opened exists
                    return true;
                }
            }
            return false;
        }
    }
}
