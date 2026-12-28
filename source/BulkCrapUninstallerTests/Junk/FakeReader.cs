using System;
using System.Collections.Generic;
using System.Linq;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// A registry of classes keys in memory, for the tests of the scanner. A key or a class can be made unreadable, as a denied access
    /// makes it in the real registry.
    /// </summary>
    internal sealed class FakeReader : ComAppIdScanner.ComClassesReader
    {
        public const string Hklm64 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes";
        public const string Hklm32 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node";
        public const string Hkcu64 = @"HKEY_CURRENT_USER\SOFTWARE\Classes";
        public const string Hkcu32 = @"HKEY_CURRENT_USER\SOFTWARE\Classes\WOW6432Node";

        public readonly Dictionary<string, List<ComAppIdEntry>> AppIds = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, List<ComClassReference>> Classes = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Classes (by GUID) that throw when they are read.</summary>
        public readonly HashSet<string> UnreadableClasses = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Classes keys that exist and throw when they are opened.</summary>
        public readonly HashSet<string> DeniedKeys = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Classes keys whose AppID key throws when its names are listed.</summary>
        public readonly HashSet<string> UnlistableAppIds = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Classes keys whose CLSID key throws when its names are listed.</summary>
        public readonly HashSet<string> UnlistableClasses = new(StringComparer.OrdinalIgnoreCase);

        public readonly List<string> AppIdListings = new();
        public int Disposed;

        public override bool Open(string classesKeyPath)
        {
            if (DeniedKeys.Contains(classesKeyPath)) throw new UnauthorizedAccessException("access denied");
            return AppIds.ContainsKey(classesKeyPath) || Classes.ContainsKey(classesKeyPath);
        }

        public override void Dispose() => Disposed++;

        public override IEnumerable<string> GetAppIdNames(string classesKeyPath)
        {
            AppIdListings.Add(classesKeyPath);
            if (UnlistableAppIds.Contains(classesKeyPath)) throw new UnauthorizedAccessException("access denied");
            return AppIds.TryGetValue(classesKeyPath, out var list) ? list.Select(x => x.Name).ToList() : null;
        }

        public override ComAppIdEntry ReadAppId(string classesKeyPath, string name) =>
            AppIds[classesKeyPath].FirstOrDefault(x => x.Name == name);

        public override IEnumerable<string> GetClassNames(string classesKeyPath)
        {
            if (UnlistableClasses.Contains(classesKeyPath)) throw new UnauthorizedAccessException("access denied");
            return Classes.TryGetValue(classesKeyPath, out var list) ? list.Select(x => x.Guid).ToList() : null;
        }

        public override ComClassReference ReadClass(string classesKeyPath, string guid)
        {
            if (UnreadableClasses.Contains(guid)) throw new UnauthorizedAccessException("access denied");
            return Classes[classesKeyPath].FirstOrDefault(x => x.Guid == guid);
        }

        public FakeReader WithAppId(string name, string classesKey = Hklm64, string linked = null, string surrogate = null)
        {
            if (!AppIds.TryGetValue(classesKey, out var list)) AppIds[classesKey] = list = new List<ComAppIdEntry>();
            list.Add(new ComAppIdEntry { ClassesKeyPath = classesKey, Name = name, LinkedAppId = linked, DllSurrogate = surrogate });
            return this;
        }

        public FakeReader WithClass(string guid, string appId, string server, string classesKey = Hklm64)
        {
            if (!Classes.TryGetValue(classesKey, out var list)) Classes[classesKey] = list = new List<ComClassReference>();
            var reference = new ComClassReference { ClassesKeyPath = classesKey, Guid = guid, AppId = appId };
            reference.ServerValues.Add(server);
            if (server.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) reference.ProgramValues.Add(server);
            list.Add(reference);
            return this;
        }
    }
}
