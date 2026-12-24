using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class PathToolsInstallLocationTests
    {
        [TestMethod]
        [DataRow(@"C:\App", @"C:\App\x.exe")]
        [DataRow(@"C:\App", @"C:\App")]
        [DataRow(@"C:\App\", @"C:\App\sub\x.exe")]
        [DataRow(@"C:\APP", @"c:\app\X.EXE")]
        [DataRow(@"""C:\App""", @"""C:\App\x.exe""")]
        [DataRow(@"C:\Program Files\App", @"C:\Program Files\App\bin\x.exe")]
        public void IsPathInsideInstallLocation_PathBelowLocation_ReturnsTrue(string location, string path)
        {
            Assert.IsTrue(PathTools.IsPathInsideInstallLocation(location, path));
        }

        [TestMethod]
        [DataRow(@"C:\App", @"C:\App2\x.exe")]
        [DataRow(@"C:\App", @"C:\Application")]
        [DataRow(@"C:\App", @"C:\Other\App\x.exe")]
        [DataRow(@"C:\App\Sub", @"C:\App\x.exe")]
        [DataRow(@"C:\App", @"D:\App\x.exe")]
        [DataRow(@"C:\App", @"App\x.exe")]
        [DataRow(@"C:\App", @"x.exe")]
        [DataRow(@"C:\App", @"")]
        [DataRow(@"C:\App", null)]
        [DataRow(@"", @"C:\App\x.exe")]
        [DataRow(null, @"C:\App\x.exe")]
        [DataRow(@"App", @"C:\App\x.exe")]
        public void IsPathInsideInstallLocation_UnrelatedPath_ReturnsFalse(string location, string path)
        {
            Assert.IsFalse(PathTools.IsPathInsideInstallLocation(location, path));
        }

        [TestMethod]
        [DataRow(@"C:\")]
        [DataRow(@"C:")]
        [DataRow(@"c:\")]
        [DataRow(@"\\server\share")]
        [DataRow(@"\\server\share\")]
        [DataRow(@"\\server")]
        public void IsPathInsideInstallLocation_RootLocation_MatchesNothing(string location)
        {
            Assert.IsFalse(PathTools.IsPathInsideInstallLocation(location, @"C:\App\x.exe"));
            Assert.IsFalse(PathTools.IsPathInsideInstallLocation(location, @"C:\x.exe"));
            Assert.IsFalse(PathTools.IsPathInsideInstallLocation(location, @"\\server\share\x.exe"));
            Assert.IsFalse(PathTools.IsPathInsideInstallLocation(location, location));
        }

        [TestMethod]
        public void ContainsPathSegments_WholeSegments_ReturnsTrue()
        {
            Assert.IsTrue(PathTools.ContainsPathSegments(@"C:\App\x.exe", @"C:\App"));
            Assert.IsTrue(PathTools.ContainsPathSegments(@"C:\App", @"C:\App\"));
            Assert.IsTrue(PathTools.ContainsPathSegments(@"""C:\App\x.exe"" -run", @"C:\app"));
            // The same path without the drive, as written by volume-relative paths, only when asked for
            Assert.IsTrue(PathTools.ContainsPathSegments(@"\Device\HarddiskVolume3\Program Files\App\x.exe", @"D:\Program Files\App", true));
            Assert.IsFalse(PathTools.ContainsPathSegments(@"\Device\HarddiskVolume3\Program Files\App\x.exe", @"D:\Program Files\App"));
        }

        [TestMethod]
        public void ContainsPathSegments_OtherDriveOrShare_NeverMatches()
        {
            foreach (var allowUnrooted in new[] { false, true })
            {
                Assert.IsFalse(PathTools.ContainsPathSegments(@"D:\Stuff\Setup\a.exe", @"C:\Setup", allowUnrooted));
                Assert.IsFalse(PathTools.ContainsPathSegments(@"D:\Program Files\Foo\a.exe", @"C:\Program Files\Foo", allowUnrooted));
                Assert.IsFalse(PathTools.ContainsPathSegments(@"C:\Users\x\App\a.exe", @"\\srv\share\App", allowUnrooted));
            }
        }

        [TestMethod]
        public void ContainsPathSegments_PartialSegmentsAndRoots_ReturnsFalse()
        {
            Assert.IsFalse(PathTools.ContainsPathSegments(@"C:\App2\x.exe", @"C:\App"));
            Assert.IsFalse(PathTools.ContainsPathSegments(@"C:\MyApp\x.exe", @"C:\App"));
            Assert.IsFalse(PathTools.ContainsPathSegments(@"C:\Program Files (x86)\Other\x.exe", @"D:\Program Files"));
            Assert.IsFalse(PathTools.ContainsPathSegments(@"C:\Windows\x.exe", @"C:\"));
            Assert.IsFalse(PathTools.ContainsPathSegments(@"C:\Windows\x.exe", @"\\server\share"));
            Assert.IsFalse(PathTools.ContainsPathSegments(null, @"C:\App"));
            Assert.IsFalse(PathTools.ContainsPathSegments(@"C:\App", null));
        }

        [TestMethod]
        public void IsPathAtOrInside_SegmentsAndRoots()
        {
            Assert.IsTrue(PathTools.IsPathAtOrInside(@"C:\App", @"C:\App"));
            Assert.IsTrue(PathTools.IsPathAtOrInside(@"C:\App", @"C:\App\Sub\"));
            Assert.IsFalse(PathTools.IsPathAtOrInside(@"C:\App", @"C:\App2"));
            // A root protects everything on its drive, but not other drives
            Assert.IsTrue(PathTools.IsPathAtOrInside(@"C:\", @"C:\App"));
            Assert.IsFalse(PathTools.IsPathAtOrInside(@"C:\", @"D:\App"));
        }

        [TestMethod]
        public void IsUsableInstallLocation_OnlyFolderBelowRoot()
        {
            Assert.IsTrue(PathTools.IsUsableInstallLocation(@"C:\App"));
            Assert.IsTrue(PathTools.IsUsableInstallLocation(@"\\server\share\App"));
            Assert.IsFalse(PathTools.IsUsableInstallLocation(@"C:\"));
            Assert.IsFalse(PathTools.IsUsableInstallLocation(@"App"));
            Assert.IsFalse(PathTools.IsUsableInstallLocation(@""));
            Assert.IsFalse(PathTools.IsUsableInstallLocation(null));
        }
    }
}
