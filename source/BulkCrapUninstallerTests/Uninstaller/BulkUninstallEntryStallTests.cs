using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Uninstaller;
using Activity = UninstallTools.Uninstaller.BulkUninstallEntry.UninstallerActivity;

namespace BulkCrapUninstallerTests.Uninstaller
{
    [TestClass]
    public class BulkUninstallEntryStallTests
    {
        [TestMethod]
        [DataRow(0f, 0f, Activity.Idle)]
        [DataRow(1f, 10240f, Activity.Idle)]
        [DataRow(10f, 0f, Activity.CpuWithoutIo)]
        [DataRow(10f, 10240f, Activity.CpuWithoutIo)]
        [DataRow(0f, 20000f, Activity.Working)]
        [DataRow(50f, 20000f, Activity.Working)]
        public void ClassifyActivity_UsesCpuAndIoThresholds(float cpu, float io, Activity expected)
        {
            Assert.AreEqual(expected, BulkUninstallEntry.ClassifyActivity(cpu, io));
        }

        [TestMethod]
        public void CombineActivity_NoProcesses_IsUnknown()
        {
            Assert.AreEqual(Activity.Unknown, BulkUninstallEntry.CombineActivity([]));
        }

        [TestMethod]
        public void CombineActivity_AnyWorkingProcess_IsWorking()
        {
            Assert.AreEqual(Activity.Working,
                BulkUninstallEntry.CombineActivity([Activity.Idle, Activity.Working, Activity.CpuWithoutIo]));
        }

        [TestMethod]
        public void CombineActivity_CpuWithoutIoOutweighsIdle()
        {
            Assert.AreEqual(Activity.CpuWithoutIo, BulkUninstallEntry.CombineActivity([Activity.Idle, Activity.CpuWithoutIo]));
            Assert.AreEqual(Activity.Idle, BulkUninstallEntry.CombineActivity([Activity.Idle, Activity.Idle]));
        }

        [TestMethod]
        public void IsStalled_IdleBeyondLimit_IsTrue()
        {
            Assert.IsFalse(BulkUninstallEntry.IsStalled(BulkUninstallEntry.IdleSampleLimit, 0));
            Assert.IsTrue(BulkUninstallEntry.IsStalled(BulkUninstallEntry.IdleSampleLimit + 1, 0));
        }

        [TestMethod]
        public void IsStalled_CpuWithoutIoUsesLongerLimit()
        {
            Assert.IsFalse(BulkUninstallEntry.IsStalled(0, BulkUninstallEntry.IdleSampleLimit + 1));
            Assert.IsFalse(BulkUninstallEntry.IsStalled(0, BulkUninstallEntry.CpuWithoutIoSampleLimit));
            Assert.IsTrue(BulkUninstallEntry.IsStalled(0, BulkUninstallEntry.CpuWithoutIoSampleLimit + 1));
            Assert.IsGreaterThan(BulkUninstallEntry.IdleSampleLimit, BulkUninstallEntry.CpuWithoutIoSampleLimit);
        }
    }
}
