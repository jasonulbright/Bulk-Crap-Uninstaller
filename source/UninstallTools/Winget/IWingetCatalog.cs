using System.Collections.Generic;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Source of the package data that winget has about the installed programs.
    /// </summary>
    public interface IWingetCatalog
    {
        /// <summary>
        ///     Installed packages as winget sees them. Empty if winget is not available or fails.
        /// </summary>
        IReadOnlyList<WingetPackageInfo> GetInstalledPackages();
    }
}
