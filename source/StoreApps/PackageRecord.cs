using System;
using System.Collections.Generic;

namespace StoreApps
{
    /// <summary>
    /// Role of a package. A package that is several things at once is reported with the most specific one.
    /// </summary>
    public enum PackageKind
    {
        Main,
        Framework,
        Resource,
        Optional,
        Bundle
    }

    /// <summary>
    /// Where the package signature comes from. Mirrors Windows.ApplicationModel.PackageSignatureKind
    /// without depending on it.
    /// </summary>
    public enum PackageSignature
    {
        Unknown,
        None,
        Developer,
        Enterprise,
        Store,
        System
    }

    /// <summary>
    /// A user that has a package registered, with the state of the registration (for example "Installed" or "Staged").
    /// </summary>
    public sealed record PackageUser(string Sid, string State);

    /// <summary>
    /// Plain description of an installed package. Contains no Windows Runtime types so it can be created by
    /// test fakes and serialized.
    /// </summary>
    public sealed record PackageRecord
    {
        public string FullName { get; init; } = "";
        public string FamilyName { get; init; } = "";
        public string Name { get; init; } = "";
        public string Version { get; init; } = "";
        public string Architecture { get; init; } = "";

        /// <summary>Name from the manifest, or null if it could not be read.</summary>
        public string DisplayName { get; init; }
        public string PublisherDisplayName { get; init; }
        public string LogoPath { get; init; }
        public string InstallPath { get; init; }

        /// <summary>True if the package manifest was found and read.</summary>
        public bool HasManifest { get; init; } = true;

        public PackageKind Kind { get; init; } = PackageKind.Main;
        public PackageSignature Signature { get; init; } = PackageSignature.Unknown;
        public bool IsDevelopmentMode { get; init; }
        public bool IsDisabled { get; init; }
        public bool IsNotAvailable { get; init; }

        /// <summary>Install or last update time, if known.</summary>
        public DateTimeOffset? InstalledDate { get; init; }

        /// <summary>Users that have the package. Empty if the scan could not tell.</summary>
        public IReadOnlyList<PackageUser> Users { get; init; } = Array.Empty<PackageUser>();

        /// <summary>Full names of the packages that this package depends on.</summary>
        public IReadOnlyList<string> DependsOn { get; init; } = Array.Empty<string>();

        /// <summary>
        /// False if the dependencies could not be read. An empty <see cref="DependsOn"/> then means "unknown",
        /// not "none".
        /// </summary>
        public bool DependenciesKnown { get; init; } = true;

        /// <summary>True if Windows installs the package for every new user profile.</summary>
        public bool IsProvisioned { get; init; }
    }
}
