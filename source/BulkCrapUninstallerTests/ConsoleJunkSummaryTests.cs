using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using BCU_console;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class ConsoleJunkSummaryTests
    {
        private static JunkItemReport Item(string name, string status) => new() { Item = name, Status = status, Confidence = "Good" };

        private static JunkEnvelope Report(params JunkItemReport[] items)
        {
            var report = JsonOutput.Fill(new JunkEnvelope { Mode = "remove" }, "junk", 0, true);
            report.Items = items.ToList();
            return report;
        }

        [TestMethod]
        public void DescribeOffered_ListsWhatTheRunDeletesAndCountsTheKeptItems()
        {
            var lines = JunkExecutor.DescribeOffered([Item("a", null), Item("b", JunkStatus.Protected)], false, out var offered);

            CollectionAssert.AreEqual(
                new[] { "The following junk items will be permanently deleted:", "a", "1 more item(s) are protected and are kept." }, lines);
            Assert.AreEqual(1, offered.Count);
            Assert.AreEqual("The following junk items would be permanently deleted:",
                JunkExecutor.DescribeOffered([Item("a", null)], true, out _)[0]);
        }

        [TestMethod]
        [DataRow(1, false, false, true)]
        [DataRow(1, true, false, false)]
        [DataRow(1, false, true, false)]
        [DataRow(0, false, false, false)]
        public void NeedsConfirmation_OnlyWhenSomethingCanBeDeletedInAnAttendedRealRun(int offered, bool unattended, bool dryRun, bool expected)
        {
            Assert.AreEqual(expected, JunkExecutor.NeedsConfirmation(offered, unattended, dryRun));
        }

        [TestMethod]
        public void DescribeOffered_WhenEveryItemIsProtected_SaysSoAndTheRunStillReportsThem()
        {
            // The caller runs the cleanup for any non-empty list, so the protected items reach the JSON and CSV reports
            var lines = JunkExecutor.DescribeOffered([Item("a", JunkStatus.Protected)], false, out var offered);

            Assert.AreEqual(1, lines.Count);
            StringAssert.Contains(lines[0], "1 item(s) are protected");
            Assert.AreEqual(0, offered.Count);
        }

        [TestMethod]
        public void Offered_LeavesOutTheProtectedItems()
        {
            // The list before the run and the dry run must name what the run deletes, and the run keeps these
            var offered = JunkExecutor.Offered(new[] { Item("a", null), Item("b", JunkStatus.Protected), Item("c", null) });

            CollectionAssert.AreEqual(new[] { "a", "c" }, offered.Select(x => x.Item).ToArray());
        }

        [TestMethod]
        public void Summary_CountsEveryStatus_SoThePartsAddUp()
        {
            var report = Report(Item("a", JunkStatus.Deleted), Item("b", JunkStatus.Failed), Item("c", JunkStatus.Protected),
                Item("d", JunkStatus.Skipped), Item("e", JunkStatus.Skipped));

            var summary = TextReport.Junk(report).Single(x => x.Contains("item(s)"));

            Assert.AreEqual("5 item(s): 1 deleted, 0 would be deleted, 1 failed, 1 protected, 2 already removed, 0 listed.", summary);
            Assert.AreEqual(report.Found, report.Deleted + report.WouldDelete + report.Failed + report.Protected + report.Skipped + report.Listed);
        }

        [TestMethod]
        public void Summary_DryRunAndScan_CountWouldDeleteAndListed()
        {
            var report = Report(Item("a", JunkStatus.WouldDelete), Item("b", JunkStatus.WouldDelete), Item("c", JunkStatus.Protected),
                Item("d", JunkStatus.Found));

            var summary = TextReport.Junk(report).Single(x => x.Contains("item(s)"));

            Assert.AreEqual("4 item(s): 0 deleted, 2 would be deleted, 0 failed, 1 protected, 0 already removed, 1 listed.", summary);
            Assert.AreEqual(report.Found, report.Deleted + report.WouldDelete + report.Failed + report.Protected + report.Skipped + report.Listed);

            using var document = JsonDocument.Parse(JsonOutput.Serialize(report));
            Assert.AreEqual(2, document.RootElement.GetProperty("WouldDelete").GetInt32());
            Assert.AreEqual(1, document.RootElement.GetProperty("Listed").GetInt32());
        }

        [TestMethod]
        public void Json_HasTheSkippedCount()
        {
            var report = Report(Item("a", JunkStatus.Skipped), Item("b", JunkStatus.Protected));

            using var document = JsonDocument.Parse(JsonOutput.Serialize(report));

            Assert.AreEqual(1, document.RootElement.GetProperty("Skipped").GetInt32());
            Assert.AreEqual(1, document.RootElement.GetProperty("Protected").GetInt32());
            Assert.AreEqual(2, document.RootElement.GetProperty("Found").GetInt32());
        }

        [TestMethod]
        public void ExitCode_ProtectedAndSkippedWithNothingDeleted_IsFive_ByTheRuleOfTheHelp()
        {
            // Help: exit 5 when every item that was not already removed is protected
            var report = Report(Item("a", JunkStatus.Protected), Item("b", JunkStatus.Skipped));

            Assert.AreEqual(ExitCodes.NothingRemoved, ExitCodes.ForJunk(report.Deleted, report.Failed, report.Protected));
        }

        [TestMethod]
        public void ExitCode_DryRunWithOnlyProtectedItems_IsFive_LikeTheRealRun()
        {
            var report = Report(Item("a", JunkStatus.Protected), Item("b", JunkStatus.Protected));
            report.DryRun = true;

            Assert.AreEqual(ExitCodes.NothingRemoved, ExitCodes.ForJunkRun(report));
        }

        [TestMethod]
        public void ExitCode_DryRunWithItemsThatWouldBeDeleted_IsSuccess()
        {
            var report = Report(Item("a", JunkStatus.WouldDelete), Item("b", JunkStatus.Protected));
            report.DryRun = true;

            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunkRun(report));
        }

        [TestMethod]
        public void ExitCode_DryRunWithFailedItems_IsTwoOrThree()
        {
            var some = Report(Item("a", JunkStatus.WouldDelete), Item("b", JunkStatus.Failed));
            var all = Report(Item("a", JunkStatus.Protected), Item("b", JunkStatus.Failed));
            some.DryRun = all.DryRun = true;

            Assert.AreEqual(ExitCodes.SomeFailed, ExitCodes.ForJunkRun(some));
            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForJunkRun(all));
        }

        [TestMethod]
        public void ExitCode_DryRunWithNothingFound_IsSuccess()
        {
            var report = Report();
            report.DryRun = true;

            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunkRun(report));
        }

        [TestMethod]
        public void ExitCode_OnlySkipped_IsSuccess()
        {
            var report = Report(Item("a", JunkStatus.Skipped), Item("b", JunkStatus.Skipped));

            Assert.AreEqual(ExitCodes.Success, ExitCodes.ForJunk(report.Deleted, report.Failed, report.Protected));
        }

        [TestMethod]
        public void ExitCode_ProtectedSkippedAndFailed_IsAFailure()
        {
            var report = Report(Item("a", JunkStatus.Protected), Item("b", JunkStatus.Skipped), Item("c", JunkStatus.Failed));

            Assert.AreEqual(ExitCodes.AllFailed, ExitCodes.ForJunk(report.Deleted, report.Failed, report.Protected));
        }

        [TestMethod]
        public void Help_DescribesExitFiveAsEveryItemThatIsNotAlreadyRemoved()
        {
            var help = typeof(Program).GetField("HelpText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                ?.GetRawConstantValue() as string;

            Assert.IsNotNull(help);
            StringAssert.Contains(help, "every one that was not already removed is protected");
            StringAssert.Contains(help, "already removed");
        }
    }
}
