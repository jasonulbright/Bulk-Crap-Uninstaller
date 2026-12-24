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
        public void NextIdleCount_OnlyWorkingResets()
        {
            Assert.AreEqual(0, BulkUninstallEntry.NextIdleCount(25, Activity.Working));
            Assert.AreEqual(26, BulkUninstallEntry.NextIdleCount(25, Activity.Idle));
            Assert.AreEqual(25, BulkUninstallEntry.NextIdleCount(25, Activity.CpuWithoutIo));
            Assert.AreEqual(25, BulkUninstallEntry.NextIdleCount(25, Activity.Unknown));
        }

        [TestMethod]
        public void NextIdleCount_FlickerBetweenIdleAndCpuWithoutIo_StillReachesLimit()
        {
            var count = 0;
            for (var i = 0; i < 2 * BulkUninstallEntry.IdleSampleLimit + 2; i++)
                count = BulkUninstallEntry.NextIdleCount(count, i % 2 == 0 ? Activity.Idle : Activity.CpuWithoutIo);

            Assert.IsTrue(BulkUninstallEntry.IsStalled(count));
        }

        [TestMethod]
        public void NextIdleCount_CpuWithoutIoAlone_IsNeverStalled()
        {
            var count = 0;
            for (var i = 0; i < 10 * BulkUninstallEntry.IdleSampleLimit; i++)
                count = BulkUninstallEntry.NextIdleCount(count, Activity.CpuWithoutIo);

            Assert.IsFalse(BulkUninstallEntry.IsStalled(count));
        }

        [TestMethod]
        public void NextIdleCount_WorkingSampleBreaksTheRun()
        {
            var count = 0;
            for (var i = 0; i < BulkUninstallEntry.IdleSampleLimit; i++)
                count = BulkUninstallEntry.NextIdleCount(count, Activity.Idle);
            count = BulkUninstallEntry.NextIdleCount(count, Activity.Working);

            Assert.IsFalse(BulkUninstallEntry.IsStalled(count));
        }

        [TestMethod]
        public void IsStalled_IdleBeyondLimit_IsTrue()
        {
            Assert.IsFalse(BulkUninstallEntry.IsStalled(BulkUninstallEntry.IdleSampleLimit));
            Assert.IsTrue(BulkUninstallEntry.IsStalled(BulkUninstallEntry.IdleSampleLimit + 1));
        }
    }
}
