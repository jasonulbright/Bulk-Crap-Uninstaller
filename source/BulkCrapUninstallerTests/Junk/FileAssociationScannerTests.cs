using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Registry;
using AssociationClass = UninstallTools.Junk.Finders.Registry.FileAssociationScanner.AssociationClass;
using AssociationData = UninstallTools.Junk.Finders.Registry.FileAssociationScanner.AssociationData;
using AssociationValue = UninstallTools.Junk.Finders.Registry.FileAssociationScanner.AssociationValue;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The tests feed the matching code fixed data and never open the registry.
    /// </summary>
    [TestClass]
    public class FileAssociationScannerTests
    {
        private const string Classes = @"HKEY_CURRENT_USER\SOFTWARE\Classes";
        private const string FileExts = @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FileExts";

        private static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        private static readonly string AppDir = Path.Combine(ProgramFiles, "BcuTestTorrent");
        private static readonly string AppExe = Path.Combine(AppDir, "torrent.exe");
        private static readonly string OtherExe = Path.Combine(ProgramFiles, "BcuTestOther", "other.exe");

        private static ApplicationUninstallerEntry Target(string location) =>
            new()
            {
                InstallLocation = location, DisplayName = "Test",
                SortedExecutables = string.IsNullOrEmpty(location) ? null : [Path.Combine(location, "torrent.exe")],
                // The uninstaller inside the folder is what makes the location trusted
                UninstallString = string.IsNullOrEmpty(location) ? null : "\"" + Path.Combine(location, "unins000.exe") + "\""
            };

        private static AssociationClass ProgId(string name, params string[] commandPaths) =>
            new(Classes + "\\" + name, name, false, commandPaths, false);

        private static AssociationClass Application(string name, params string[] commandPaths) =>
            new(Classes + @"\Applications\" + name, name, true, commandPaths, false);

        private static List<IJunkResult> Find(AssociationData data, string location = null,
            IEnumerable<string> otherLocations = null, IEnumerable<string> otherExecutables = null)
        {
            return new FileAssociationScanner().FindMatches(Target(location ?? AppDir), data,
                otherLocations ?? [], otherExecutables ?? []).ToList();
        }

        private static void AssertExplicit(IEnumerable<IJunkResult> results)
        {
            foreach (var result in results)
                Assert.IsTrue(result.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection));
        }

        private static AssociationData ReportedLeftovers()
        {
            var data = new AssociationData();
            data.Classes.Add(ProgId("bittorrent", AppExe));
            data.Classes.Add(Application("torrent.exe", AppExe));
            data.Classes.Add(ProgId("OtherApp.File", OtherExe));
            data.OpenWithProgIds.Add(new AssociationValue(Classes + @"\.torrent\OpenWithProgids", "bittorrent", null));
            data.OpenWithProgIds.Add(new AssociationValue(Classes + @"\.torrent\OpenWithProgids", "OtherApp.File", null));
            data.OpenWithProgIds.Add(new AssociationValue(FileExts + @"\.torrent\OpenWithProgids", "BitTorrent", null));
            data.OpenWithList.Add(new AssociationValue(FileExts + @"\.torrent\OpenWithList", "a", "torrent.exe"));
            data.OpenWithList.Add(new AssociationValue(FileExts + @"\.torrent\OpenWithList", "b", "other.exe"));
            return data;
        }

        [TestMethod]
        public void FindMatches_ReportedLeftovers_AreAllFound()
        {
            var results = Find(ReportedLeftovers());

            AssertExplicit(results);
            var keys = results.Where(x => x is not RegistryValueJunk).Cast<RegistryKeyJunk>().Select(x => x.FullRegKeyPath).ToList();
            CollectionAssert.AreEquivalent(new[] { Classes + @"\bittorrent", Classes + @"\Applications\torrent.exe" }, keys);

            var values = results.OfType<RegistryValueJunk>().Select(x => x.FullRegKeyPath + "|" + x.ValueName).ToList();
            CollectionAssert.AreEquivalent(new[]
            {
                Classes + @"\.torrent\OpenWithProgids|bittorrent",
                FileExts + @"\.torrent\OpenWithProgids|BitTorrent",
                FileExts + @"\.torrent\OpenWithList|a"
            }, values);
        }

        [TestMethod]
        public void FindMatches_OtherLocation_FindsNothing()
        {
            Assert.IsEmpty(Find(ReportedLeftovers(), Path.Combine(ProgramFiles, "BcuTestTorrent2")));
            Assert.IsEmpty(Find(ReportedLeftovers(), Path.Combine(ProgramFiles, "BcuTest")));
        }

        [TestMethod]
        [DataRow(@"C:\")]
        [DataRow(@"C:")]
        [DataRow(@"\\server\share")]
        [DataRow("")]
        public void FindMatches_RootOrEmptyLocation_FindsNothing(string location)
        {
            var data = ReportedLeftovers();
            data.Classes.Add(ProgId("RootApp", @"C:\tool.exe"));

            var results = new FileAssociationScanner().FindMatches(Target(location), data, [], []);

            Assert.IsEmpty(results.ToList());
        }

        [TestMethod]
        public void FindMatches_ProgramFilesItself_FindsNothing()
        {
            Assert.IsEmpty(Find(ReportedLeftovers(), ProgramFiles));
        }

        [TestMethod]
        public void FindMatches_InstallFolderDoesNotExist_StillFindsLeftovers()
        {
            // After a normal uninstall the folder is gone. The system location check must not read the file system.
            Assert.IsFalse(Directory.Exists(AppDir));

            Assert.HasCount(5, Find(ReportedLeftovers()));
        }

        [TestMethod]
        public void IsSystemLocation_ChecksThePathTextOnly()
        {
            const string windows = @"C:\Windows";

            Assert.IsTrue(FileAssociationScanner.IsSystemLocation(windows, windows));
            Assert.IsTrue(FileAssociationScanner.IsSystemLocation(@"c:\windows\System32\Missing", windows));
            Assert.IsTrue(FileAssociationScanner.IsSystemLocation(@"C:\", windows));
            Assert.IsTrue(FileAssociationScanner.IsSystemLocation("", windows));
            Assert.IsFalse(FileAssociationScanner.IsSystemLocation(@"C:\WindowsApp", windows));
            Assert.IsFalse(FileAssociationScanner.IsSystemLocation(@"C:\Program Files\Missing Folder", windows));
        }

        [TestMethod]
        public void FindMatches_SameProgIdInOtherHiveForAnotherProgram_KeepsOpenWithValues()
        {
            const string machineClasses = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes";
            var data = ReportedLeftovers();
            data.Classes.Add(new AssociationClass(machineClasses + @"\BitTorrent", "BitTorrent", false, [OtherExe], false));

            var results = Find(data);

            Assert.IsFalse(results.OfType<RegistryValueJunk>().Any(x => x.FullRegKeyPath.EndsWith("OpenWithProgids", StringComparison.Ordinal)));
            // The key of the target itself is still a leftover. The key of the other program is not.
            Assert.IsTrue(results.Any(x => x is RegistryKeyJunk { FullRegKeyPath: Classes + @"\bittorrent" }));
            Assert.IsFalse(results.OfType<RegistryKeyJunk>().Any(x => x.FullRegKeyPath.StartsWith(machineClasses, StringComparison.Ordinal)));
        }

        [TestMethod]
        public void FindMatches_SameProgIdInOtherHiveWithoutCommands_KeepsOpenWithValues()
        {
            var data = ReportedLeftovers();
            data.Classes.Add(new AssociationClass(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\bittorrent", "bittorrent", false, [], false));

            Assert.IsFalse(Find(data).OfType<RegistryValueJunk>().Any(x => x.FullRegKeyPath.EndsWith("OpenWithProgids", StringComparison.Ordinal)));
        }

        [TestMethod]
        public void FindMatches_SameProgIdInBothHivesOwned_OffersOpenWithValues()
        {
            var data = ReportedLeftovers();
            data.Classes.Add(new AssociationClass(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\bittorrent", "bittorrent", false, [AppExe], false));

            Assert.HasCount(2, Find(data).OfType<RegistryValueJunk>().Where(x => x.FullRegKeyPath.EndsWith("OpenWithProgids", StringComparison.Ordinal)).ToList());
        }

        [TestMethod]
        public void FindMatches_ExecutableNameWithoutOwnedApplicationsKey_KeepsOpenWithListValue()
        {
            // javaw.exe of the target is the command of a program identifier, but no Applications key proves that the name is its own
            var javaw = Path.Combine(AppDir, "javaw.exe");
            var data = new AssociationData();
            data.Classes.Add(ProgId("Target.File", javaw));
            data.OpenWithList.Add(new AssociationValue(FileExts + @"\.jar\OpenWithList", "a", "javaw.exe"));

            var results = Find(data);

            Assert.HasCount(1, results);
            Assert.IsNotInstanceOfType<RegistryValueJunk>(results[0]);
        }

        [TestMethod]
        public void FindMatches_ApplicationsKeyOfAnotherProgramInOtherHive_KeepsOpenWithListValue()
        {
            var data = ReportedLeftovers();
            data.Classes.Add(new AssociationClass(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Applications\Torrent.exe", "Torrent.exe", true, [OtherExe], false));

            Assert.IsFalse(Find(data).OfType<RegistryValueJunk>().Any(x => x.FullRegKeyPath.EndsWith("OpenWithList", StringComparison.Ordinal)));
        }

        [TestMethod]
        [DataRow(Microsoft.Win32.RegistryValueKind.None, true)]
        [DataRow(Microsoft.Win32.RegistryValueKind.Binary, true)]
        [DataRow(Microsoft.Win32.RegistryValueKind.String, true)]
        [DataRow(Microsoft.Win32.RegistryValueKind.ExpandString, true)]
        [DataRow(Microsoft.Win32.RegistryValueKind.DWord, false)]
        [DataRow(Microsoft.Win32.RegistryValueKind.QWord, false)]
        [DataRow(Microsoft.Win32.RegistryValueKind.MultiString, false)]
        [DataRow(Microsoft.Win32.RegistryValueKind.Unknown, false)]
        public void Backup_ValueTypeWithoutExport_FailsInsteadOfSkipping(Microsoft.Win32.RegistryValueKind kind, bool supported)
        {
            Assert.AreEqual(supported, RegistryValueJunk.CanBackup(kind));

            if (supported)
                RegistryValueJunk.EnsureCanBackup(kind, "value");
            else
                StringAssert.Contains(Assert.Throws<NotSupportedException>(() => RegistryValueJunk.EnsureCanBackup(kind, "value")).Message, kind.ToString());
        }

        [TestMethod]
        public void Backup_RegNoneAndBinaryValues_HaveARestorableExport()
        {
            var none = RegistryValueJunk.CreateBinaryValueExport(Classes + @"\.torrent\OpenWithProgids", "bittorrent", Microsoft.Win32.RegistryValueKind.None, null);
            Assert.AreEqual("Windows Registry Editor Version 5.00\r\n\r\n[" + Classes + @"\.torrent\OpenWithProgids]" + "\r\n\"bittorrent\"=hex(0):\r\n", none);

            var binary = RegistryValueJunk.CreateBinaryValueExport("HKEY_CURRENT_USER\\Software\\X", "a\\b\"c", Microsoft.Win32.RegistryValueKind.Binary, [0, 0x1f, 0xab]);
            StringAssert.EndsWith(binary, "\"a\\\\b\\\"c\"=hex:00,1f,ab\r\n");

            var unnamed = RegistryValueJunk.CreateBinaryValueExport("HKEY_CURRENT_USER\\Software\\X", "", Microsoft.Win32.RegistryValueKind.None, [1]);
            StringAssert.EndsWith(unnamed, "@=hex(0):01\r\n");

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RegistryValueJunk.CreateBinaryValueExport("HKEY_CURRENT_USER\\Software\\X", "a", Microsoft.Win32.RegistryValueKind.DWord, [1]));
        }

        [TestMethod]
        public void FindMatches_ClassWithCommandOfAnotherProgram_IsNotOffered()
        {
            var data = new AssociationData();
            data.Classes.Add(ProgId("Shared.File", AppExe, OtherExe));
            data.Classes.Add(ProgId("Relative.File", AppExe, "rundll32.exe shell32.dll,OpenAs_RunDLL %1"));
            data.OpenWithProgIds.Add(new AssociationValue(Classes + @"\.abc\OpenWithProgids", "Shared.File", null));

            Assert.IsEmpty(Find(data));
        }

        [TestMethod]
        [DataRow("Folder")]
        [DataRow("Directory")]
        [DataRow("Drive")]
        [DataRow("*")]
        [DataRow("exefile")]
        [DataRow("txtfile")]
        [DataRow("http")]
        [DataRow("HTTPS")]
        [DataRow("mailto")]
        [DataRow(".torrent")]
        [DataRow("AppXabc123")]
        [DataRow("Microsoft.Something")]
        [DataRow("ms-settings")]
        public void FindMatches_SharedClassWithCommandOfTarget_IsNotOffered(string className)
        {
            var data = new AssociationData();
            data.Classes.Add(ProgId(className, AppExe));
            data.OpenWithProgIds.Add(new AssociationValue(Classes + @"\.abc\OpenWithProgids", className, null));

            Assert.IsTrue(FileAssociationScanner.IsSharedClassName(className));
            Assert.IsEmpty(Find(data));
        }

        [TestMethod]
        public void FindMatches_ComOrShellClass_IsLeftToTheComScanner()
        {
            var data = new AssociationData();
            data.Classes.Add(new AssociationClass(Classes + @"\Com.Class", "Com.Class", false, [AppExe], true));

            Assert.IsEmpty(Find(data));
        }

        [TestMethod]
        public void FindMatches_ProgramInsideLocationOfAnotherApplication_IsNotOffered()
        {
            var nested = Path.Combine(AppDir, "Plugins", "Nested");
            var data = new AssociationData();
            data.Classes.Add(ProgId("Nested.File", Path.Combine(nested, "nested.exe")));
            data.Classes.Add(ProgId("bittorrent", AppExe));

            var results = Find(data, otherLocations: [nested]);

            Assert.HasCount(1, results);
            Assert.AreEqual(Classes + @"\bittorrent", ((RegistryKeyJunk)results[0]).FullRegKeyPath);
        }

        [TestMethod]
        public void FindMatches_ExecutableNameUsedByAnotherApplication_KeepsOpenWithListValue()
        {
            var results = Find(ReportedLeftovers(), otherExecutables: ["TORRENT.EXE"]);

            Assert.IsFalse(results.OfType<RegistryValueJunk>().Any(x => x.FullRegKeyPath.EndsWith("OpenWithList", StringComparison.Ordinal)));
            Assert.IsTrue(results.Any(x => x is RegistryKeyJunk { FullRegKeyPath: Classes + @"\bittorrent" }));
        }

        [TestMethod]
        public void FindMatches_PrefixOfInstallFolderName_DoesNotMatch()
        {
            var data = new AssociationData();
            data.Classes.Add(ProgId("Longer.File", Path.Combine(ProgramFiles, "BcuTestTorrentPlus", "plus.exe")));

            Assert.IsEmpty(Find(data));
        }

        [TestMethod]
        [DataRow("\"C:\\Program Files\\App\\app.exe\" \"%1\" /SHELLASSOC", "C:\\Program Files\\App\\app.exe")]
        [DataRow("C:\\Apps\\app.exe %1", "C:\\Apps\\app.exe")]
        [DataRow("rundll32.exe shell32.dll,OpenAs_RunDLL %1", null)]
        [DataRow("app.exe", null)]
        [DataRow("", null)]
        [DataRow(null, null)]
        [DataRow("\"C:\\broken", null)]
        public void GetCommandPath_ReturnsFullProgramPathOrNull(string command, string expected)
        {
            Assert.AreEqual(expected, FileAssociationScanner.GetCommandPath(command));
        }
    }
}
