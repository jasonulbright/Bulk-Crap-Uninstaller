using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ChocolateyFactoryTests
    {
        private const string Header = "Chocolatey v2.2.2\r\n";

        private const string PackageA =
            "chocolatey 2.2.2\r\n" +
            " Title: Chocolatey | Published: 5/1/2024\r\n" +
            " Number of Downloads: 100 | Downloads for this version: 10\r\n" +
            " Tags: chocolatey\r\n" +
            " Software Site: https://chocolatey.org\r\n" +
            " Summary: Software management\r\n" +
            " Description: Long text.\r\n" +
            "  Continued line: not a key\r\n";

        private const string PackageB =
            "git 2.43.0\r\n" +
            " Title: Git | Published: 1/2/2024\r\n" +
            " Tags: git | Tags: vcs\r\n" +
            " Summary: Distributed version control\r\n";

        private const string Footer = "2 packages found.\r\n";

        [TestMethod]
        public void SplitPackageBlocks_ReturnsTheOnlyPackage()
        {
            var blocks = ChocolateyFactory.SplitPackageBlocks(Header + PackageA + "1 packages found.\r\n");

            Assert.AreEqual(1, blocks.Count);
            Assert.IsTrue(ChocolateyFactory.TryParsePackageHeader(blocks[0], out var header));
            Assert.AreEqual("chocolatey", header.Name);
            Assert.AreEqual("2.2.2", header.Version);
        }

        [TestMethod]
        public void SplitPackageBlocks_ReturnsTheLastPackage()
        {
            var blocks = ChocolateyFactory.SplitPackageBlocks(Header + PackageA + PackageB + Footer);

            Assert.AreEqual(2, blocks.Count);
            Assert.IsTrue(ChocolateyFactory.TryParsePackageHeader(blocks[0], out var first));
            Assert.IsTrue(ChocolateyFactory.TryParsePackageHeader(blocks[1], out var last));
            Assert.AreEqual("chocolatey", first.Name);
            Assert.AreEqual("git", last.Name);
            Assert.AreEqual("2.43.0", last.Version);
            Assert.IsFalse(blocks[0].Contains("Git"));
        }

        [TestMethod]
        public void SplitPackageBlocks_AcceptsLfLineEndings()
        {
            var output = (Header + PackageA + PackageB + Footer).Replace("\r\n", "\n");

            Assert.AreEqual(2, ChocolateyFactory.SplitPackageBlocks(output).Count);
        }

        [TestMethod]
        public void SplitPackageBlocks_ReturnsNothingForOutputWithoutPackages()
        {
            Assert.AreEqual(0, ChocolateyFactory.SplitPackageBlocks("Chocolatey v2.2.2\r\n0 packages found.\r\n").Count);
            Assert.AreEqual(0, ChocolateyFactory.SplitPackageBlocks(null).Count);
        }

        [TestMethod]
        public void ExtractPackageInformation_KeepsFirstValueOfRepeatedKey()
        {
            var block = ChocolateyFactory.SplitPackageBlocks(Header + PackageB + Footer).Single();

            var kvps = ChocolateyFactory.ExtractPackageInformation(block);

            Assert.AreEqual("Git", kvps["Title"]);
            Assert.AreEqual("git", kvps["Tags"]);
            Assert.AreEqual("Distributed version control", kvps["Summary"]);
        }
    }
}
