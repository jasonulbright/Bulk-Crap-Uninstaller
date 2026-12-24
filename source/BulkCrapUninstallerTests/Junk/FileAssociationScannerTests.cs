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
            new() { InstallLocation = location, DisplayName = "Test", SortedExecutables = string.IsNullOrEmpty(location) ? null : [Path.Combine(location, "torrent.exe")] };

        private static AssociationClass ProgId(string name, params string[] commandPaths) =>
            new(Classes + "\\" + name, name, false, commandPaths, false);

        private static AssociationClass Application(string name, params string[] commandPaths) =>
            new(Classes + @"\Applications\" + name, name, true, commandPaths, false);

        private static List<IJunkResult> Find(AssociationData data, string location = null,
            IEnumerable<string> otherLocations = null, IEnumerable<string> otherExecutables = null)
        {
            return new FileAssociationScanner().FindMatches(Target(location ?? AppDir), data,
                otherLocations ?? [], otherExecutables ?? [], _ => false).ToList();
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

            var results = new FileAssociationScanner().FindMatches(Target(location), data, [], [], _ => false);

            Assert.IsEmpty(results.ToList());
        }

        [TestMethod]
        public void FindMatches_ProgramFilesItself_FindsNothing()
        {
            Assert.IsEmpty(Find(ReportedLeftovers(), ProgramFiles));
        }

        [TestMethod]
        public void FindMatches_SystemDirectory_FindsNothing()
        {
            var results = new FileAssociationScanner().FindMatches(Target(AppDir), ReportedLeftovers(), [], [], _ => true);

            Assert.IsEmpty(results.ToList());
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
