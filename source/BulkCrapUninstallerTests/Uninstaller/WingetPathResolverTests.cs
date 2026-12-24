using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Uninstaller
{
    [TestClass]
    public class WingetPathResolverTests
    {
        private const string Local = @"C:\Users\someone\AppData\Local";
        private const string Alias = @"C:\Users\someone\AppData\Local\Microsoft\WindowsApps\winget.exe";
        private const string Work = @"C:\Work\Folder";

        private static string Resolve(string path, IEnumerable<string> existing, string[] packages = null, string local = Local, string current = Work)
        {
            var files = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
            return WingetPathResolver.Resolve(local, path, current, @"C:\Program Files", files.Contains,
                (_, _) => packages ?? []);
        }

        [TestMethod]
        public void Resolve_PlantedFileInCurrentDirectory_IsNeverChosen()
        {
            var planted = Path.Combine(Work, "winget.exe");

            Assert.IsNull(Resolve(@"C:\Windows;C:\Windows\System32", [planted]));
        }

        [TestMethod]
        [DataRow(@"")]
        [DataRow(@".")]
        [DataRow(@";;")]
        [DataRow(@"C:\Work\Folder")]
        [DataRow(@"C:\WORK\FOLDER\")]
        [DataRow(@"""C:\Work\Folder""")]
        [DataRow(@"C:\Work\Folder\..\Folder")]
        [DataRow(@"bin;tools\sub")]
        public void Resolve_CurrentDirectoryOrRelativePathEntry_IsNotSearched(string path)
        {
            // Every way a relative entry could be read: as written, against the process directory,
            // and against the injected current directory
            var planted = new List<string> { Path.Combine(Work, "winget.exe"), "winget.exe", @".\winget.exe" };
            foreach (var relative in new[] { "bin", @"tools\sub" })
            {
                planted.Add(Path.Combine(relative, "winget.exe"));
                planted.Add(Path.GetFullPath(Path.Combine(relative, "winget.exe")));
                planted.Add(Path.Combine(Work, relative, "winget.exe"));
            }
            planted.Add(Path.GetFullPath("winget.exe"));

            Assert.IsNull(Resolve(path, planted));
        }

        [TestMethod]
        public void Resolve_PlantedFileDoesNotWinOverTheAlias()
        {
            var result = Resolve(@"C:\Work\Folder;C:\Tools", [Path.Combine(Work, "winget.exe"), Alias]);

            Assert.AreEqual(Alias, result);
        }

        [TestMethod]
        public void Resolve_AliasComesBeforePath()
        {
            var result = Resolve(@"C:\Tools", [Alias, @"C:\Tools\winget.exe"]);

            Assert.AreEqual(Alias, result);
        }

        [TestMethod]
        public void Resolve_NoAlias_UsesAbsolutePathEntry()
        {
            var result = Resolve(@"C:\Windows;C:\Tools\;""C:\More""", [@"C:\Tools\winget.exe", @"C:\More\winget.exe"]);

            Assert.AreEqual(@"C:\Tools\winget.exe", result);
        }

        [TestMethod]
        public void Resolve_FallsBackToPerMachinePackage_NewestFirst()
        {
            var old = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_1.20.1_x64__8wekyb3d8bbwe";
            var newest = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_1.30.2_x64__8wekyb3d8bbwe";

            var result = Resolve(@"C:\Windows", [Path.Combine(old, "winget.exe"), Path.Combine(newest, "winget.exe")], [old, newest]);

            Assert.AreEqual(Path.Combine(newest, "winget.exe"), result);
        }

        [TestMethod]
        public void Resolve_PerMachinePackages_AreOrderedByNumericVersion()
        {
            var higher = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_1.27.350.0_x64__8wekyb3d8bbwe";
            var lower = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_1.9.25200.0_x64__8wekyb3d8bbwe";

            var result = Resolve(@"C:\Windows", [Path.Combine(higher, "winget.exe"), Path.Combine(lower, "winget.exe")], [lower, higher]);

            Assert.AreEqual(Path.Combine(higher, "winget.exe"), result);
        }

        [TestMethod]
        public void Resolve_PerMachinePackageWithoutReadableVersion_IsUsedLast()
        {
            var odd = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_zzz_x64__8wekyb3d8bbwe";
            var real = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_1.2.3.0_x64__8wekyb3d8bbwe";

            var result = Resolve(@"C:\Windows", [Path.Combine(odd, "winget.exe"), Path.Combine(real, "winget.exe")], [odd, real]);

            Assert.AreEqual(Path.Combine(real, "winget.exe"), result);
        }

        [TestMethod]
        public void Resolve_PerMachinePackagesWithThreeAndFiveVersionParts_AreHandled()
        {
            var three = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_1.28.0_x64__8wekyb3d8bbwe";
            var four = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_1.27.350.0_x64__8wekyb3d8bbwe";
            var five = @"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_9.9.9.9.9_x64__8wekyb3d8bbwe";

            var result = Resolve(@"C:\Windows", [Path.Combine(five, "winget.exe"), Path.Combine(four, "winget.exe"), Path.Combine(three, "winget.exe")], [five, four, three]);

            // A version with five parts cannot be read, so it is used last
            Assert.AreEqual(Path.Combine(three, "winget.exe"), result);
        }

        [TestMethod]
        public void Resolve_NothingInstalled_ReturnsNull()
        {
            Assert.IsNull(Resolve(@"C:\Windows", []));
            Assert.IsNull(Resolve(null, [], local: null));
        }

        [TestMethod]
        public void Resolve_RelativeLocalAppData_IsIgnored()
        {
            Assert.IsNull(Resolve("", [Path.Combine("Microsoft", "WindowsApps", "winget.exe")], local: "."));
        }

        [TestMethod]
        public void Resolve_RealFileInRealCurrentDirectory_IsNotChosen()
        {
            var folder = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "winget", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllBytes(Path.Combine(folder, "winget.exe"), []);

                var result = WingetPathResolver.Resolve(null, folder + ";.", folder, null, File.Exists, (_, _) => []);

                Assert.IsNull(result);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
