using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ProcessToolsTests
    {
        [TestMethod]
        [DataRow("winget uninstall --product-code mikf.gallery-dl_Microsoft.Winget.Source_8wekyb3d8bbwe", "winget",
            "uninstall --product-code mikf.gallery-dl_Microsoft.Winget.Source_8wekyb3d8bbwe")]
        [DataRow("winget uninstall --product-code Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe", "winget",
            "uninstall --product-code Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe")]
        [DataRow("winget uninstall /id a.b", "winget", "uninstall /id a.b")]
        public void SeparateArgsFromCommand_SplitsBareCommandFollowedBySwitches(string command, string fileName, string args)
        {
            var result = ProcessTools.SeparateArgsFromCommand(command);

            Assert.AreEqual(fileName, result.FileName);
            Assert.AreEqual(args, result.Arguments);
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\App\unins000.exe /SILENT", @"C:\Program Files\App\unins000.exe", "/SILENT")]
        [DataRow(@"""C:\Program Files\App\setup.exe"" /x --id a.b", @"C:\Program Files\App\setup.exe", "/x --id a.b")]
        [DataRow(@"setup.exe /s", "setup.exe", "/s")]
        [DataRow("my app.exe", "my app.exe", "")]
        public void SeparateArgsFromCommand_KeepsPathAndDottedCommandsIntact(string command, string fileName, string args)
        {
            var result = ProcessTools.SeparateArgsFromCommand(command);

            Assert.AreEqual(fileName, result.FileName);
            Assert.AreEqual(args, result.Arguments);
        }
    }
}
