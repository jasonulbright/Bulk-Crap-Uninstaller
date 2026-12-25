using System;
using Klocman.IO;
using Klocman.Native;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class MsiToolsUserInterfaceTests
    {
        [TestMethod]
        public void MsiQuery_RunsWithTheWindowsInstallerUserInterfaceTurnedOff()
        {
            // A read-only query of a product code that is not installed
            Assert.IsFalse(MsiTools.IsInstalled(new Guid("11111111-2222-3333-4444-555555555555")));

            // NOCHANGE returns the level that is in effect and changes nothing
            var level = MsiWrapper.MsiSetInternalUI(MsiWrapper.INSTALLUILEVEL.INSTALLUILEVEL_NOCHANGE, IntPtr.Zero);

            Assert.AreEqual(MsiWrapper.INSTALLUILEVEL.INSTALLUILEVEL_NONE, level);
        }
    }
}
