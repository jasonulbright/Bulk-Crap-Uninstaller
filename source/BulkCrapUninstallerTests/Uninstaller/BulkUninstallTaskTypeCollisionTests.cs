using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstallerTests.Uninstaller
{
    /// <summary>
    ///     Only the comparison of the uninstaller kinds runs. No task and no uninstaller is started.
    /// </summary>
    [TestClass]
    public class BulkUninstallTaskTypeCollisionTests
    {
        [TestMethod]
        public void EveryUninstallerType_HasACollisionClass()
        {
            // A kind without a case reaches Debug.Fail, which fails this test in a Debug build
            foreach (var type in Enum.GetValues<UninstallerType>())
            {
                BulkUninstallTask.CheckForTypeCollisions(type, []);
                BulkUninstallTask.CheckForTypeCollisions(type, [type]);
            }
        }

        [TestMethod]
        public void Oculus_RunsOneAtATime_AndTogetherWithOtherKinds()
        {
            // OculusHelper restarts the Oculus service after each removal
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Oculus, [UninstallerType.Oculus]));
            Assert.IsTrue(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Oculus, [UninstallerType.Steam, UninstallerType.Oculus]));

            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Oculus, []));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Oculus, [UninstallerType.Msiexec]));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Oculus, [UninstallerType.Steam]));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Oculus, [UninstallerType.Unknown]));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Msiexec, [UninstallerType.Oculus]));
            Assert.IsFalse(BulkUninstallTask.CheckForTypeCollisions(UninstallerType.Steam, [UninstallerType.Oculus]));
        }
    }
}
