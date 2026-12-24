using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using StoreApps;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace StoreAppHelper
{
    /// <summary>
    /// Lists packages through the Windows deployment service. Read-only.
    /// </summary>
    internal sealed class WinRtPackageCatalog : IPackageCatalog
    {
        public IReadOnlyList<PackageRecord> ListPackages(QueryScope scope, bool includeComponents)
        {
            var packageManager = new PackageManager();
            var types = includeComponents
                ? PackageTypes.Main | PackageTypes.Framework | PackageTypes.Resource | PackageTypes.Optional
                : PackageTypes.Main;

            IEnumerable<Package> packages;
            try
            {
                packages = scope == QueryScope.AllUsers
                    ? packageManager.FindPackagesWithPackageTypes(types)
                    : packageManager.FindPackagesForUserWithPackageTypes(WindowsIdentity.GetCurrent().User?.Value, types);
                // The listing is lazy, so force it here to see an access error
                packages = packages.ToList();
            }
            catch (COMException ex) when (ex.HResult == unchecked((int)0x80070005))
            {
                throw new UnauthorizedAccessException(ex.Message, ex);
            }

            var results = new List<PackageRecord>();
            foreach (var package in packages)
            {
                var record = TryCreateRecord(package, packageManager, scope == QueryScope.AllUsers);
                if (record != null)
                    results.Add(record);
            }
            return results;
        }

        public IReadOnlyList<string> ListProvisionedFamilies() => Array.Empty<string>();

        private static PackageRecord TryCreateRecord(Package package, PackageManager packageManager, bool includeUsers)
        {
            try
            {
                var manifest = ManifestReader.TryRead(package);
                var id = package.Id;
                return new PackageRecord
                {
                    FullName = id.FullName,
                    FamilyName = id.FamilyName,
                    Name = id.Name,
                    Version = $"{id.Version.Major}.{id.Version.Minor}.{id.Version.Build}.{id.Version.Revision}",
                    Architecture = id.Architecture.ToString().ToLowerInvariant(),
                    HasManifest = manifest != null,
                    DisplayName = manifest?.DisplayName ?? TryGet(() => package.DisplayName),
                    PublisherDisplayName = manifest?.PublisherDisplayName ?? TryGet(() => package.PublisherDisplayName),
                    LogoPath = manifest?.Logo,
                    InstallPath = manifest?.InstallPath ?? TryGet(() => package.InstalledLocation.Path),
                    Kind = GetKind(package),
                    Signature = GetSignature(package),
                    IsDevelopmentMode = TryGet(() => package.IsDevelopmentMode),
                    InstalledDate = TryGet(() => (DateTimeOffset?)package.InstalledDate),
                    DependsOn = TryGet(() => (IReadOnlyList<string>)package.Dependencies.Select(d => d.Id.FullName).ToList())
                                ?? Array.Empty<string>(),
                    Users = includeUsers ? ListUsers(packageManager, id.FullName) : Array.Empty<PackageUser>(),
                    IsDisabled = package.Status.Disabled,
                    IsNotAvailable = package.Status.NotAvailable
                };
            }
            catch (SystemException exception)
            {
                Klocman.LogWriter.WriteExceptionToLog(exception);
                return null;
            }
        }

        private static IReadOnlyList<PackageUser> ListUsers(PackageManager packageManager, string fullName)
        {
            return TryGet(() => (IReadOnlyList<PackageUser>)packageManager.FindUsers(fullName)
                       .Select(u => new PackageUser(u.UserSecurityId, u.InstallState.ToString()))
                       .ToList())
                   ?? Array.Empty<PackageUser>();
        }

        /// <summary>
        /// Some properties throw for packages that are partly installed or removed. Missing data is not an error.
        /// </summary>
        private static T TryGet<T>(Func<T> getter)
        {
            try
            {
                return getter();
            }
            catch (SystemException ex)
            {
                Klocman.LogWriter.WriteExceptionToLog(ex);
                return default;
            }
        }

        private static PackageKind GetKind(Package package)
        {
            if (package.IsFramework) return PackageKind.Framework;
            if (package.IsResourcePackage) return PackageKind.Resource;
            if (package.IsOptional) return PackageKind.Optional;
            if (package.IsBundle) return PackageKind.Bundle;
            return PackageKind.Main;
        }

        private static PackageSignature GetSignature(Package package)
        {
            return package.SignatureKind switch
            {
                PackageSignatureKind.None => PackageSignature.None,
                PackageSignatureKind.Developer => PackageSignature.Developer,
                PackageSignatureKind.Enterprise => PackageSignature.Enterprise,
                PackageSignatureKind.Store => PackageSignature.Store,
                PackageSignatureKind.System => PackageSignature.System,
                _ => PackageSignature.Unknown
            };
        }
    }
}
