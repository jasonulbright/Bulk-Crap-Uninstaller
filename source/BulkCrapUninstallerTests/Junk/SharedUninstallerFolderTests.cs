using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using UninstallTools.Junk.Finders.Drive;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// The folder of an uninstaller and the uninstaller file are only offered for removal with an application
    /// if no other application uses them. Fixtures are created below a temporary program folder and removed afterwards.
    /// </summary>
    [TestClass]
    public class SharedUninstallerFolderTests
    {
        private string _root;
        private string[] _oldCustom;

        [TestInitialize]
        public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "fix3", Guid.NewGuid().ToString("N"), "Program Files Root");
            Directory.CreateDirectory(_root);
            _oldCustom = UninstallToolsGlobalConfig.CustomProgramFiles;
            UninstallToolsGlobalConfig.CustomProgramFiles = [_root];
        }

        [TestCleanup]
        public void Cleanup()
        {
            UninstallToolsGlobalConfig.CustomProgramFiles = _oldCustom;
            try { Directory.Delete(Path.GetDirectoryName(_root)!, true); }
            catch (IOException) { }
        }

        private string Fixture(string relativeFolder, string file)
        {
            var folder = Path.Combine(_root, relativeFolder);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, file);
            File.WriteAllText(path, "x");
            return path;
        }

        private static ApplicationUninstallerEntry Entry(string name, string uninstaller, UninstallerType kind = UninstallerType.Unknown) => new()
        {
            DisplayName = name,
            UninstallerFullFilename = uninstaller,
            UninstallerLocation = Path.GetDirectoryName(uninstaller),
            UninstallerKind = kind
        };

        private static List<IJunkResult> Run(UninstallerLocationScanner scanner, ApplicationUninstallerEntry target, params ApplicationUninstallerEntry[] all)
        {
            scanner.Setup(all);
            return scanner.FindJunk(target).ToList();
        }

        private static bool IsOffered(IEnumerable<IJunkResult> results) =>
            results.Any(x => x.Confidence.GetConfidence() >= ConfidenceLevel.Good);

        [TestMethod]
        public void UninstallerFolder_OfOneApplication_IsOffered()
        {
            var a = Entry("Alpha", Fixture(@"Vendor\Alpha", "unins000.exe"));
            Assert.IsTrue(IsOffered(Run(new UninstallerLocationScanner(), a, a)));
        }

        [TestMethod]
        public void UninstallerFolder_SharedByTwoApplications_IsNotOffered()
        {
            var shared = Fixture(@"Common Files\Vendor Shared\ClickToRun", "x.exe");
            var a = Entry("Alpha", shared);
            var b = Entry("Beta", shared);
            Assert.IsFalse(IsOffered(Run(new UninstallerLocationScanner(), a, a, b)));
        }

        [TestMethod]
        public void UninstallerFolder_ContainingOtherUninstaller_IsNotOffered()
        {
            var a = Entry("Alpha", Fixture(@"Vendor\Suite", "unins000.exe"));
            var b = Entry("Beta", Fixture(@"Vendor\Suite\Beta", "unins000.exe"));
            Assert.IsFalse(IsOffered(Run(new UninstallerLocationScanner(), a, a, b)));
        }

        [TestMethod]
        public void UninstallerFolder_OutsideProgramFolderWithSamePrefix_IsNotOffered()
        {
            var other = Path.Combine(Path.GetDirectoryName(_root)!, "Program Files Root2");
            Directory.CreateDirectory(Path.Combine(other, "Other"));
            var file = Path.Combine(other, "Other", "unins000.exe");
            File.WriteAllText(file, "x");
            var a = Entry("Alpha", file);
            Assert.IsFalse(Run(new UninstallerLocationScanner(), a, a).Any());
        }

        [TestMethod]
        public void UninstallerFile_SharedByTwoApplications_IsNotOffered()
        {
            var shared = Fixture(@"Common Files\Vendor Shared\ClickToRun", "x.exe");
            var a = Entry("Alpha", shared, UninstallerType.InnoSetup);
            var b = Entry("Beta", shared, UninstallerType.InnoSetup);
            var scanner = new SpecificUninstallerKindScanner();
            scanner.Setup(new[] { a, b });
            Assert.AreEqual(0, scanner.FindJunk(a).Count());
        }

        [TestMethod]
        public void UninstallerFile_OfOneApplication_IsOffered()
        {
            var a = Entry("Alpha", Fixture(@"Vendor\Alpha", "unins000.exe"), UninstallerType.InnoSetup);
            var scanner = new SpecificUninstallerKindScanner();
            scanner.Setup(new[] { a });
            Assert.IsTrue(IsOffered(scanner.FindJunk(a)));
        }
    }
}
