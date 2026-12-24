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

        /// <summary>
        ///     Problems of the last call to <see cref="GetInstalledPackages" /> that make the result incomplete or
        ///     empty, as text for the user. Empty if the call went well.
        /// </summary>
        IReadOnlyList<string> LastMessages => System.Array.Empty<string>();
    }
}
