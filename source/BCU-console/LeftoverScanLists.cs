using System.Collections.Generic;
using System.Linq;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk;

namespace BCU_console
{
    /// <summary>
    ///     The two lists of applications that the leftover scan after an uninstall needs.
    /// </summary>
    internal sealed class LeftoverScanLists
    {
        /// <summary>
        ///     Every application of the scan before the uninstall. The scanners get all of them, so that the
        ///     rules for shared folders (suites, several entries at one folder) see every entry, also the packages of a bundle.
        /// </summary>
        public IList<ApplicationUninstallerEntry> ForScanners { get; private init; }

        /// <summary>
        ///     The applications that are still installed after the uninstall. The protection checks of the items use
        ///     this list. The packages that were removed with a bundle are not in it.
        /// </summary>
        public List<ApplicationUninstallerEntry> StillInstalled { get; private init; }

        /// <summary>The packages that are removed together with the removed bundles.</summary>
        public IReadOnlyList<ApplicationUninstallerEntry> RemovedWithBundles { get; private init; }

        public static LeftoverScanLists Create(IList<ApplicationUninstallerEntry> removed,
            IList<ApplicationUninstallerEntry> installed, bool isDryRun, UninstallVerifier verifier = null)
        {
            var withBundles = BurnBundleLocation.GetPackagesRemovedWith(removed, isDryRun, verifier);
            return new LeftoverScanLists
            {
                ForScanners = installed,
                RemovedWithBundles = withBundles,
                StillInstalled = installed.Where(x => !withBundles.Contains(x) && !removed.Contains(x)).ToList()
            };
        }
    }
}
