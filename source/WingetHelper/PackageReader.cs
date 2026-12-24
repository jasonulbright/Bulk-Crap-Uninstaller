using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Management.Deployment;
using UninstallTools.Winget;
using WinRT;

namespace WingetHelper
{
    /// <summary>
    ///     Reads the installed packages through the Windows Package Manager COM API. Only reads, never changes anything.
    /// </summary>
    internal static class PackageReader
    {
        // Class ids of the out-of-process (release) registration of the COM server
        private const string PackageManagerClsid = "C53A4F16-787E-42A4-B304-29EFFB4BF597";
        private const string FindPackagesOptionsClsid = "572DED96-9C60-4526-8F92-EE7D91D38C1A";
        private const string CreateCompositeOptionsClsid = "526534B8-7E46-47C8-8416-B1685C327D37";

        private const uint ClsctxLocalServer = 0x4;
        // BCU runs elevated. The COM server is registered for the signed in user and an elevated unpackaged
        // caller is only let in when this flag is used.
        private const uint ClsctxAllowLowerTrustRegistration = 0x4000000;

        [DllImport("api-ms-win-core-com-l1-1-0.dll")]
        private static extern unsafe int CoCreateInstance(ref Guid clsid, IntPtr outer, uint context, ref Guid iid, IntPtr* instance);

        private static Type InterfaceType(string name) =>
            typeof(PackageManager).Assembly.GetType("Microsoft.Management.Deployment." + name, true);

        private static T Create<T>(string clsid, string interfaceName, Func<IntPtr, T> fromAbi)
        {
            var classId = new Guid(clsid);
            var interfaceId = GuidGenerator.GetIID(InterfaceType(interfaceName));
            IntPtr instance;
            int hr;
            unsafe
            {
                hr = CoCreateInstance(ref classId, IntPtr.Zero, ClsctxLocalServer | ClsctxAllowLowerTrustRegistration,
                    ref interfaceId, &instance);
            }
            Marshal.ThrowExceptionForHR(hr);
            return fromAbi(instance);
        }

        /// <param name="includeAvailable">Also match the packages with the winget sources. Needs the network.</param>
        /// <param name="reportError">Called for problems that still allow a partial result.</param>
        public static List<WingetPackageInfo> Read(bool includeAvailable, Action<string, string> reportError)
        {
            var manager = Create(PackageManagerClsid, "IPackageManager", PackageManager.FromAbi);
            var options = Create(FindPackagesOptionsClsid, "IFindPackagesOptions", FindPackagesOptions.FromAbi);

            var results = new List<WingetPackageInfo>();
            var byLocalId = new Dictionary<string, WingetPackageInfo>(StringComparer.OrdinalIgnoreCase);

            var local = manager.GetLocalPackageCatalog(LocalPackageCatalog.InstalledPackages).Connect();
            if (local.Status != ConnectResultStatus.Ok)
                throw new COMException("The list of installed packages could not be opened: " + local.Status, unchecked((int)0x80004005));

            foreach (var package in Matches(local.PackageCatalog.FindPackages(options)))
            {
                var info = ToInfo(package.InstalledVersion);
                if (info == null) continue;
                results.Add(info);
                if (!string.IsNullOrEmpty(info.LocalId)) byLocalId[info.LocalId] = info;
            }

            if (!includeAvailable) return results;

            try
            {
                var compositeOptions = Create(CreateCompositeOptionsClsid, "ICreateCompositePackageCatalogOptions",
                    CreateCompositePackageCatalogOptions.FromAbi);
                compositeOptions.Catalogs.Add(manager.GetPredefinedPackageCatalog(PredefinedPackageCatalog.OpenWindowsCatalog));
                compositeOptions.CompositeSearchBehavior = CompositeSearchBehavior.LocalCatalogs;

                var composite = manager.CreateCompositePackageCatalog(compositeOptions).Connect();
                if (composite.Status != ConnectResultStatus.Ok)
                {
                    reportError("0x80004005", "The winget sources could not be opened: " + composite.Status);
                    return results;
                }

                foreach (var package in Matches(composite.PackageCatalog.FindPackages(options)))
                {
                    var installed = package.InstalledVersion;
                    var available = package.DefaultInstallVersion;
                    if (installed == null || available == null) continue;
                    if (!byLocalId.TryGetValue(installed.Id ?? "", out var info)) continue;

                    info.Id = package.Id;
                    info.Source = available.PackageCatalog?.Info?.Name;
                    info.AvailableVersion = available.Version;
                    info.UpdateAvailable = package.IsUpdateAvailable;
                }
            }
            catch (Exception ex) when (ex is COMException or InvalidCastException or InvalidOperationException)
            {
                // The installed list is still correct without the source data
                reportError("0x" + ex.HResult.ToString("X8"), ex.Message);
            }

            return results;
        }

        // The out-of-process list can not be enumerated with foreach, only indexed
        private static IEnumerable<CatalogPackage> Matches(FindPackagesResult result)
        {
            var matches = result.Matches;
            for (var i = 0; i < matches.Count; i++)
                yield return matches[i].CatalogPackage;
        }

        private static WingetPackageInfo ToInfo(PackageVersionInfo installed)
        {
            if (installed == null) return null;

            var codes = new List<string>();
            var productCodes = installed.ProductCodes;
            for (var i = 0; i < productCodes.Count; i++)
                codes.Add(productCodes[i]);

            var scope = installed.GetMetadata(PackageVersionMetadataField.InstalledScope);
            return new WingetPackageInfo
            {
                LocalId = installed.Id,
                Name = installed.DisplayName,
                Version = installed.Version,
                ProductCodes = codes.ToArray(),
                Scope = scope switch
                {
                    "System" => "machine",
                    "User" => "user",
                    _ => ""
                },
                InstallLocation = installed.GetMetadata(PackageVersionMetadataField.InstalledLocation),
                InstallerType = installed.GetMetadata(PackageVersionMetadataField.InstallerType)
            };
        }
    }
}
