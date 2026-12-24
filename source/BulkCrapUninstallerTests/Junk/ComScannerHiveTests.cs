using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// COM registrations are kept per classes key. The registry is never opened: entries are made by hand.
    /// </summary>
    [TestClass]
    public class ComScannerHiveTests
    {
        private const string Hklm64 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes";
        private const string Hklm32 = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node";
        private const string Guid = "{11111111-2222-3333-4444-555555555555}";

        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        [TestMethod]
        public void GetOrCreateEntry_SameGuidInTwoClassesKeys_GivesTwoEntries()
        {
            var entries = new List<ComScanner.ComEntry>();

            var first = ComScanner.GetOrCreateEntry(entries, Hklm64, Guid, out var firstCreated);
            entries.Add(first);
            var second = ComScanner.GetOrCreateEntry(entries, Hklm32, Guid.ToLowerInvariant(), out var secondCreated);
            entries.Add(second);
            var again = ComScanner.GetOrCreateEntry(entries, Hklm64.ToLowerInvariant(), Guid, out var againCreated);

            Assert.IsTrue(firstCreated);
            Assert.IsTrue(secondCreated);
            Assert.AreNotSame(first, second);
            Assert.AreSame(first, again);
            Assert.IsFalse(againCreated);
            Assert.AreEqual(Hklm64, first.ClassesKeyPath);
            Assert.AreEqual(Hklm32, second.ClassesKeyPath);
        }

        [TestMethod]
        public void SelectEntries_OfferedOnlyForTheClassesKeyWhoseServerIsInsideTheInstallLocation()
        {
            var target = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Application",
                InstallLocation = Path.Combine(ProgramFiles, "Example Application")
            };
            Assert.AreEqual(UninstallTools.Junk.InstallLocationTrust.Strong, target.GetInstallLocationTrust());

            // Two installations registered the same GUID, one per view of the registry
            var ours = new ComScanner.ComEntry(Guid, Hklm64) { FullFilename = Path.Combine(target.InstallLocation, "server.dll") };
            var theirs = new ComScanner.ComEntry(Guid, Hklm32) { FullFilename = Path.Combine(ProgramFiles, "Other Installation", "server.dll") };

            var selected = ComScanner.SelectEntries(target, [ours, theirs], _ => false).ToList();

            Assert.AreEqual(1, selected.Count);
            CollectionAssert.AreEqual(new[] { Hklm64 }, ComScanner.GetClassesKeysToScan(selected[0]).ToArray());
        }

        [TestMethod]
        public void GetClassesKeysToScan_EntryWithoutClassesKey_ScansNothing()
        {
            Assert.AreEqual(0, ComScanner.GetClassesKeysToScan(new ComScanner.ComEntry(Guid)).Count());
        }
    }
}
