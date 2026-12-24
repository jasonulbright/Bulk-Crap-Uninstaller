/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using StoreApps;

namespace StoreAppHelper
{
    public static class AppManager
    {
        /// <summary>
        /// Text for every package that the original line based output listed.
        /// </summary>
        public static IEnumerable<PackageRecord> QueryApps(IPackageCatalog catalog)
        {
            return LegacyAppFormat.SelectListed(catalog.ListPackages(QueryScope.CurrentUser, false));
        }
    }
}
