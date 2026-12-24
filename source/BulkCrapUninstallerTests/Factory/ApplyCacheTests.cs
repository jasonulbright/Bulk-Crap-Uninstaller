using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;

namespace BulkCrapUninstallerTests.Factory
{
    /// <summary>
    /// The cache holds entries of an earlier scan. No cache file is read or written.
    /// </summary>
    [TestClass]
    public class ApplyCacheTests
    {
        private const string OldLocation = @"C:\Program Files (x86)\Contoso App";
        private const string NewLocation = @"C:\Program Files\Contoso App";

        private static ApplicationUninstallerEntry MakeCached()
        {
            return new ApplicationUninstallerEntry
            {
                RegistryKeyName = "ContosoApp",
                DisplayName = "Contoso App (legacy edition)",
                DisplayVersion = "1.2.10",
                InstallLocation = OldLocation,
                DisplayIcon = OldLocation + @"\contoso-app.exe",
                Publisher = "Contoso Corporation Ltd.",
                AboutUrl = "https://contoso.example/legacy/about",
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = "\"" + OldLocation + "\\uninstall.exe\" /remove"
            };
        }

        private static ApplicationUninstallerEntry MakeFresh()
        {
            return new ApplicationUninstallerEntry
            {
                RegistryKeyName = "ContosoApp",
                DisplayName = "Contoso App",
                DisplayVersion = "1.3.0",
                InstallLocation = NewLocation,
                DisplayIcon = NewLocation + @"\app.exe",
                Publisher = "Contoso",
                AboutUrl = "https://contoso.example",
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = "\"" + NewLocation + "\\un.exe\""
            };
        }

        private static ApplicationUninstallerFactoryCache MakeCache(params ApplicationUninstallerEntry[] entries)
        {
            var cache = new ApplicationUninstallerFactoryCache(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "not-written.xml"));
            foreach (var entry in entries)
                cache.TryCacheItem(entry);
            return cache;
        }

        private static ApplicationUninstallerEntry Apply(ApplicationUninstallerEntry fresh, ApplicationUninstallerFactoryCache cache)
        {
            ApplicationUninstallerFactory.ApplyCache(new List<ApplicationUninstallerEntry> { fresh }, cache, new InfoAdderManager());
            return fresh;
        }

        private static string Read(ApplicationUninstallerEntry entry, string field)
        {
            return field switch
            {
                nameof(ApplicationUninstallerEntry.DisplayName) => entry.DisplayName,
                nameof(ApplicationUninstallerEntry.DisplayVersion) => entry.DisplayVersion,
                nameof(ApplicationUninstallerEntry.InstallLocation) => entry.InstallLocation,
                nameof(ApplicationUninstallerEntry.DisplayIcon) => entry.DisplayIcon,
                nameof(ApplicationUninstallerEntry.Publisher) => entry.Publisher,
                nameof(ApplicationUninstallerEntry.AboutUrl) => entry.AboutUrl,
                nameof(ApplicationUninstallerEntry.UninstallString) => entry.UninstallString,
                nameof(ApplicationUninstallerEntry.UninstallerFullFilename) => entry.UninstallerFullFilename,
                _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
            };
        }

        [TestMethod]
        [DataRow(nameof(ApplicationUninstallerEntry.DisplayName))]
        [DataRow(nameof(ApplicationUninstallerEntry.DisplayVersion))]
        [DataRow(nameof(ApplicationUninstallerEntry.InstallLocation))]
        [DataRow(nameof(ApplicationUninstallerEntry.DisplayIcon))]
        [DataRow(nameof(ApplicationUninstallerEntry.Publisher))]
        [DataRow(nameof(ApplicationUninstallerEntry.AboutUrl))]
        [DataRow(nameof(ApplicationUninstallerEntry.UninstallString))]
        [DataRow(nameof(ApplicationUninstallerEntry.UninstallerFullFilename))]
        public void ApplyCache_LongerCachedValue_DoesNotReplaceTheScannedValue(string field)
        {
            var expected = Read(MakeFresh(), field);
            Assert.IsTrue(Read(MakeCached(), field).Length > expected.Length, "The cached value must be the longer one");

            var result = Apply(MakeFresh(), MakeCache(MakeCached()));

            Assert.AreEqual(expected, Read(result, field));
        }

        [TestMethod]
        [DataRow(nameof(ApplicationUninstallerEntry.DisplayVersion))]
        [DataRow(nameof(ApplicationUninstallerEntry.DisplayIcon))]
        [DataRow(nameof(ApplicationUninstallerEntry.Publisher))]
        [DataRow(nameof(ApplicationUninstallerEntry.AboutUrl))]
        public void ApplyCache_ValueMissingFromTheScan_IsTakenFromTheCache(string field)
        {
            foreach (var empty in new[] { null, "" })
            {
                var fresh = MakeFresh();
                switch (field)
                {
                    case nameof(ApplicationUninstallerEntry.DisplayVersion): fresh.DisplayVersion = empty; break;
                    case nameof(ApplicationUninstallerEntry.DisplayIcon): fresh.DisplayIcon = empty; break;
                    case nameof(ApplicationUninstallerEntry.Publisher): fresh.Publisher = empty; break;
                    case nameof(ApplicationUninstallerEntry.AboutUrl): fresh.AboutUrl = empty; break;
                }

                var result = Apply(fresh, MakeCache(MakeCached()));

                Assert.AreEqual(Read(MakeCached(), field), Read(result, field));
            }
        }

