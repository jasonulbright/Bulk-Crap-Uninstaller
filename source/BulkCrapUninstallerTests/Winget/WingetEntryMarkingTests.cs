using System.IO;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Factory.InfoAdders;
using UninstallTools.Uninstaller;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetEntryMarkingTests
    {
        [TestMethod]
        [DataRow("winget uninstall --product-code Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe", "Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe")]
        [DataRow("winget uninstall --product-code mikf.gallery-dl_Microsoft.Winget.Source_8wekyb3d8bbwe", "mikf.gallery-dl_Microsoft.Winget.Source_8wekyb3d8bbwe")]
        [DataRow("  winget   uninstall  --product-code  A.B_Microsoft.Winget.Source_8wekyb3d8bbwe  ", "A.B_Microsoft.Winget.Source_8wekyb3d8bbwe")]
        [DataRow("WINGET.EXE Uninstall --Product-Code A.B", "A.B")]
        [DataRow("winget uninstall --product-code \"A.B_Source\"", "A.B_Source")]
        public void TryGetProductCode_RegisteredCommand_ReturnsCode(string command, string expected)
        {
            Assert.IsTrue(WingetUninstallString.TryGetProductCode(command, out var code));
            Assert.AreEqual(expected, code);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("winget")]
        [DataRow("winget uninstall")]
        [DataRow("winget uninstall --product-code")]
        [DataRow("winget uninstall --id A.B")]
        [DataRow("winget uninstall --id A.B --silent")]
        [DataRow("winget uninstall --product-code A.B --silent")]
        [DataRow("winget install --product-code A.B")]
        [DataRow(@"C:\Program Files\winget-tool\uninstall.exe /S")]
        [DataRow(@"""C:\Program Files\winget\winget.exe"" uninstall --product-code A.B")]
        [DataRow("mywinget uninstall --product-code A.B")]
        [DataRow("winget uninstall --product-code A.B & calc")]
        [DataRow("winget uninstall --product-code A.B&calc")]
        [DataRow("winget uninstall --product-code %TEMP%")]
        [DataRow("msiexec /x {7CBE2A8E-3F4A-4F64-9A4B-5E5E2D2F9D11}")]
        public void TryGetProductCode_OtherCommands_AreNotMatched(string command)
        {
            Assert.IsFalse(WingetUninstallString.TryGetProductCode(command, out var code));
            Assert.IsNull(code);
        }

        [TestMethod]
        public void GetUninstallerType_RegisteredWingetCommand_IsWinget()
        {
            Assert.AreEqual(UninstallerType.Winget,
                UninstallerTypeAdder.GetUninstallerType("winget uninstall --product-code A.B_Microsoft.Winget.Source_8wekyb3d8bbwe"));
        }

        [TestMethod]
        [DataRow("winget uninstall --id A.B")]
        [DataRow("winget uninstall --product-code A.B --silent")]
        [DataRow(@"C:\winget-fixtures\does-not-exist\uninstall.exe /S")]
        public void GetUninstallerType_CommandThatOnlyMentionsWinget_StaysUnknown(string command)
        {
            Assert.AreEqual(UninstallerType.Unknown, UninstallerTypeAdder.GetUninstallerType(command));
        }

        [TestMethod]
        public void TypeAdder_UnknownEntryWithWingetCommand_BecomesWinget()
        {
            var entry = new ApplicationUninstallerEntry
            {
                DisplayName = "Exiv2",
                UninstallString = "winget uninstall --product-code Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe"
            };

            new UninstallerTypeAdder().AddMissingInformation(entry);

            Assert.AreEqual(UninstallerType.Winget, entry.UninstallerKind);
        }

        [TestMethod]
        public void ProductCodeAdder_SetsCodeFromUninstallOrQuietString()
        {
            var adder = new WingetProductCodeAdder();
            var fromUninstall = new ApplicationUninstallerEntry { UninstallString = "winget uninstall --product-code A.B" };
            var fromQuiet = new ApplicationUninstallerEntry
            {
                UninstallString = @"C:\x\unins000.exe",
                QuietUninstallString = "winget uninstall --product-code C.D"
            };
            var other = new ApplicationUninstallerEntry { UninstallString = "winget uninstall --id A.B" };
            var empty = new ApplicationUninstallerEntry();

            adder.AddMissingInformation(fromUninstall);
            adder.AddMissingInformation(fromQuiet);
            adder.AddMissingInformation(other);
            adder.AddMissingInformation(empty);

            Assert.AreEqual("A.B", fromUninstall.WingetProductCode);
            Assert.AreEqual("C.D", fromQuiet.WingetProductCode);
            Assert.IsNull(other.WingetProductCode);
            Assert.IsNull(empty.WingetProductCode);
        }

        [TestMethod]
        public void CheckForTypeCollisions_Winget_RunsOneAtATimeWithMsiexecGroup()
        {
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Winget, [UninstallerType.Winget]));
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Winget, [UninstallerType.Msiexec]));
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Msiexec, [UninstallerType.Winget]));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Winget, [UninstallerType.Steam]));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Winget, []));
        }

        [TestMethod]
        public void SerializeApplicationEntries_WingetFields_RoundTrip()
        {
            var path = Path.GetTempFileName();
            try
            {
                var entry = new ApplicationUninstallerEntry
                {
                    DisplayName = "Exiv2",
                    UninstallerKind = UninstallerType.Winget,
                    WingetProductCode = "Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe"
                };

                ApplicationEntrySerializer.SerializeApplicationEntries(path, [entry]);
                var result = SerializationTools.DeserializeFromXml<ApplicationEntrySerializer>(path);

                Assert.HasCount(1, result.Items);
                Assert.AreEqual(UninstallerType.Winget, result.Items[0].UninstallerKind);
                Assert.AreEqual("Exiv2.Exiv2_Microsoft.Winget.Source_8wekyb3d8bbwe", result.Items[0].WingetProductCode);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
