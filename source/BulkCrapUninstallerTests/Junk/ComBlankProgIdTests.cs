using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Junk.Finders.Registry;

namespace BulkCrapUninstallerTests.Junk
{
    /// <summary>
    /// A blank ProgID or AppID must never give a junk item. Opening a key with a blank name gives its parent, and deleting that
    /// would remove an unrelated key. The registry is never opened: the values are set by hand or read through the fake reader.
    /// </summary>
    [TestClass]
    public class ComBlankProgIdTests
    {
        private const string Guid = "{11111111-2222-3333-4444-555555555555}";
        private const string Ours = "{AAAAAAAA-0000-4000-8000-000000000001}";

        [TestInitialize]
        public void ResetSnapshot() => ComAppIdScanner.InvalidateSnapshot();

        [TestCleanup]
        public void ResetSnapshotAfter() => ComAppIdScanner.InvalidateSnapshot();

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        [DataRow("\\")]
        [DataRow(" \\ ")]
        public void ComScanner_BlankProgId_IsMissing(string value)
        {
            var entry = new ComScanner.ComEntry(Guid, FakeReader.Hklm64) { ProgId = value, VersionIndependentProgId = value };

            Assert.IsNull(entry.ProgId);
            Assert.IsNull(entry.VersionIndependentProgId);
        }

        [TestMethod]
        public void ComScanner_RealProgId_IsKept()
        {
            var entry = new ComScanner.ComEntry(Guid, FakeReader.Hklm64)
            {
                ProgId = "Contoso.Document.1",
                VersionIndependentProgId = "Contoso.Document"
            };

            Assert.AreEqual("Contoso.Document.1", entry.ProgId);
            Assert.AreEqual("Contoso.Document", entry.VersionIndependentProgId);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow(" ")]
        [DataRow("\\")]
        public void ComAppIdScanner_BlankAppIdName_IsNotOfferedAndIsKept(string blank)
        {
            var reader = new FakeReader().WithAppId(blank).WithAppId(Ours);

            ComAppIdScanner.ReadRegistry(reader, out var offered, out _);
            var reason = ComAppIdScanner.GetReasonToKeep(FakeReader.Hklm64 + @"\AppID\" + blank, @"C:\Example", () => reader, _ => false, _ => null);

            CollectionAssert.AreEqual(new[] { Ours }, offered.Select(x => x.Name).ToArray());
            Assert.IsNotNull(reason);
        }

        [TestMethod]
        public void ComAppIdScanner_ClassWithBlankAppId_DoesNotLinkAnAppIdKey()
        {
            var reader = new FakeReader().WithAppId(Ours).WithAppId(" ")
                .WithClass("{AAAAAAAA-0000-4000-8000-0000000000A1}", " ", @"C:\Example\a.dll");

            ComAppIdScanner.ReadRegistry(reader, out var offered, out _);
            var reason = ComAppIdScanner.GetReasonToKeep(FakeReader.Hklm64 + @"\AppID\ ", @"C:\Example", () => reader, _ => false, _ => null);

            CollectionAssert.AreEqual(new[] { Ours }, offered.Select(x => x.Name).ToArray());
            Assert.IsNotNull(reason);
        }
    }
}
