using System.Collections.Generic;

namespace StoreApps
{
    /// <summary>
    /// Which registrations a package listing covers.
    /// </summary>
    public enum QueryScope
    {
        CurrentUser,
        AllUsers
    }

    /// <summary>
    /// Read-only source of installed package information. The only production implementation talks to the
    /// Windows deployment service; tests use fakes.
    /// </summary>
    public interface IPackageCatalog
    {
        /// <summary>
        /// List installed packages. Implementations may throw <see cref="System.UnauthorizedAccessException"/>
        /// if the scope needs rights that the caller does not have.
        /// </summary>
        /// <param name="scope">Whose registrations to list.</param>
        /// <param name="includeComponents">Also list framework, resource and optional packages. Otherwise only main packages are returned.</param>
        IReadOnlyList<PackageRecord> ListPackages(QueryScope scope, bool includeComponents);

        /// <summary>
        /// Package family names that Windows provisions for new users.
        /// </summary>
        IReadOnlyList<string> ListProvisionedFamilies();
    }
}
