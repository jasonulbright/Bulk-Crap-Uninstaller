using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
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
        public void Native_nsis_command_is_shared_by_the_preview_and_the_run()
        {
            var entry = new ApplicationUninstallerEntry
            {
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = @"""C:\Program Files\Mozilla Thunderbird\uninstall\helper.exe"""
            };
            var info = EngineApplicationSource.Convert(entry, null, false);

            Assert.IsTrue(info.QuietUninstallPossible);
            Assert.AreEqual(entry.UninstallString + " /S", info.QuietUninstallCommand);
            Assert.AreEqual(info.QuietUninstallCommand, entry.QuietUninstallString);
            Assert.AreEqual(UninstallMethod.Quiet, EngineUninstallService.GetMethod(entry.UninstallerKind, false, entry.QuietUninstallPossible, true));
        }

        [TestMethod]
        [DataRow(UninstallerType.Nsis, "uninstall.exe", "")]
        [DataRow(UninstallerType.Nsis, @"C:\App\uninstall.exe /custom", "")]
        [DataRow(UninstallerType.Nsis, @"C:\App\uninstall.exe", @"C:\App\vendor.exe /quiet")]
        [DataRow(UninstallerType.Unknown, @"C:\App\uninstall.exe", "")]
        public void Conversion_keeps_vendor_commands_and_does_not_guess_switches(UninstallerType kind, string command, string quiet)
        {
            var entry = new ApplicationUninstallerEntry { UninstallerKind = kind, UninstallString = command, QuietUninstallString = quiet };
            var info = EngineApplicationSource.Convert(entry, null, false);
            Assert.AreEqual(quiet, info.QuietUninstallCommand);
            Assert.AreEqual(quiet.Length > 0, info.QuietUninstallPossible);
        }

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

        // ---- Refusals. The session holds entries that the tests make. No uninstaller and no deletion starts. ----

        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-uninstall", Guid.NewGuid().ToString("N"));

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
        }

        private static ApplicationUninstallerEntry Entry(string name, bool isProtected = false, bool isValid = true)
        {
            return new ApplicationUninstallerEntry
            {
                DisplayName = name, IsProtected = isProtected, IsValid = isValid,
                UninstallString = @"C:\bcu-fixture-that-does-not-exist\" + name + @"\uninstall.exe"
            };
        }

        private static EngineUninstallService Service(EngineSession session, bool elevated, List<BulkUninstallTask> started)
        {
            return new EngineUninstallService(session, () => elevated, started.Add);
        }

        private static EngineSession Session(params ApplicationUninstallerEntry[] entries)
        {
            var session = new EngineSession();
            session.SetScan(entries.Select((_, i) => "scan-" + i).ToList(), entries, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            return session;
        }

        private static ApplicationInfo Info(string id, string name) => new() { Id = id, Name = name };

        private static UninstallRunResult RunPlan(EngineUninstallService service, params ApplicationInfo[] applications)
        {
            var run = service.RunAsync(new UninstallPlan(
                applications.Select(x => new UninstallPlanItem { Application = x, Method = UninstallMethod.Loud, State = PlanState.WillRun }).ToList(),
                false), null, CancellationToken.None);
            Assert.IsTrue(run.Wait(TimeSpan.FromSeconds(30)), "the run did not end");
            return run.Result;
        }

        [TestMethod]
        public void Run_refuses_without_administrator_rights_and_starts_nothing()
        {
            var started = new List<BulkUninstallTask>();
            var service = Service(Session(Entry("Git")), false, started);

            Assert.AreEqual(Strings.Uninstall_NeedsAdministrator, service.GetUnavailableReason());
            var error = Assert.ThrowsExactly<InvalidOperationException>(() =>
                service.RunAsync(new UninstallPlan(new[]
                {
                    new UninstallPlanItem { Application = Info("scan-0", "Git"), Method = UninstallMethod.Loud, State = PlanState.WillRun }
                }, false), null, CancellationToken.None));

            Assert.AreEqual(Strings.Uninstall_NeedsAdministrator, error.Message);
            Assert.AreEqual(0, started.Count);
        }

        [TestMethod]
        public void Run_does_not_start_a_protected_entry_that_a_plan_marks_as_runnable()
        {
            var started = new List<BulkUninstallTask>();
            var service = Service(Session(Entry("Edge", isProtected: true)), true, started);

            var plan = service.CreatePlan(new[] { Info("scan-0", "Edge") }, false);
            Assert.AreEqual(PlanState.Protected, plan.Items.Single().State);
            Assert.AreEqual(Strings.Reason_Protected, plan.Items.Single().Reason);

            var result = RunPlan(service, Info("scan-0", "Edge"));

            var item = result.Items.Single();
            Assert.AreEqual(UninstallOutcome.Protected, item.Outcome);
            Assert.AreEqual(Strings.Reason_Protected, item.Message);
            Assert.AreEqual("scan-0", item.Id);
            Assert.AreEqual(0, started.Count);
        }

        [TestMethod]
        public void Run_does_not_start_an_entry_with_an_invalid_uninstaller()
        {
            var started = new List<BulkUninstallTask>();
            var service = Service(Session(Entry("Broken", isValid: false)), true, started);

            var result = RunPlan(service, Info("scan-0", "Broken"));

            Assert.AreEqual(UninstallOutcome.Invalid, result.Items.Single().Outcome);
            Assert.AreEqual(Strings.Reason_Invalid, result.Items.Single().Message);
            Assert.AreEqual(0, started.Count);
        }

        [TestMethod]
        public void Run_skips_an_entry_of_a_foreign_scan()
        {
            var started = new List<BulkUninstallTask>();
            var service = Service(Session(Entry("Edge", isProtected: true)), true, started);

            var result = RunPlan(service, Info("other-scan-0", "Git"), Info("scan-0", "Edge"), Info(string.Empty, "No id"));

            CollectionAssert.AreEquivalent(new[] { "other-scan-0", "scan-0", string.Empty }, result.Items.Select(x => x.Id).ToArray());
            var foreign = result.Items.Single(x => x.Id == "other-scan-0");
            Assert.AreEqual(UninstallOutcome.Skipped, foreign.Outcome);
            Assert.AreEqual(Strings.Reason_NotInList, foreign.Message);
            Assert.AreEqual(UninstallOutcome.Skipped, result.Items.Single(x => x.Name == "No id").Outcome);
            Assert.AreEqual(UninstallOutcome.Protected, result.Items.Single(x => x.Id == "scan-0").Outcome);
            Assert.AreEqual(0, started.Count);
        }

        [TestMethod]
        public void An_entry_of_the_scan_before_is_skipped_after_a_new_scan()
        {
            var started = new List<BulkUninstallTask>();
            var session = Session(Entry("Git"));
            var service = Service(session, true, started);
            session.SetScan(new[] { "next-0" }, new[] { Entry("Edge", isProtected: true) }, Array.Empty<UninstallTools.Factory.FactoryFailure>());

            var result = RunPlan(service, Info("scan-0", "Git"));

            Assert.AreEqual(UninstallOutcome.Skipped, result.Items.Single().Outcome);
            Assert.AreEqual(0, started.Count);
        }

        /// <summary>A folder of the test below the temporary folder, as a leftover item. The test checks that it stays.</summary>
        private static EngineUninstallService.EngineLeftoverItem Junk(string name, LeftoverConfidence confidence, bool isProtected = false)
        {
            var folder = Directory.CreateDirectory(Path.Combine(FixtureRoot, name));
            return new EngineUninstallService.EngineLeftoverItem(new FileSystemJunk(folder, Entry("Git"), null))
            {
                Path = folder.FullName, Application = "Git", Kind = "Folder", Confidence = confidence, IsProtected = isProtected,
                ProtectedReason = isProtected ? "shared folder" : string.Empty
            };
        }

        private static EngineUninstallService.EngineLeftoverScan Scan(params LeftoverItem[] items)
        {
            return new EngineUninstallService.EngineLeftoverScan(items, Array.Empty<string>(), Array.Empty<ApplicationUninstallerEntry>());
        }

        private static LeftoverRemovalResult Remove(EngineUninstallService service, LeftoverScanResult scan, params LeftoverItem[] selected)
        {
            var removal = service.RemoveLeftoversAsync(scan, selected, CancellationToken.None);
            Assert.IsTrue(removal.Wait(TimeSpan.FromSeconds(30)), "the removal did not end");
            return removal.Result;
        }

        [TestMethod]
        public void Removal_refuses_without_administrator_rights()
        {
            var service = Service(new EngineSession(), false, new List<BulkUninstallTask>());
            var item = Junk("not-elevated", LeftoverConfidence.VeryGood);

            Assert.ThrowsExactly<InvalidOperationException>(() =>
                service.RemoveLeftoversAsync(Scan(item), new LeftoverItem[] { item }, CancellationToken.None));

            Assert.IsTrue(Directory.Exists(item.Path));
        }

        [TestMethod]
        public void Removal_refuses_a_scan_that_is_not_a_scan_of_the_service()
        {
            var service = Service(new EngineSession(), true, new List<BulkUninstallTask>());
            var item = Junk("foreign-scan-type", LeftoverConfidence.VeryGood);

            Assert.ThrowsExactly<ArgumentException>(() =>
                service.RemoveLeftoversAsync(new LeftoverScanResult(new LeftoverItem[] { item }), new LeftoverItem[] { item }, CancellationToken.None));

            Assert.IsTrue(Directory.Exists(item.Path));
        }

        [TestMethod]
        public void Removal_keeps_a_protected_item()
        {
            var service = Service(new EngineSession(), true, new List<BulkUninstallTask>());
            var item = Junk("protected", LeftoverConfidence.VeryGood, isProtected: true);

            var result = Remove(service, Scan(item), item);

            Assert.AreEqual(LeftoverOutcome.Protected, result.Items.Single().Outcome);
            Assert.AreEqual("shared folder", result.Items.Single().Message);
            Assert.IsNull(result.BackupDirectory);
            Assert.IsTrue(Directory.Exists(item.Path));
        }

        [TestMethod]
        public void Removal_keeps_an_item_of_a_foreign_scan()
        {
            var service = Service(new EngineSession(), true, new List<BulkUninstallTask>());
            var own = Junk("own", LeftoverConfidence.VeryGood, isProtected: true);
            var foreign = Junk("foreign", LeftoverConfidence.VeryGood);
            var plain = new LeftoverItem { Path = Path.Combine(FixtureRoot, "plain"), Confidence = LeftoverConfidence.VeryGood };

            var result = Remove(service, Scan(own), foreign, plain);

            Assert.AreEqual(2, result.Items.Count);
            Assert.IsTrue(result.Items.All(x => x.Outcome == LeftoverOutcome.Protected));
            Assert.IsTrue(Directory.Exists(foreign.Path));
        }

        [TestMethod]
        public void Removal_keeps_an_item_below_the_floor_of_Questionable()
        {
            var service = Service(new EngineSession(), true, new List<BulkUninstallTask>());
            var bad = Junk("bad", LeftoverConfidence.Bad);
            var unknown = Junk("unknown", LeftoverConfidence.Unknown);
            // The item says Very good, and the engine item behind it has no confidence record: the lower level counts.
            var mismatch = Junk("mismatch", LeftoverConfidence.VeryGood);

            var result = Remove(service, Scan(bad, unknown, mismatch), bad, unknown, mismatch);

            Assert.AreEqual(3, result.Items.Count);
            Assert.IsTrue(result.Items.All(x => x.Outcome == LeftoverOutcome.Protected));
            Assert.IsTrue(result.Items.All(x => x.Message == Strings.Leftovers_TooUncertain));
            Assert.IsTrue(Directory.Exists(bad.Path) && Directory.Exists(unknown.Path) && Directory.Exists(mismatch.Path));
        }

        [TestMethod]
        public void The_engine_never_deletes_below_Questionable()
        {
            Assert.AreEqual(LeftoverItem.RemovalFloor, EngineUninstallService.ToConfidence(EngineUninstallService.MinimumRemovalLevel));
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
