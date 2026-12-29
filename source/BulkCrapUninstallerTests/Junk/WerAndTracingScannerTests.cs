using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Drive;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// Report folders and registry keys are fixed names. Nothing is read from or written to the file system or registry.
    /// </summary>
    [TestClass]
    public class WerAndTracingScannerTests
    {
        private const string Reports = @"C:\ProgramData\Microsoft\Windows\WER\ReportArchive";

        private static readonly string ProgramFiles = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles);
        private static readonly string Location = System.IO.Path.Combine(ProgramFiles, "Example Application");

        /// <summary>A trusted location: inside Program Files, folder named like the application.</summary>
        private static ApplicationUninstallerEntry Target(params string[] executables) =>
            new() { DisplayName = "Example Application", InstallLocation = Location, SortedExecutables = executables };

        private static string InsideApp(string report) => System.IO.Path.Combine(Location, "example.exe");

        private static IEnumerable<IJunkResult> Find(ApplicationUninstallerEntry target, string[] reports, System.Func<string, string> appPath = null) =>
            new WerScanner().FindReports(target, reports, appPath ?? InsideApp);

        [TestMethod]
        public void Wer_ReportOfTheWholeExecutableName_IsFound()
        {
            var target = Target(Path.Combine(Location, "example.exe"));
            var found = Find(target, [
                Reports + @"\AppCrash_example.exe_8d0a3b_a1b2c3",
                Reports + @"\AppCrash_EXAMPLE.EXE_ffff_0000"]).Cast<FileSystemJunk>().ToList();

            Assert.AreEqual(2, found.Count);
            Assert.IsTrue(found.All(x => x.Confidence.ConfidenceParts.Contains(ConfidenceRecords.ExplicitConnection)));
        }

        [TestMethod]
        public void Wer_ReportOfALongerExecutableName_IsNotFound()
        {
            var target = Target(Path.Combine(Location, "example.exe"));
            var found = Find(target, [
                Reports + @"\AppCrash_example.exe.config_8d0a3b_a1b2c3",
                Reports + @"\AppCrash_example.exe2_8d0a3b",
                Reports + @"\AppCrash_example_8d0a3b",
                Reports + @"\AppCrash_ex_8d0a3b",
                Reports + @"\AppCrash__8d0a3b",
                Reports + @"\Kernel_example.exe_8d0a3b"]).ToList();

            Assert.AreEqual(0, found.Count);
        }

        [TestMethod]
        public void Wer_ExecutableNameWithAnUnderscore_IsMatchedWhole()
        {
            var target = Target(Path.Combine(Location, "my_app.exe"));
            var found = Find(target, [
                Reports + @"\AppCrash_my_app.exe_8d0a3b",
                Reports + @"\AppCrash_my.exe_8d0a3b"]).Cast<FileSystemJunk>().ToList();

            Assert.AreEqual(1, found.Count);
            StringAssert.EndsWith(found[0].Path.FullName, "AppCrash_my_app.exe_8d0a3b");
        }

        [TestMethod]
        public void Wer_TargetWithoutExecutables_FindsNothing()
        {
            Assert.AreEqual(0, Find(Target(), [Reports + @"\AppCrash_a.exe_1"]).Count());
            Assert.AreEqual(0, Find(new ApplicationUninstallerEntry(), [Reports + @"\AppCrash_a.exe_1"]).Count());
        }

        [TestMethod]
        public void Wer_ReportOfAnExecutableOutsideTheInstallLocation_IsNotFound()
        {
            var target = Target(Path.Combine(Location, "setup.exe"));
            var reports = new[] { Reports + @"\AppCrash_setup.exe_8d0a3b", Reports + @"\AppCrash_setup.exe_9999" };

            Assert.AreEqual(0, Find(target, reports, _ => @"C:\Other Vendor\setup.exe").Count());
            Assert.AreEqual(0, Find(target, reports, _ => Location + "2" + @"\setup.exe").Count());
            Assert.AreEqual(0, Find(target, reports, _ => null).Count());
            Assert.AreEqual(2, Find(target, reports, _ => Path.Combine(Location, "bin", "setup.exe")).Count());
        }

        [TestMethod]
        public void Wer_LocationWithoutTrust_FindsNothing()
        {
            var reports = new[] { Reports + @"\AppCrash_setup.exe_8d0a3b" };
            foreach (var location in new[] { @"E:\Games\Whatever", ProgramFiles, "" })
            {
                var target = new ApplicationUninstallerEntry { DisplayName = "Unrelated", InstallLocation = location, SortedExecutables = [Path.Combine(location, "setup.exe")] };
                Assert.AreEqual(0, Find(target, reports, _ => Path.Combine(location, "setup.exe")).Count(), location);
            }
        }

        [TestMethod]
        public void Wer_ReadAppPath_ReadsTheLineOfAUtf16Report()
        {
            var dir = Path.Combine(Path.GetTempPath(), "BcuTests-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                Assert.IsNull(WerScanner.ReadAppPath(dir));
                File.WriteAllLines(Path.Combine(dir, "Report.wer"), ["Version=1", "AppName=x", @"AppPath=C:\Program Files\Example Application\example.exe", "Other=1"], System.Text.Encoding.Unicode);

                Assert.AreEqual(@"C:\Program Files\Example Application\example.exe", WerScanner.ReadAppPath(dir));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [TestMethod]
        public void Tracing_SelectsOnlyWholeNameKeysOfBothKinds()
        {
            var selected = DebugTracingScanner.SelectMatchingSubKeys(["Example"],
            [
                "Example_RASAPI32", "example_RASMANCS", "Example2_RASAPI32", "Exam_RASAPI32", "ExampleExample_RASAPI32",
                "Example_Other", "Example"
            ]).ToList();

            CollectionAssert.AreEquivalent(new[] { "Example_RASAPI32", "example_RASMANCS" }, selected);
        }

        [TestMethod]
        public void Tracing_KeysOfAGenericProgramName_AreNotSelected()
        {
            // Every Squirrel application has an Update.exe, so these keys are not tied to one application
            var selected = DebugTracingScanner.SelectMatchingSubKeys(["Update", "Setup", "Example"],
                ["Update_RASAPI32", "Update_RASMANCS", "Setup_RASAPI32", "Example_RASAPI32"]).ToList();

            CollectionAssert.AreEqual(new[] { "Example_RASAPI32" }, selected);
        }

        [TestMethod]
        public void Tracing_KeyIsOpenedReadOnly()
        {
            var requests = new List<bool>();
            var scanner = new DebugTracingScanner(writable => { requests.Add(writable); return null; });
            var target = new ApplicationUninstallerEntry
            {
                DisplayName = "Example Application",
                InstallLocation = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles), "Example Application"),
                SortedExecutables = [@"C:\x\example.exe"]
            };

            Assert.AreEqual(0, scanner.FindJunk(target).Count());
            CollectionAssert.AreEqual(new[] { false }, requests);
        }
    }
}
