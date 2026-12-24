using System;
using System.Collections.Generic;
using System.Linq;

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
            return Plan(Inventory.Load(catalog), fullName, scope, currentUserSid);
        }

        private static RemovalPlan Plan(Inventory inventory, string fullName, RemovalScope scope, string currentUserSid)
        {
            return RemovalPlanner.Plan(fullName, scope, inventory.Packages, currentUserSid, inventory.Dropped, inventory.AllUsersListed);
        }

        /// <param name="deprovision">
        /// After a successful removal for all users, also stop Windows from installing the package family for new
        /// users. Ignored if the package is not provisioned, or if another non-resource package of the family is still installed or
        /// staged, because new users should keep getting that one. A removal that failed is never followed by this.
        /// </param>
        public static RemovalOutcome Run(IPackageCatalog catalog, IPackageRemover remover, string fullName,
            RemovalScope scope, string currentUserSid, TimeSpan timeout, bool deprovision = false)
        {
            var inventory = Inventory.Load(catalog);
            var plan = Plan(inventory, fullName, scope, currentUserSid);
            if (!plan.IsAllowed)
                return new RemovalOutcome(RemovalResult.Blocked, RemovalCodes.FromBlockReason(plan.Reason), plan.Reason.ToString());

            try
            {
                var outcome = remover.Remove(plan.FullName, scope, timeout);
                if (!outcome.IsSuccess || !deprovision || scope != RemovalScope.AllUsers || !plan.Package.IsProvisioned)
                    return outcome;

                var familyHasOtherPackages = inventory.Packages.Any(p =>
                    p.Kind != PackageKind.Resource
                    && !string.Equals(p.FullName, plan.FullName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(p.FamilyName, plan.Package.FamilyName, StringComparison.OrdinalIgnoreCase));
                if (familyHasOtherPackages)
                    return outcome;

                var deprovisioned = remover.Deprovision(plan.Package.FamilyName, timeout);
                return deprovisioned.IsSuccess
                    ? outcome
                    : new RemovalOutcome(RemovalResult.Failed, RemovalCodes.DeprovisionFailed,
                        $"{StoreAppProtocol.FormatHResult(deprovisioned.HResult)} {deprovisioned.ErrorText}".Trim());
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var result = RemovalCodes.Classify(ex.HResult);
                return new RemovalOutcome(result == RemovalResult.Succeeded ? RemovalResult.Failed : result, ex.HResult, ex.Message);
            }
        }

        /// <summary>
        /// All packages including frameworks, read without display information. Falls back to the current user if
        /// the other users cannot be listed, which can hide dependents that exist only for other users.
        /// </summary>
        private sealed record Inventory(IReadOnlyList<PackageRecord> Packages, int Dropped, bool AllUsersListed)
        {
            public static Inventory Load(IPackageCatalog catalog)
            {
                try
                {
                    var all = catalog.ListPackages(QueryScope.AllUsers, true, true);
                    return new Inventory(all, catalog.DroppedPackages, true);
                }
                catch (UnauthorizedAccessException)
                {
                    var current = catalog.ListPackages(QueryScope.CurrentUser, true, true);
                    return new Inventory(current, catalog.DroppedPackages, false);
                }
            }
        }
    }
}
