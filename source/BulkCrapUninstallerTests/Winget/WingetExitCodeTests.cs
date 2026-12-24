using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    [TestClass]
    public class WingetExitCodeTests
    {
        // Hex and decimal values come from the table in the winget documentation (returnCodes.md)
        [TestMethod]
        [DataRow(0, WingetExitCode.Success)]
        [DataRow(-1978335212, WingetExitCode.NoApplicationsFound)]
        [DataRow(-1978335210, WingetExitCode.MultipleApplicationsFound)]
        [DataRow(-1978335207, WingetExitCode.CommandRequiresAdmin)]
        [DataRow(-1978335185, WingetExitCode.NoUninstallInfoFound)]
        [DataRow(-1978335184, WingetExitCode.ExecUninstallCommandFailed)]
        [DataRow(-1978335162, WingetExitCode.SourceAgreementsNotAccepted)]
        [DataRow(-1978335145, WingetExitCode.PortableUninstallFailed)]
        [DataRow(-1978335130, WingetExitCode.MultipleUninstallFailed)]
        [DataRow(-1978335107, WingetExitCode.AdminContextActionProhibited)]
        [DataRow(-1978334975, WingetExitCode.PackageInUse)]
        [DataRow(-1978334967, WingetExitCode.RebootRequiredToFinish)]
        public void Classify_KnownExitCode_ReturnsSymbol(int exitCode, WingetExitCode expected)
        {
            Assert.AreEqual(expected, WingetExitCodes.Classify(exitCode));
        }

        [TestMethod]
        public void Classify_HexValuesMatchDocumentedDecimals()
        {
            Assert.AreEqual(-1978335210, unchecked((int)0x8A150016u));
            Assert.AreEqual(-1978335107, unchecked((int)0x8A15007Du));
            Assert.AreEqual(WingetExitCode.AdminContextActionProhibited, WingetExitCodes.Classify(unchecked((int)0x8A15007Du)));
            Assert.AreEqual(WingetExitCode.PackageInUse, WingetExitCodes.Classify(unchecked((int)0x8A150101u)));
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(-1)]
        [DataRow(1603)]
        [DataRow(int.MinValue)]
        [DataRow(-1978335209)]
        public void Classify_UnknownExitCode_ReturnsOther(int exitCode)
        {
            Assert.AreEqual(WingetExitCode.Other, WingetExitCodes.Classify(exitCode));
        }

        [TestMethod]
        [DataRow(WingetExitCode.NoApplicationsFound, true)]
        [DataRow(WingetExitCode.NoUninstallInfoFound, true)]
        [DataRow(WingetExitCode.AdminContextActionProhibited, true)]
        [DataRow(WingetExitCode.SourceAgreementsNotAccepted, true)]
        [DataRow(WingetExitCode.CommandRequiresAdmin, true)]
        [DataRow(WingetExitCode.MultipleApplicationsFound, false)]
        [DataRow(WingetExitCode.ExecUninstallCommandFailed, false)]
        [DataRow(WingetExitCode.PortableUninstallFailed, false)]
        [DataRow(WingetExitCode.PackageInUse, false)]
        [DataRow(WingetExitCode.Success, false)]
        [DataRow(WingetExitCode.Other, false)]
        public void AllowsVendorFallback_OnlyWhenWingetDidNotRunTheUninstaller(WingetExitCode code, bool expected)
        {
            Assert.AreEqual(expected, WingetExitCodes.AllowsVendorFallback(code));
        }

        [TestMethod]
        [DataRow(-1978335212)]
        [DataRow(-1978335210)]
        [DataRow(-1978335207)]
        [DataRow(-1978335185)]
        [DataRow(-1978335184)]
        [DataRow(-1978335162)]
        [DataRow(-1978335145)]
        [DataRow(-1978335130)]
        [DataRow(-1978335107)]
        [DataRow(-1978334975)]
        [DataRow(-1978334967)]
        public void GetMessage_KnownExitCode_HasOwnText(int exitCode)
        {
            var message = WingetExitCodes.GetMessage(exitCode);

            Assert.IsFalse(string.IsNullOrWhiteSpace(message));
            Assert.IsFalse(message.StartsWith("Winget_Error_"));
            Assert.IsFalse(message.Contains("0x"));
        }

        [TestMethod]
        public void GetMessage_UnknownExitCode_ShowsHexValue()
        {
            StringAssert.Contains(WingetExitCodes.GetMessage(-1), "0xFFFFFFFF");
            StringAssert.Contains(WingetExitCodes.GetMessage(1603), "0x00000643");
        }
    }
}
