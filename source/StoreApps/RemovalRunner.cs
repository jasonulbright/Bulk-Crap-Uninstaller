using System;
using System.Collections.Generic;

namespace StoreApps
{
    /// <summary>
    /// Plans and performs the removal of one package. The planner is always consulted, so a package that must not
    /// be removed is refused here no matter what the caller asked for.
    /// </summary>
    public static class RemovalRunner
    {
        public static RemovalPlan Plan(IPackageCatalog catalog, string fullName, RemovalScope scope, string currentUserSid)
        {
            return RemovalPlanner.Plan(fullName, scope, ListAll(catalog), currentUserSid);
        }

        public static RemovalOutcome Run(IPackageCatalog catalog, IPackageRemover remover, string fullName,
            RemovalScope scope, string currentUserSid, TimeSpan timeout)
        {
            var plan = Plan(catalog, fullName, scope, currentUserSid);
            if (!plan.IsAllowed)
                return new RemovalOutcome(RemovalResult.Blocked, RemovalCodes.FromBlockReason(plan.Reason), plan.Reason.ToString());

            try
            {
                return remover.Remove(plan.FullName, scope, timeout);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var result = RemovalCodes.Classify(ex.HResult);
                return new RemovalOutcome(result == RemovalResult.Succeeded ? RemovalResult.Failed : result, ex.HResult, ex.Message);
            }
        }

        /// <summary>
        /// All packages including frameworks. Falls back to the current user if the other users cannot be listed,
        /// which can hide dependents that exist only for other users.
        /// </summary>
        private static IReadOnlyList<PackageRecord> ListAll(IPackageCatalog catalog)
        {
            try
            {
                return catalog.ListPackages(QueryScope.AllUsers, true);
            }
            catch (UnauthorizedAccessException)
            {
                return catalog.ListPackages(QueryScope.CurrentUser, true);
            }
        }
    }
}
