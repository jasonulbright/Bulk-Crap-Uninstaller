using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using StoreApps;

namespace BulkCrapUninstallerTests.StoreApps
{
    /// <summary>
    /// Package data loaded from an embedded JSON fixture. No real packages are involved.
    /// </summary>
    internal sealed class PackageFixture
    {
        public List<string> ProvisionedFamilies { get; set; } = [];
        public List<PackageRecord> Packages { get; set; } = [];

        internal static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static PackageFixture Load(string name = "packages-sample.json")
        {
            var assembly = typeof(PackageFixture).Assembly;
            var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(name, StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(resource)!;
            return JsonSerializer.Deserialize<PackageFixture>(stream, Options)!;
        }

        public PackageRecord Get(string fullName) => Packages.Single(p => p.FullName == fullName);
    }

    internal sealed class FakeCatalog(PackageFixture fixture) : IPackageCatalog
    {
        public List<(QueryScope Scope, bool IncludeComponents)> Calls { get; } = [];
        public Exception ThrowForAllUsers { get; set; }
        public int DroppedPackages { get; set; }
        public List<bool> LightweightCalls { get; } = [];

        public IReadOnlyList<PackageRecord> ListPackages(QueryScope scope, bool includeComponents, bool lightweight = false)
        {
            Calls.Add((scope, includeComponents));
            LightweightCalls.Add(lightweight);
            if (scope == QueryScope.AllUsers && ThrowForAllUsers != null)
                throw ThrowForAllUsers;
            return fixture.Packages
                .Where(p => includeComponents || p.Kind == PackageKind.Main)
                .ToList();
        }

        public IReadOnlyList<string> ListProvisionedFamilies() => fixture.ProvisionedFamilies;
    }

    /// <summary>
    /// Records removal requests and returns scripted outcomes. Never touches the system.
    /// </summary>
    internal sealed class FakeRemover : IPackageRemover
    {
        public List<(string FullName, RemovalScope Scope, TimeSpan Timeout)> Removals { get; } = [];
        public List<string> Deprovisions { get; } = [];
        public RemovalOutcome RemoveOutcome { get; set; } = new(RemovalResult.Succeeded);
        public RemovalOutcome DeprovisionOutcome { get; set; } = new(RemovalResult.Succeeded);
        public Exception ThrowOnRemove { get; set; }

        public RemovalOutcome Remove(string fullName, RemovalScope scope, TimeSpan timeout)
        {
            Removals.Add((fullName, scope, timeout));
            if (ThrowOnRemove != null) throw ThrowOnRemove;
            return RemoveOutcome;
        }

        public RemovalOutcome Deprovision(string familyName, TimeSpan timeout)
        {
            Deprovisions.Add(familyName);
            return DeprovisionOutcome;
        }
    }
}