        [TestMethod]
        public void ApplyCache_InstallLocationMissingFromTheScan_IsTakenFromTheCacheWhenItStillExists()
        {
            var dir = Path.Combine(Path.GetTempPath(), "bcu-applycache-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var cached = MakeCached();
                cached.InstallLocation = dir;
                var fresh = MakeFresh();
                fresh.InstallLocation = null;

                var result = Apply(fresh, MakeCache(cached));

                Assert.AreEqual(dir, result.InstallLocation);
            }
            finally
            {
                Directory.Delete(dir);
            }
        }

        [TestMethod]
        public void ApplyCache_InstallLocationMissingFromTheScan_IsNotTakenFromTheCacheWhenItIsGone()
        {
            var cached = MakeCached();
            cached.InstallLocation = Path.Combine(Path.GetTempPath(), "bcu-applycache-gone-" + Guid.NewGuid().ToString("N"));
            var fresh = MakeFresh();
            fresh.InstallLocation = null;

            var cache = MakeCache(cached);
            var result = Apply(fresh, cache);

            Assert.IsTrue(string.IsNullOrEmpty(result.InstallLocation));

            // The scan stores the merged entry again, so a stale location must not survive in the cache
            cache.TryCacheItem(result);
            var second = Apply(MakeFresh(), cache);
            Assert.AreEqual(NewLocation, second.InstallLocation);
        }

        [TestMethod]
        public void ApplyCache_DisplayNameMissingFromTheScan_IsTakenFromTheCache()
        {
            var fresh = MakeFresh();
            fresh.DisplayName = null;

            var result = Apply(fresh, MakeCache(MakeCached()));

            Assert.AreEqual("Contoso App (legacy edition)", result.DisplayName);
        }

        [TestMethod]
        public void ApplyCache_ValuesThatAreNotStrings_AreFilledAndNotReplaced()
        {
            var cached = MakeCached();
            cached.InstallDate = new DateTime(2020, 1, 2);
            cached.EstimatedSize = Klocman.IO.FileSize.FromKilobytes(500);
            var fresh = MakeFresh();
            fresh.InstallDate = new DateTime(2026, 5, 6);

            var result = Apply(fresh, MakeCache(cached));

            Assert.AreEqual(new DateTime(2026, 5, 6), result.InstallDate);
            Assert.AreEqual(cached.EstimatedSize, result.EstimatedSize);
        }

        [TestMethod]
        public void ApplyCache_UninstallerMissingFromTheScan_IsTakenFromTheCache()
        {
            var fresh = MakeFresh();
            fresh.UninstallString = null;
            fresh.UninstallerKind = UninstallerType.Unknown;

            var result = Apply(fresh, MakeCache(MakeCached()));

            Assert.AreEqual(MakeCached().UninstallString, result.UninstallString);
            Assert.AreEqual(UninstallerType.Nsis, result.UninstallerKind);
        }

        [TestMethod]
        public void ApplyCache_CachedPowerShellCommand_DoesNotReplaceTheScannedCommand()
        {
            var cached = new ApplicationUninstallerEntry
            {
                RatingId = "Scoop contoso",
                UninstallerKind = UninstallerType.PowerShell,
                UninstallString = @"C:\old\powershell.exe -NoProfile old-script.ps1 uninstall contoso --global"
            };
            var fresh = new ApplicationUninstallerEntry
            {
                RatingId = "Scoop contoso",
                UninstallerKind = UninstallerType.PowerShell,
                UninstallString = @"C:\new\powershell.exe new.ps1 uninstall contoso"
            };

            var result = Apply(fresh, MakeCache(cached));

            Assert.AreEqual(@"C:\new\powershell.exe new.ps1 uninstall contoso", result.UninstallString);
        }

        [TestMethod]
        public void ApplyCache_SecondScanAfterTheEntryWasCachedAgain_StillHasTheScannedValues()
        {
            var cache = MakeCache(MakeCached());

            // The scan stores each entry in the cache again after the cache was applied
            cache.TryCacheItem(Apply(MakeFresh(), cache));
            var second = Apply(MakeFresh(), cache);

            Assert.AreEqual("1.3.0", second.DisplayVersion);
            Assert.AreEqual(NewLocation, second.InstallLocation);
        }

        [TestMethod]
        public void CopyMissingInformation_WithoutTheFillOnlyOption_StillPrefersTheLongerString()
        {
            var fresh = MakeFresh();

            new InfoAdderManager().CopyMissingInformation(fresh, MakeCached());

            Assert.AreEqual("Contoso Corporation Ltd.", fresh.Publisher);
        }
    }
}
