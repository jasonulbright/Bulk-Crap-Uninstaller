using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class PathToolsDriveRootTests
    {
        [TestMethod]
        [DataRow(@"C:\")]
        [DataRow(@"C:")]
        [DataRow(@"c:/")]
        [DataRow(@"""D:\""")]
        [DataRow(@"\\server\share")]
        [DataRow(@"\\server\share\")]
        public void IsDriveRoot_Roots_ReturnsTrue(string path)
        {
            Assert.IsTrue(PathTools.IsDriveRoot(path));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        [DataRow(@"C:\Folder")]
        [DataRow(@"C:\Folder\")]
        [DataRow(@"\\server\share\Folder")]
        public void IsDriveRoot_NonRoots_ReturnsFalse(string path)
        {
            Assert.IsFalse(PathTools.IsDriveRoot(path));
        }
    }
}
