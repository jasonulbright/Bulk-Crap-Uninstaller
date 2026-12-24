/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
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
            if (scope != QueryScope.CurrentUser)
                throw new NotSupportedException("Only the current user can be listed");

            var packageManager = new PackageManager();
            var userSecurityId = WindowsIdentity.GetCurrent().User?.Value;
            var types = includeComponents
                ? PackageTypes.Main | PackageTypes.Framework | PackageTypes.Resource | PackageTypes.Optional
                : PackageTypes.Main;

            var results = new List<PackageRecord>();
            foreach (var package in packageManager.FindPackagesForUserWithPackageTypes(userSecurityId, types))
            {
                var record = TryCreateRecord(package);
                if (record != null)
                    results.Add(record);
            }
            return results;
        }

        public IReadOnlyList<string> ListProvisionedFamilies() => Array.Empty<string>();

        private static PackageRecord TryCreateRecord(Package package)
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
