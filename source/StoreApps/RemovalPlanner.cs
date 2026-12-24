using System;
using System.Collections.Generic;
using System.Linq;

namespace StoreApps
{
    public enum BlockReason
    {
        None,
        NotFound,
        /// <summary>The Microsoft Store itself. Windows does not support removing it.</summary>
        StoreApp,
        /// <summary>Signed with a certificate that Windows uses for its own packages.</summary>
        SystemSigned,
        /// <summary>Matches the list of packages that Windows or other packages need.</summary>
        KnownNonRemovable,
        /// <summary>Another installed package depends on this one.</summary>
        HasDependents,
        /// <summary>Removal for the current user was asked for, but the current user does not have the package.</summary>
        NotInstalledForUser,
        /// <summary>The dependencies of some package are unknown, so a dependent could be missed.</summary>
        DependenciesUnknown,
        /// <summary>Removal for all users was asked for, but only the current user could be listed.</summary>
        OtherUsersNotListed
    }

    /// <summary>
    /// What a removal would do, or why it is refused.
    /// </summary>
    public sealed record RemovalPlan(
        string FullName,
        RemovalScope Scope,
        BlockReason Reason,
        PackageRecord Package,
        IReadOnlyList<string> Dependents,
        IReadOnlyList<PackageUser> AffectedUsers)
    {
        public bool IsAllowed => Reason == BlockReason.None;
    }

    /// <summary>
    /// Decides whether a package may be offered for removal. Pure logic over package data.
    /// </summary>
    public static class RemovalPlanner
    {
        public const string StoreAppName = "Microsoft.WindowsStore";

        /// <summary>
        /// Packages that must not be removed by this tool. A trailing * matches any name that starts with the text.
        /// Windows decides what is really non-removable. The list stops the obvious cases before a removal is tried
        /// and a refusal from Windows is handled separately.
        /// </summary>
        private static readonly string[] KnownNonRemovable =
        [
            "Microsoft.DesktopAppInstaller",
            "Microsoft.VCLibs.*",
            "Microsoft.UI.Xaml.*",
            "Microsoft.NET.Native.*",
            "Microsoft.WindowsAppRuntime.*",
            "MicrosoftWindows.Client.*",
            "Microsoft.Windows.ShellExperienceHost",
            "windows.immersivecontrolpanel"
        ];

        internal static bool MatchesKnownNonRemovable(string packageName)
        {
            if (string.IsNullOrEmpty(packageName)) return false;
            return KnownNonRemovable.Any(pattern => pattern.EndsWith('*')
                ? packageName.StartsWith(pattern[..^1], StringComparison.OrdinalIgnoreCase)
                : packageName.Equals(pattern, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Reasons that depend only on the package itself, not on other packages or users.
        /// </summary>
        public static BlockReason GetFixedBlock(PackageRecord package)
        {
            if (string.Equals(package.Name, StoreAppName, StringComparison.OrdinalIgnoreCase))
                return BlockReason.StoreApp;
            if (package.Signature == PackageSignature.System)
                return BlockReason.SystemSigned;
            if (MatchesKnownNonRemovable(package.Name))
                return BlockReason.KnownNonRemovable;
            return BlockReason.None;
        }

        /// <param name="allPackages">Every installed package, including frameworks, so that dependents are found.</param>
        /// <param name="currentUserSid">Account that runs the removal, or null if unknown.</param>
        /// <param name="droppedPackages">Packages that could not be listed. Frameworks, resource and optional packages
        /// are refused then, because a dropped package may depend on them.</param>
        /// <param name="allUsersListed">False if only the current user could be listed. Removal for all users is
        /// refused then, because other users may have dependents.</param>
        public static RemovalPlan Plan(string fullName, RemovalScope scope, IReadOnlyCollection<PackageRecord> allPackages,
            string currentUserSid, int droppedPackages = 0, bool allUsersListed = true)
        {
            var package = allPackages.FirstOrDefault(p =>
                string.Equals(p.FullName, fullName, StringComparison.OrdinalIgnoreCase));
            if (package == null)
                return new RemovalPlan(fullName, scope, BlockReason.NotFound, null, [], []);

            var dependents = allPackages
                .Where(p => !ReferenceEquals(p, package) && p.DependsOn.Any(d =>
                    string.Equals(d, package.FullName, StringComparison.OrdinalIgnoreCase)))
                .Select(p => p.FullName)
                .ToList();

            var currentUsers = package.Users
                .Where(u => string.Equals(u.Sid, currentUserSid, StringComparison.OrdinalIgnoreCase)
                            && string.Equals(u.State, "Installed", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var reason = GetFixedBlock(package);
            if (reason == BlockReason.None && dependents.Count > 0)
                reason = BlockReason.HasDependents;
            if (reason == BlockReason.None && package.Kind != PackageKind.Main && package.Kind != PackageKind.Bundle
                && (droppedPackages > 0 || allPackages.Any(p => !p.DependenciesKnown)))
                reason = BlockReason.DependenciesUnknown;
            if (reason == BlockReason.None && scope == RemovalScope.AllUsers && !allUsersListed)
                reason = BlockReason.OtherUsersNotListed;
            if (reason == BlockReason.None && scope == RemovalScope.CurrentUser
                && package.Users.Count > 0 && currentUserSid != null && currentUsers.Count == 0)
                reason = BlockReason.NotInstalledForUser;

            var affected = scope == RemovalScope.AllUsers ? package.Users : currentUsers;
            return new RemovalPlan(package.FullName, scope, reason, package, dependents, affected);
        }
    }
}
