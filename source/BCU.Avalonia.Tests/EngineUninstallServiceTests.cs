using System;
using System.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The mapping between the engine types and the models of the window. No test here starts an uninstall,
    ///     a leftover scan or a removal of the real service.
    /// </summary>
    [TestClass]
    public class EngineUninstallServiceTests
    {
        [TestMethod]
        public void Method_is_quiet_only_with_the_quiet_choice_and_a_quiet_uninstaller()
        {
            Assert.AreEqual(UninstallMethod.Loud, EngineUninstallService.GetMethod(UninstallerType.Nsis, false, true, false));
            Assert.AreEqual(UninstallMethod.Quiet, EngineUninstallService.GetMethod(UninstallerType.Nsis, false, true, true));
            Assert.AreEqual(UninstallMethod.Loud, EngineUninstallService.GetMethod(UninstallerType.Nsis, false, false, true));
            Assert.AreEqual(UninstallMethod.Quiet, EngineUninstallService.GetMethod(UninstallerType.Msiexec, false, true, true));
        }

        [TestMethod]
        public void Method_names_Store_winget_and_folder_delete_whatever_the_quiet_choice_is()
        {
            foreach (var preferQuiet in new[] { false, true })
            {
                Assert.AreEqual(UninstallMethod.Store, EngineUninstallService.GetMethod(UninstallerType.StoreApp, false, true, preferQuiet));
                Assert.AreEqual(UninstallMethod.Winget, EngineUninstallService.GetMethod(UninstallerType.Winget, false, true, preferQuiet));
                Assert.AreEqual(UninstallMethod.FolderDelete,
                    EngineUninstallService.GetMethod(UninstallerType.SimpleDelete, false, true, preferQuiet));
            }
        }

        [TestMethod]
        public void A_portable_package_of_winget_is_removed_by_winget_before_its_folder()
        {
            Assert.AreEqual(UninstallMethod.Winget, EngineUninstallService.GetMethod(UninstallerType.SimpleDelete, true, false, false));
            Assert.AreEqual(UninstallMethod.Winget, EngineUninstallService.GetMethod(UninstallerType.Nsis, true, true, true));
        }

        [TestMethod]
        public void Only_a_waiting_status_of_the_engine_is_a_state_that_runs()
        {
            foreach (var status in Enum.GetValues<UninstallStatus>())
            {
                var state = EngineUninstallService.ToPlanState(status);
                Assert.AreEqual(status == UninstallStatus.Waiting, state == PlanState.WillRun, status.ToString());
            }

            Assert.AreEqual(PlanState.Protected, EngineUninstallService.ToPlanState(UninstallStatus.Protected));
            Assert.AreEqual(PlanState.Invalid, EngineUninstallService.ToPlanState(UninstallStatus.Invalid));
            Assert.AreEqual(PlanState.Skipped, EngineUninstallService.ToPlanState(UninstallStatus.Skipped));
        }

        [TestMethod]
        public void Outcome_follows_the_status_of_the_engine()
        {
            Assert.AreEqual(UninstallOutcome.Completed, EngineUninstallService.ToOutcome(UninstallStatus.Completed));
            Assert.AreEqual(UninstallOutcome.Failed, EngineUninstallService.ToOutcome(UninstallStatus.Failed));
            Assert.AreEqual(UninstallOutcome.Skipped, EngineUninstallService.ToOutcome(UninstallStatus.Skipped));
            Assert.AreEqual(UninstallOutcome.Protected, EngineUninstallService.ToOutcome(UninstallStatus.Protected));
            Assert.AreEqual(UninstallOutcome.Invalid, EngineUninstallService.ToOutcome(UninstallStatus.Invalid));
            Assert.AreEqual(UninstallOutcome.Running, EngineUninstallService.ToOutcome(UninstallStatus.Uninstalling));
            Assert.AreEqual(UninstallOutcome.Waiting, EngineUninstallService.ToOutcome(UninstallStatus.Waiting));
            Assert.AreEqual(UninstallOutcome.Waiting, EngineUninstallService.ToOutcome(UninstallStatus.Paused));
        }

        [TestMethod]
        public void Confidence_keeps_the_order_of_the_engine_levels()
        {
            var levels = Enum.GetValues<ConfidenceLevel>().OrderBy(x => (int)x).ToList();
            var mapped = levels.Select(EngineUninstallService.ToConfidence).ToList();

            CollectionAssert.AreEqual(
                new[]
                {
                    LeftoverConfidence.Unknown, LeftoverConfidence.Bad, LeftoverConfidence.Questionable,
                    LeftoverConfidence.Good, LeftoverConfidence.VeryGood
                },
                mapped);
            Assert.AreEqual(LeftoverConfidence.Questionable, EngineUninstallService.ToConfidence(ConfidenceLevel.Questionable));
        }

        [TestMethod]
        public void Only_a_deleted_status_of_the_engine_counts_as_deleted()
        {
            Assert.AreEqual(LeftoverOutcome.Deleted, EngineUninstallService.ToLeftoverOutcome("Deleted"));
            Assert.AreEqual(LeftoverOutcome.Protected, EngineUninstallService.ToLeftoverOutcome("Protected"));
            Assert.AreEqual(LeftoverOutcome.AlreadyRemoved, EngineUninstallService.ToLeftoverOutcome("Skipped"));
            Assert.AreEqual(LeftoverOutcome.Failed, EngineUninstallService.ToLeftoverOutcome("Failed"));
            Assert.AreEqual(LeftoverOutcome.Failed, EngineUninstallService.ToLeftoverOutcome("Found"));
            Assert.AreEqual(LeftoverOutcome.Failed, EngineUninstallService.ToLeftoverOutcome("WouldDelete"));
        }

        [TestMethod]
        public void An_application_of_an_earlier_scan_is_skipped_in_the_plan()
        {
            var service = new EngineUninstallService(new EngineSession());

            var plan = service.CreatePlan(new[] { TestData.App("Git") }, true);

            var item = plan.Items.Single();
            Assert.AreEqual(PlanState.Skipped, item.State);
            Assert.AreEqual(Strings.Reason_NotInList, item.Reason);
            Assert.IsTrue(plan.PreferQuiet);
        }

        [TestMethod]
        public void The_session_finds_an_application_only_by_the_key_of_its_last_scan()
        {
            var session = new EngineSession();
            var first = new ApplicationUninstallerEntry { DisplayName = "Git" };
            session.SetScan(new[] { "scan1-0" }, new[] { first }, Array.Empty<UninstallTools.Factory.FactoryFailure>());

            Assert.IsTrue(session.TryGet("scan1-0", out var found));
            Assert.AreSame(first, found);
            Assert.AreEqual(1, session.Installed.Count);

            var second = new ApplicationUninstallerEntry { DisplayName = "Git" };
            session.SetScan(new[] { "scan2-0" }, new[] { second }, Array.Empty<UninstallTools.Factory.FactoryFailure>());

            Assert.IsFalse(session.TryGet("scan1-0", out _));
            Assert.IsFalse(session.TryGet(string.Empty, out _));
            Assert.IsTrue(session.TryGet("scan2-0", out found));
            Assert.AreSame(second, found);
        }

        [TestMethod]
        public void The_backup_folder_is_below_the_local_application_data_of_the_user()
        {
            var folder = EngineUninstallService.BackupDirectory(new DateTime(2026, 12, 25, 13, 5, 9));

            StringAssert.StartsWith(folder, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            StringAssert.EndsWith(folder, @"BCU\leftover-backup\20261225-130509");
        }
    }
}
