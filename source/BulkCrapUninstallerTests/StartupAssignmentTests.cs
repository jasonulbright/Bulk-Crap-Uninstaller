using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk;
using UninstallTools.Startup;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    /// A startup entry that is assigned to an application is offered for removal with that application.
    /// Only paths are compared, nothing is read from the system.
    /// </summary>
    [TestClass]
    public class StartupAssignmentTests
    {
        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string System32 = Environment.GetFolderPath(Environment.SpecialFolder.System);

        private sealed class FakeStartup : StartupEntryBase
        {
            public FakeStartup(string commandFilePath, string programName = null)
            {
                Command = commandFilePath;
                CommandFilePath = commandFilePath;
                ProgramName = programName;
                ProgramNameTrimmed = programName;
            }

            public override bool Disabled { get; set; }
            public override void Delete() { }
            public override bool StillExists() => true;
            public override void CreateBackup(string backupPath) { }
        }

        private static List<StartupEntryBase> Assign(ApplicationUninstallerEntry target, IEnumerable<ApplicationUninstallerEntry> others,
            params StartupEntryBase[] startups)
        {
            StartupManager.AssignStartupEntries(new[] { target }.Concat(others ?? []), startups);
            return target.StartupEntries?.ToList() ?? [];
        }

        private static ApplicationUninstallerEntry App(string name, string installLocation = null, string uninstaller = null)
        {
            var entry = new ApplicationUninstallerEntry { DisplayName = name, InstallLocation = installLocation };
            if (uninstaller != null) entry.UninstallerFullFilename = uninstaller;
            return entry;
        }

        [TestMethod]
        public void InstallLocation_CommandInsideTrustedLocation_IsAssigned()
        {
            var app = App("Example App", Path.Combine(ProgramFiles, "Example App"));
            Assert.AreEqual(InstallLocationTrust.Strong, app.GetInstallLocationTrust());
            var inside = new FakeStartup(Path.Combine(ProgramFiles, @"Example App\bin\tray.exe"));

            CollectionAssert.AreEqual(new[] { inside }, Assign(app, null, inside));
        }

        [TestMethod]
        public void InstallLocation_SiblingFolderWithSamePrefix_IsNotAssigned()
        {
            var app = App("Example App", Path.Combine(ProgramFiles, "Example App"));
            var sibling = new FakeStartup(Path.Combine(ProgramFiles, @"Example App Pro\agent.exe"));
            var inside = new FakeStartup(Path.Combine(ProgramFiles, @"Example App\tray.exe"));

            CollectionAssert.AreEqual(new[] { inside }, Assign(app, null, sibling, inside));
        }

        [TestMethod]
        public void InstallLocation_WeakVendorFolderInProgramFiles_IsAssigned()
        {
            var app = App("Contoso Widget", Path.Combine(ProgramFiles, @"Contoso\Widget"));
            Assert.AreEqual(InstallLocationTrust.Weak, app.GetInstallLocationTrust());
            var tray = new FakeStartup(Path.Combine(ProgramFiles, @"Contoso\Widget\tray.exe"));

            CollectionAssert.AreEqual(new[] { tray }, Assign(app, null, tray));
        }

        [TestMethod]
        public void InstallLocation_WeakSubfolderCommand_IsAssigned()
        {
            var app = App("Quux Product", Path.Combine(ProgramFiles, @"Vendorx\Browser"));
            Assert.AreEqual(InstallLocationTrust.Weak, app.GetInstallLocationTrust());
            var update = new FakeStartup(Path.Combine(ProgramFiles, @"Vendorx\Browser\Update\setup.exe"));

            CollectionAssert.AreEqual(new[] { update }, Assign(app, null, update));
        }

        [TestMethod]
        public void InstallLocation_SharedFolderWithoutTrust_TakesNothingBelowIt()
        {
            var app = App("Vendor Shared Components", Path.Combine(ProgramFiles, "Common Files"));
            Assert.AreEqual(InstallLocationTrust.None, app.GetInstallLocationTrust());
            var service = new FakeStartup(Path.Combine(ProgramFiles, @"Common Files\Other Vendor\service.exe"));

            Assert.AreEqual(0, Assign(app, null, service).Count);
        }

        [TestMethod]
        public void InstallLocation_WeakLocation_TakesNothingBelowIt()
        {
            var app = App("Unrelated Product", @"E:\Games\Whatever");
            Assert.AreEqual(InstallLocationTrust.Weak, app.GetInstallLocationTrust());

            Assert.AreEqual(0, Assign(app, null, new FakeStartup(@"E:\Games\Whatever\agent.exe")).Count);
        }

        [TestMethod]
        public void InstallLocation_OtherApplicationInsideHoldsTheCommand_IsNotAssigned()
        {
            var suite = App("Example Suite", Path.Combine(ProgramFiles, "Example Suite"));
            var plugin = App("Beta Tool", Path.Combine(ProgramFiles, @"Example Suite\plugins\Beta Tool"));
            var onlyUninstaller = App("Gamma Tool", null, Path.Combine(ProgramFiles, @"Example Suite\gamma\unins000.exe"));
            var pluginAgent = new FakeStartup(Path.Combine(ProgramFiles, @"Example Suite\plugins\Beta Tool\agent.exe"));
            var gammaAgent = new FakeStartup(Path.Combine(ProgramFiles, @"Example Suite\gamma\agent.exe"));
            var suiteAgent = new FakeStartup(Path.Combine(ProgramFiles, @"Example Suite\suite.exe"));

            CollectionAssert.AreEqual(new[] { suiteAgent }, Assign(suite, [plugin, onlyUninstaller], pluginAgent, gammaAgent, suiteAgent));
            CollectionAssert.AreEqual(new[] { pluginAgent }, plugin.StartupEntries.ToList());
        }

        [TestMethod]
        public void UninstallerFolder_MsiExecInSystem32_TakesNoSystemEntry()
        {
            var app = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Msi Product",
                UninstallString = Path.Combine(System32, "MsiExec.exe") + " /X{11111111-2222-3333-4444-555555555555}"
            };
            Assert.IsTrue(string.Equals(System32, app.UninstallerLocation, StringComparison.OrdinalIgnoreCase),
                "The uninstaller folder of the entry is System32: " + app.UninstallerLocation);

            Assert.AreEqual(0, Assign(app, null, new FakeStartup(Path.Combine(System32, "SecurityHealthSystray.exe"))).Count);
        }

        [TestMethod]
        public void UninstallerFolder_SharedFolderName_TakesNothing()
        {
            var folder = Path.Combine(ProgramFiles, @"Common Files\Vendor Shared\ClickToRun");
            var app = App("Example Office Product", null, Path.Combine(folder, "setup.exe"));

            Assert.AreEqual(0, Assign(app, null, new FakeStartup(Path.Combine(folder, "service.exe"))).Count);
        }

        [TestMethod]
        public void UninstallerFolder_UsedByAnotherApplication_TakesNothing()
        {
            var app = App("First Product", null, @"D:\Vendor\Setup\uninstall-first.exe");
            var other = App("Second Product", null, @"D:\Vendor\Setup\uninstall-second.exe");

            Assert.AreEqual(0, Assign(app, [other], new FakeStartup(@"D:\Vendor\Setup\agent.exe")).Count);
        }

        [TestMethod]
        public void UninstallerFolder_InsideUntrustedInstallLocation_TakesNothing()
        {
            var app = App("Unrelated Product", @"D:\Tools", @"D:\Tools\unins000.exe");
            Assert.AreNotEqual(InstallLocationTrust.Strong, app.GetInstallLocationTrust());

            Assert.AreEqual(0, Assign(app, null, new FakeStartup(@"D:\Tools\other\agent.exe")).Count);
        }

        [TestMethod]
        public void UninstallerFolder_OwnFolderOfOneApplication_IsAssigned()
        {
            var app = App("First Product", null, @"D:\Vendor\First Product\unins000.exe");
            var inside = new FakeStartup(@"D:\Vendor\First Product\agent.exe");
            var sibling = new FakeStartup(@"D:\Vendor\First Product 2\agent.exe");

            CollectionAssert.AreEqual(new[] { inside }, Assign(app, null, inside, sibling));
        }

        [TestMethod]
        public void SameProgramName_IsAssignedWithoutALocation()
        {
            var app = App("Example App");
            var named = new FakeStartup(@"Q:\Elsewhere\run.exe", "example app");

            CollectionAssert.AreEqual(new[] { named }, Assign(app, null, named));
        }
    }
}
