using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;

namespace BulkCrapUninstallerTests.StoreApps
{
    [TestClass]
    public class StoreAppProtocolTests
    {
        private static readonly PackageFixture Fixture = PackageFixture.Load();

        [TestMethod]
        public void WritePackage_WritesOneLine()
        {
            var package = Fixture.Get("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe");

            var line = StoreAppProtocol.WritePackage(package);

            Assert.IsFalse(line.Contains('\n') || line.Contains('\r'));
        }

        [TestMethod]
        public void Read_RoundTripsEveryFixturePackage()
        {
            var text = string.Join(Environment.NewLine, Fixture.Packages.Select(StoreAppProtocol.WritePackage));

            var output = StoreAppProtocol.Read(text);

            Assert.AreEqual(Fixture.Packages.Count, output.Packages.Count);
            for (var i = 0; i < Fixture.Packages.Count; i++)
            {
                var expected = Fixture.Packages[i];
                var actual = output.Packages[i];
                Assert.AreEqual(expected with { Users = [], DependsOn = [] }, actual with { Users = [], DependsOn = [] });
                CollectionAssert.AreEqual(expected.Users.ToList(), actual.Users.ToList());
                CollectionAssert.AreEqual(expected.DependsOn.ToList(), actual.DependsOn.ToList());
            }
            Assert.AreEqual(0, output.SkippedLines);
        }

        [TestMethod]
        public void Read_KeepsNewlinesQuotesAndUnicodeInValues()
        {
            var package = new PackageRecord
            {
                FullName = "Odd.App_1.0.0.0_x64__abc",
                DisplayName = "Line one\r\nLine \"two\" \\ ü 日本語 \U0001F600",
                PublisherDisplayName = "Tab\there"
            };

            var output = StoreAppProtocol.Read(StoreAppProtocol.WritePackage(package) + "\r\n");

            Assert.AreEqual(1, output.Packages.Count);
            Assert.AreEqual(package.DisplayName, output.Packages[0].DisplayName);
            Assert.AreEqual(package.PublisherDisplayName, output.Packages[0].PublisherDisplayName);
        }

        [TestMethod]
        public void Read_ReturnsErrorObject()
        {
            var text = StoreAppProtocol.WriteError(new ProtocolError("0x80073CFA", "Removal failed", "NonRemovable"));

            var output = StoreAppProtocol.Read(text);

            Assert.AreEqual("0x80073CFA", output.Error.HResult);
            Assert.AreEqual("Removal failed", output.Error.Text);
            Assert.AreEqual("NonRemovable", output.Error.Kind);
            Assert.AreEqual(0, output.Packages.Count);
        }

        [TestMethod]
        public void Read_ReturnsOutcome()
        {
            var text = StoreAppProtocol.WriteOutcome(new RemovalOutcome(RemovalResult.Blocked, unchecked((int)0x80073CFA), "blocked"));

            var output = StoreAppProtocol.Read(text);

            Assert.AreEqual(RemovalResult.Blocked, output.Outcome.Result);
            Assert.AreEqual(unchecked((int)0x80073CFA), output.Outcome.HResult);
            Assert.IsFalse(output.Outcome.IsSuccess);
            Assert.IsFalse(text.Contains("isSuccess", StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        public void Read_ReturnsPlan()
        {
            var package = Fixture.Get("Contoso.Runtime_1.0.0.0_x64__8wekyb3d8bbwe");
            var plan = new RemovalPlan(package.FullName, RemovalScope.AllUsers, BlockReason.HasDependents, package,
                ["Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe"], package.Users);

            var output = StoreAppProtocol.Read(StoreAppProtocol.WritePlan(plan));

            Assert.AreEqual(BlockReason.HasDependents, output.Plan.Reason);
            Assert.AreEqual(RemovalScope.AllUsers, output.Plan.Scope);
            Assert.AreEqual("Contoso.Notes_2.1.0.0_x64__8wekyb3d8bbwe", output.Plan.Dependents.Single());
            Assert.AreEqual(1, output.Plan.AffectedUsers.Count);
            Assert.IsFalse(output.Plan.IsAllowed);
        }

        [TestMethod]
        public void Read_SkipsLinesThatAreNotUnderstood()
        {
            var good = StoreAppProtocol.WritePackage(Fixture.Packages[0]);

            var output = StoreAppProtocol.Read("not json\n" + good + "\n{\"unknown\":1}\n{broken");

            Assert.AreEqual(1, output.Packages.Count);
            Assert.AreEqual(3, output.SkippedLines);
        }

        [TestMethod]
        public void IsProtocolOutput_TellsNewAndOldOutputApart()
        {
            Assert.IsTrue(StoreAppProtocol.IsProtocolOutput("  \r\n{\"package\":{}}"));
            Assert.IsFalse(StoreAppProtocol.IsProtocolOutput("FullName:  abc\r\n"));
            Assert.IsFalse(StoreAppProtocol.IsProtocolOutput(""));
            Assert.IsFalse(StoreAppProtocol.IsProtocolOutput(null));
        }

        [TestMethod]
        public void FormatHResult_WritesEightDigitsForNegativeCodes()
        {
            Assert.AreEqual("0x80073CFA", StoreAppProtocol.FormatHResult(unchecked((int)0x80073CFA)));
            Assert.AreEqual("0x00000005", StoreAppProtocol.FormatHResult(5));
        }
    }
}
