using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Junk.Containers;

namespace BulkCrapUninstallerTests.Junk
{
    [TestClass]
    public class RecycleBatchTests
    {
        private static string Reason(string path, long size, RecycleBatch batch) =>
            RecycleBinGuard.GetRefusalReason(path, size, 20, false, 1000, false, batch);

        [TestMethod]
        public void EachItemFitsAlone_WithoutABatchBothPass()
        {
            Assert.IsNull(Reason(@"C:\a", 600, null));
            Assert.IsNull(Reason(@"C:\b", 600, null));
        }

        [TestMethod]
        public void ItemPushingTheRunTotalOverTheCapacity_IsRefused()
        {
            using var batch = RecycleBatch.Begin();

            Assert.IsNull(Reason(@"C:\a", 600, batch));
            var reason = Reason(@"C:\b", 600, batch);

            StringAssert.Contains(reason, "exceed the capacity");
        }

        [TestMethod]
        public void RefusedItem_IsNotCounted()
        {
            using var batch = RecycleBatch.Begin();
            Assert.IsNull(Reason(@"C:\a", 600, batch));
            Assert.IsNotNull(Reason(@"C:\b", 600, batch));

            Assert.IsNull(Reason(@"C:\c", 400, batch));
            Assert.IsNotNull(Reason(@"C:\d", 1, batch));
        }

        [TestMethod]
        public void EachDriveHasItsOwnTotal()
        {
            using var batch = RecycleBatch.Begin();

            Assert.IsNull(Reason(@"C:\a", 900, batch));
            Assert.IsNull(Reason(@"D:\a", 900, batch));
            Assert.IsNotNull(Reason(@"c:\b", 200, batch));
        }

        [TestMethod]
        public void Batch_AppliesToTheCallingThreadOnly_AndEndsOnDispose()
        {
            Assert.IsNull(RecycleBatch.Current);
            using (RecycleBatch.Begin())
            {
                Assert.IsNotNull(RecycleBatch.Current);
                RecycleBatch other = null;
                Task.Run(() => other = RecycleBatch.Current).Wait();
                Assert.IsNull(other);
            }
            Assert.IsNull(RecycleBatch.Current);
        }

        [TestMethod]
        public void NestedBatch_RestoresTheOuterOne()
        {
            using var outer = RecycleBatch.Begin();
            using (RecycleBatch.Begin())
                Assert.AreNotSame(outer, RecycleBatch.Current);
            Assert.AreSame(outer, RecycleBatch.Current);
        }

        [TestMethod]
        public void EnsureCanRecycle_MissingPathInsideABatch_DoesNothing()
        {
            using var batch = RecycleBatch.Begin();
            RecycleBinGuard.EnsureCanRecycle(@"C:\bcu-does-not-exist-" + System.Guid.NewGuid().ToString("N"));
        }
    }
}
