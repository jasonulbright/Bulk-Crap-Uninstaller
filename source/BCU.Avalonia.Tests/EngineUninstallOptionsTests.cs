using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using StoreApps;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The options of a run in the engine service. The session holds entries that the tests make, with
    ///     uninstall commands of files that do not exist. The restore points, the commands and the process list
    ///     are replaced. A task is started in two ways only: as a simulation of the engine, which starts no
    ///     process, or with the switch that makes the engine skip every waiting entry.
    /// </summary>
    [TestClass]
    public class EngineUninstallOptionsTests
    {
        [TestMethod]
        public void Standalone_restore_checks_rights_and_ends_only_a_started_point()
        {
            var rig = new Rig(Entry("A")) { Elevated = false };
            var dialog = new BCU.AvaloniaUI.ViewModels.ToolDialogViewModel(null, null);
            dialog.OpenRestorePoint(rig.Service);
            Assert.IsFalse(dialog.CanStartAction);
            dialog.Cancel();
            rig.Elevated = true;
            dialog.OpenRestorePoint(rig.Service);
            Assert.AreEqual(0, rig.Log.Count);
            dialog.StartActionAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Strings.Note_RestorePointCreated, dialog.ActionStatus);
            CollectionAssert.AreEqual(new[] { "restore:available?", "restore:begin", "restore:end:42" }, rig.Log);
            rig.Log.Clear();
            rig.RestorePoints.BeginSucceeds = false;
            Assert.AreEqual(Strings.Note_RestorePointFailed, rig.Service.CreateRestorePointAsync().GetAwaiter().GetResult());
            CollectionAssert.AreEqual(new[] { "restore:available?", "restore:begin" }, rig.Log);
        }

        [TestMethod]
        public void Saved_preferences_reach_the_simulated_task()
        {
            var rig = new Rig(Entry("A"), Entry("B"));
            rig.Run(new UninstallOptions
            {
                Simulate = true,
                Preferences = new UninstallPreferences
                {
                    Concurrent = true, Maximum = 4, OneLoud = false, RetryQuiet = false, StopStuck = false
                }
            });
            var task = rig.Started.Single();
            Assert.AreEqual(4, task.ConcurrentUninstallerCount);
            Assert.IsFalse(task.OneLoudLimit);
            Assert.IsFalse(task.Configuration.IgnoreProtection);
            Assert.IsFalse(task.Configuration.AutoKillStuckQuiet);
            Assert.IsFalse(task.Configuration.RetryFailedQuiet);
        }

        [TestMethod]
        public void Queue_commands_change_only_waiting_entries_of_their_task()
        {
            BulkUninstallEntry Item(string name) => new(Entry(name), false, UninstallStatus.Waiting);
            var entries = new[] { Item("A"), Item("B"), Item("C") };
            var task = UninstallManager.CreateBulkUninstallTask(entries.ToList(),
                new BulkUninstallConfiguration(false, false, true, true, true));
            Assert.IsFalse(task.TrySkipQueued(Item("Other")));
            Assert.IsTrue(task.TrySkipQueued(entries[1]));
            Assert.IsFalse(task.TryRunNext(entries[1]));
            Assert.IsTrue(task.TryRunNext(entries[2]));
            using var done = new ManualResetEventSlim();
            var first = UninstallStatus.Waiting;
            task.OnStatusChanged += (_, _) =>
            {
                if (first == UninstallStatus.Waiting) first = entries[2].CurrentStatus;
                if (task.Finished) done.Set();
            };
            task.Start();
            Assert.IsTrue(done.Wait(TimeSpan.FromSeconds(30)));
            Assert.AreNotEqual(UninstallStatus.Waiting, first);
            Assert.AreEqual(UninstallStatus.Skipped, entries[1].CurrentStatus);
            Assert.AreEqual(UninstallStatus.Completed, entries[0].CurrentStatus);
            Assert.AreEqual(UninstallStatus.Completed, entries[2].CurrentStatus);
            Assert.IsFalse(task.TrySkipQueued(entries[2]));
        }

        private const string Me = "S-1-5-21-1000";
        private const string Other = "S-1-5-21-2000";

        private static int _simulationDelay;

        [ClassInitialize]
        public static void NoSimulationDelay(TestContext context)
        {
            _simulationDelay = UninstallToolsGlobalConfig.SimulationDelay;
            UninstallToolsGlobalConfig.SimulationDelay = 0;
        }

        [ClassCleanup]
        public static void RestoreSimulationDelay()
        {
            UninstallToolsGlobalConfig.SimulationDelay = _simulationDelay;
        }

        private sealed class FakeRestorePoints : IRestorePoints
        {
            private readonly List<string> _log;

            public FakeRestorePoints(List<string> log)
            {
                _log = log;
            }

            public bool Available { get; set; } = true;
            public bool BeginSucceeds { get; set; } = true;
            public Exception? Throws { get; set; }
            public string? Description { get; private set; }

            public bool IsAvailable()
            {
                _log.Add("restore:available?");
                if (Throws != null) throw Throws;
                return Available;
            }

            public bool TryBegin(string description, out long id)
            {
                _log.Add("restore:begin");
                Description = description;
                id = 42;
                return BeginSucceeds;
            }

            public void End(long id)
            {
                _log.Add("restore:end:" + id);
            }
        }

        /// <summary>A service with every seam replaced. The log gets one line for each call, in the order of the calls.</summary>
        private sealed class Rig
        {
            public List<string> Log { get; } = new();
            public List<BulkUninstallTask> Started { get; } = new();
            public FakeRestorePoints RestorePoints { get; }
            public Dictionary<string, string> CommandErrors { get; } = new();
            public List<ProcessSnapshot> Processes { get; } = new();
            public bool Elevated { get; set; } = true;
            public Action<string>? OnCommand { get; set; }
            public EngineSession Session { get; }
            public EngineUninstallService Service { get; }

            public Rig(params ApplicationUninstallerEntry[] entries)
            {
                RestorePoints = new FakeRestorePoints(Log);
                Session = new EngineSession();
                Session.SetScan(entries.Select((_, i) => "scan-" + i).ToList(), entries, Array.Empty<UninstallTools.Factory.FactoryFailure>());
                Service = new EngineUninstallService(Session, () => Elevated, StartTask, new EngineSeams
                {
                    RestorePoints = RestorePoints,
                    RunCommand = (command, _) =>
                    {
                        Log.Add("command:" + command);
                        OnCommand?.Invoke(command);
                        return CommandErrors.TryGetValue(command, out var error) ? error : null;
                    },
                    ListProcesses = () =>
                    {
                        Log.Add("processes");
                        return Processes;
                    },
                    CurrentUserSid = () => Me
                });
            }

            private void StartTask(BulkUninstallTask task)
            {
                Log.Add(task.Configuration.Simulate ? "task:simulate" : "task:real");
                Started.Add(task);
                // A task that is not a simulation is told to start nothing: the engine skips each waiting entry.
                if (!task.Configuration.Simulate) task.StopStarting = true;
                task.Start();
            }

            public ApplicationInfo[] Infos => Session.Installed.Select((x, i) => new ApplicationInfo { Id = "scan-" + i, Name = x.DisplayName }).ToArray();

            public UninstallRunResult Run(UninstallOptions options, CancellationToken cancellationToken = default)
            {
                var plan = Service.CreatePlan(Infos, options);
                var run = Service.RunAsync(plan, null, cancellationToken);
                Assert.IsTrue(run.Wait(TimeSpan.FromSeconds(60)), "the run did not end");
                return run.Result;
            }
        }

        private static ApplicationUninstallerEntry Entry(string name, bool isProtected = false)
        {
            return new ApplicationUninstallerEntry
            {
                DisplayName = name, IsProtected = isProtected, IsValid = true,
                UninstallString = @"C:\bcu-fixture-that-does-not-exist\" + name + @"\uninstall.exe"
            };
        }

        private static ApplicationUninstallerEntry StoreEntry(string name, bool provisioned = false, string[]? dependsOn = null,
            params string[] userSids)
        {
            var fullName = "Example." + name + "_1.0.0.0_x64__abcdefgh";
            return new ApplicationUninstallerEntry
            {
                DisplayName = name, IsValid = true, UninstallerKind = UninstallerType.StoreApp, Comment = fullName,
                UninstallString = "\"C:\\bcu-fixture-that-does-not-exist\\StoreAppHelper.exe\" remove --full-name \"" + fullName + "\" --scope user",
                StorePackage = new PackageRecord
                {
                    FullName = fullName, Name = "Example." + name, IsProvisioned = provisioned,
                    DependsOn = dependsOn ?? Array.Empty<string>(),
                    Users = userSids.Select(x => new PackageUser(x, "Installed")).ToList()
                }
            };
        }

        // ---- Simulation ----

        [TestMethod]
        public void A_simulation_runs_without_administrator_rights_as_the_simulation_of_the_engine()
        {
            var rig = new Rig(Entry("Git"), Entry("Edge", isProtected: true)) { Elevated = false };

            var result = rig.Run(new UninstallOptions { Simulate = true });

            Assert.IsTrue(result.Simulated);
            Assert.IsFalse(result.Cancelled);
            Assert.IsTrue(rig.Started.Single().Configuration.Simulate);
            Assert.IsFalse(rig.Started.Single().Configuration.IgnoreProtection);
            Assert.AreEqual(UninstallOutcome.Completed, result.Items.Single(x => x.Name == "Git").Outcome);
            Assert.AreEqual(UninstallOutcome.Protected, result.Items.Single(x => x.Name == "Edge").Outcome);
            CollectionAssert.Contains(result.Notes.ToList(), Strings.Note_Simulated);
        }

        [TestMethod]
        public void A_real_run_is_no_simulation_of_the_engine()
        {
            var rig = new Rig(Entry("Git"));

            var result = rig.Run(new UninstallOptions());

            Assert.IsFalse(result.Simulated);
            Assert.IsFalse(rig.Started.Single().Configuration.Simulate);
            Assert.AreEqual(0, result.Notes.Count);
            CollectionAssert.AreEqual(new[] { "task:real" }, rig.Log);
        }

        [TestMethod]
        public void A_simulation_makes_no_restore_point_and_starts_no_command_and_says_what_a_real_run_does()
        {
            var rig = new Rig(Entry("Git"));

            var result = rig.Run(new UninstallOptions
            {
                Simulate = true, CreateRestorePoint = true, PreCommands = new[] { "before.exe /x" }, PostCommands = new[] { "after.exe" }
            });

            CollectionAssert.AreEqual(new[] { "task:simulate" }, rig.Log);
            CollectionAssert.AreEqual(new[]
            {
                Strings.Note_Simulated,
                Strings.Note_RestorePointSimulated,
                string.Format(Strings.Note_CommandSimulated, "before.exe /x"),
                string.Format(Strings.Note_CommandSimulated, "after.exe")
            }, result.Notes.ToList());
        }

        [TestMethod]
        public void A_simulation_with_nothing_to_run_starts_no_task()
        {
            var rig = new Rig(Entry("Edge", isProtected: true)) { Elevated = false };

            var result = rig.Run(new UninstallOptions { Simulate = true, CreateRestorePoint = true });

            Assert.AreEqual(0, rig.Log.Count);
            Assert.IsTrue(result.Simulated);
            Assert.AreEqual(UninstallOutcome.Protected, result.Items.Single().Outcome);
        }

        [TestMethod]
        public void A_real_run_without_administrator_rights_is_refused_also_with_options()
        {
            var rig = new Rig(Entry("Git")) { Elevated = false };
            var plan = rig.Service.CreatePlan(rig.Infos, new UninstallOptions { CreateRestorePoint = true, PreCommands = new[] { "before.exe" } });

            Assert.ThrowsExactly<InvalidOperationException>(() => rig.Service.RunAsync(plan, null, CancellationToken.None));

            Assert.AreEqual(0, rig.Log.Count);
        }

        [TestMethod]
        public void Leftovers_of_a_simulation_are_a_preview_and_their_removal_is_refused()
        {
            var rig = new Rig(Entry("Edge", isProtected: true));
            var result = rig.Run(new UninstallOptions { Simulate = true });

            var scan = rig.Service.FindLeftoversAsync(result, null, CancellationToken.None);
            Assert.IsTrue(scan.Wait(TimeSpan.FromSeconds(60)));

            // Nothing completed, so no application is scanned
            Assert.IsTrue(scan.Result.IsPreview);
            Assert.AreEqual(0, scan.Result.Items.Count);

            var preview = new EngineUninstallService.EngineLeftoverScan(Array.Empty<LeftoverItem>(), Array.Empty<string>(),
                Array.Empty<ApplicationUninstallerEntry>()) { IsPreview = true };
            var error = Assert.ThrowsExactly<InvalidOperationException>(() =>
                rig.Service.RemoveLeftoversAsync(preview, Array.Empty<LeftoverItem>(), CancellationToken.None));
            Assert.AreEqual(Strings.Leftovers_PreviewOnly, error.Message);
        }

        // ---- Restore point ----

        [TestMethod]
        public void The_restore_point_is_made_before_the_task_and_completed_after_it()
        {
            var rig = new Rig(Entry("Git"), Entry("Paint"));

            var result = rig.Run(new UninstallOptions { CreateRestorePoint = true });

            CollectionAssert.AreEqual(new[] { "restore:available?", "restore:begin", "task:real", "restore:end:42" }, rig.Log);
            Assert.AreEqual(string.Format(Strings.RestorePoint_Description, 2), rig.RestorePoints.Description);
            CollectionAssert.Contains(result.Notes.ToList(), Strings.Note_RestorePointCreated);
        }

        [TestMethod]
        public void No_restore_point_is_made_when_it_was_not_asked_for()
        {
            var rig = new Rig(Entry("Git"));

            rig.Run(new UninstallOptions());

            Assert.IsFalse(rig.Log.Any(x => x.StartsWith("restore:", StringComparison.Ordinal)));
        }

        [TestMethod]
        public void Nothing_starts_when_system_restore_is_not_available()
        {
            var rig = new Rig(Entry("Git"), Entry("Edge", isProtected: true));
            rig.RestorePoints.Available = false;

            var result = rig.Run(new UninstallOptions { CreateRestorePoint = true, PreCommands = new[] { "before.exe" }, PostCommands = new[] { "after.exe" } });

            CollectionAssert.AreEqual(new[] { "restore:available?" }, rig.Log);
            Assert.AreEqual(0, rig.Started.Count);
            var git = result.Items.Single(x => x.Name == "Git");
            Assert.AreEqual(UninstallOutcome.Skipped, git.Outcome);
            Assert.AreEqual(Strings.Reason_NoRestorePoint, git.Message);
            Assert.AreEqual(UninstallOutcome.Protected, result.Items.Single(x => x.Name == "Edge").Outcome);
            CollectionAssert.AreEqual(new[] { Strings.Note_RestorePointNotAvailable }, result.Notes.ToList());
        }

        [TestMethod]
        public void Nothing_starts_when_Windows_refuses_the_restore_point()
        {
            var rig = new Rig(Entry("Git"));
            rig.RestorePoints.BeginSucceeds = false;

            var result = rig.Run(new UninstallOptions { CreateRestorePoint = true, PreCommands = new[] { "before.exe" } });

            CollectionAssert.AreEqual(new[] { "restore:available?", "restore:begin" }, rig.Log);
            Assert.AreEqual(0, rig.Started.Count);
            Assert.AreEqual(Strings.Reason_NoRestorePoint, result.Items.Single().Message);
            CollectionAssert.AreEqual(new[] { Strings.Note_RestorePointFailed }, result.Notes.ToList());
        }

        [TestMethod]
        public void Nothing_starts_when_the_restore_point_code_throws()
        {
            var rig = new Rig(Entry("Git"));
            rig.RestorePoints.Throws = new InvalidOperationException("WMI is broken");

            var result = rig.Run(new UninstallOptions { CreateRestorePoint = true });

            Assert.AreEqual(0, rig.Started.Count);
            Assert.AreEqual(UninstallOutcome.Skipped, result.Items.Single().Outcome);
            StringAssert.Contains(result.Notes.Single(), "WMI is broken");
        }

        [TestMethod]
        public void No_restore_point_is_made_when_nothing_waits_to_run()
        {
            var rig = new Rig(Entry("Edge", isProtected: true));

            rig.Run(new UninstallOptions { CreateRestorePoint = true, PreCommands = new[] { "before.exe" } });

            Assert.AreEqual(0, rig.Log.Count);
        }

        // ---- Commands ----

        [TestMethod]
        public void Commands_run_in_their_order_around_the_task_inside_the_restore_point()
        {
            var rig = new Rig(Entry("Git"));

            var result = rig.Run(new UninstallOptions
            {
                CreateRestorePoint = true,
                PreCommands = new[] { "one.exe", "two.exe /a" },
                PostCommands = new[] { "three.exe", "four.exe" }
            });

            CollectionAssert.AreEqual(new[]
            {
                "restore:available?", "restore:begin", "command:one.exe", "command:two.exe /a", "task:real",
                "command:three.exe", "command:four.exe", "restore:end:42"
            }, rig.Log);
            CollectionAssert.Contains(result.Notes.ToList(), string.Format(Strings.Note_CommandRan, "two.exe /a"));
        }

        [TestMethod]
        public void A_command_that_fails_gets_a_note_and_the_run_goes_on()
        {
            var rig = new Rig(Entry("Git"));
            rig.CommandErrors["one.exe"] = "file not found";

            var result = rig.Run(new UninstallOptions { PreCommands = new[] { "one.exe", "two.exe" }, PostCommands = new[] { "three.exe" } });

            CollectionAssert.AreEqual(new[] { "command:one.exe", "command:two.exe", "task:real", "command:three.exe" }, rig.Log);
            CollectionAssert.AreEqual(new[]
            {
                string.Format(Strings.Note_CommandFailed, "one.exe", "file not found"),
                string.Format(Strings.Note_CommandRan, "two.exe"),
                string.Format(Strings.Note_CommandRan, "three.exe")
            }, result.Notes.ToList());
        }

        [TestMethod]
        public void A_command_that_throws_gets_a_note_and_the_run_goes_on()
        {
            var rig = new Rig(Entry("Git")) { OnCommand = _ => throw new InvalidOperationException("boom") };

            var result = rig.Run(new UninstallOptions { PreCommands = new[] { "one.exe" } });

            Assert.AreEqual(1, rig.Started.Count);
            CollectionAssert.AreEqual(new[] { string.Format(Strings.Note_CommandFailed, "one.exe", "boom") }, result.Notes.ToList());
        }

        [TestMethod]
        public void Blank_command_lines_are_not_run()
        {
            var rig = new Rig(Entry("Git"));

            rig.Run(new UninstallOptions { PreCommands = new[] { "", "   ", "one.exe" } });

            CollectionAssert.AreEqual(new[] { "command:one.exe", "task:real" }, rig.Log);
        }

        [TestMethod]
        public void A_cancel_while_a_command_before_the_uninstall_runs_starts_no_uninstaller()
        {
            using var cancellation = new CancellationTokenSource();
            var rig = new Rig(Entry("Git"));
            rig.OnCommand = _ => cancellation.Cancel();

            var result = rig.Run(new UninstallOptions
            {
                CreateRestorePoint = true, PreCommands = new[] { "one.exe", "two.exe" }, PostCommands = new[] { "three.exe" }
            }, cancellation.Token);

            CollectionAssert.AreEqual(new[] { "restore:available?", "restore:begin", "command:one.exe", "restore:end:42" }, rig.Log);
            Assert.AreEqual(0, rig.Started.Count);
            Assert.IsTrue(result.Cancelled);
            Assert.AreEqual(UninstallOutcome.Skipped, result.Items.Single().Outcome);
            Assert.AreEqual(Strings.Reason_CancelledBeforeStart, result.Items.Single().Message);
        }

        [TestMethod]
        public void Commands_after_the_uninstall_do_not_run_after_a_cancel()
        {
            using var cancellation = new CancellationTokenSource();
            var rig = new Rig(Entry("Git"));
            // The cancel comes when the task is started. The engine was told to start nothing, so the task ends at once.
            rig.RestorePoints.Available = true;
            var result = RunCancelledAtStart(rig, cancellation, new UninstallOptions { PostCommands = new[] { "after.exe" } });

            Assert.IsFalse(rig.Log.Any(x => x.StartsWith("command:", StringComparison.Ordinal)));
            Assert.IsTrue(result.Cancelled);
            CollectionAssert.Contains(result.Notes.ToList(), Strings.Note_PostCommandsSkipped);
        }

        private static UninstallRunResult RunCancelledAtStart(Rig rig, CancellationTokenSource cancellation, UninstallOptions options)
        {
            var session = rig.Session;
            var service = new EngineUninstallService(session, () => true, task =>
            {
                cancellation.Cancel();
                task.StopStarting = true;
                task.Start();
            }, new EngineSeams
            {
                RestorePoints = rig.RestorePoints,
                RunCommand = (command, _) =>
                {
                    rig.Log.Add("command:" + command);
                    return null;
                },
                ListProcesses = () => rig.Processes,
                CurrentUserSid = () => Me
            });
            var run = service.RunAsync(service.CreatePlan(rig.Infos, options), null, cancellation.Token);
            Assert.IsTrue(run.Wait(TimeSpan.FromSeconds(60)), "the run did not end");
            return run.Result;
        }

        // ---- Store removal scope ----

        [TestMethod]
        public void A_Store_app_that_this_user_does_not_have_is_skipped_for_this_user_only()
        {
            var rig = new Rig(StoreEntry("Notes", false, null, Other), StoreEntry("Photos", false, null, Me, Other));

            var forUser = rig.Service.CreatePlan(rig.Infos, new UninstallOptions { StoreScope = StoreRemovalScope.CurrentUser });
            var forAll = rig.Service.CreatePlan(rig.Infos, new UninstallOptions { StoreScope = StoreRemovalScope.AllUsers });

            var notes = forUser.Items.Single(x => x.Application.Name == "Notes");
            Assert.AreEqual(UninstallMethod.Store, notes.Method);
            Assert.AreEqual(PlanState.Skipped, notes.State);
            Assert.AreEqual(Strings.Reason_StoreNotForThisUser, notes.Reason);
            Assert.AreEqual(PlanState.WillRun, forUser.Items.Single(x => x.Application.Name == "Photos").State);
            Assert.IsTrue(forAll.Items.All(x => x.State == PlanState.WillRun));
            Assert.AreEqual(StoreRemovalScope.AllUsers, forAll.Options.StoreScope);
        }

        [TestMethod]
        public void The_removal_planner_of_the_engine_decides_about_a_Store_app()
        {
            var notes = StoreEntry("Notes", false, null, Other);
            var library = StoreEntry("Library", false, null, Me);
            var user = StoreEntry("Reader", false, new[] { library.StorePackage.FullName }, Me);
            var installed = new[] { notes, library, user, Entry("Git") };

            var forUser = new EngineUninstallService.StoreScopeCheck(installed, StoreRemovalScope.CurrentUser, () => Me);
            var forAll = new EngineUninstallService.StoreScopeCheck(installed, StoreRemovalScope.AllUsers, () => Me);

            Assert.AreEqual(RemovalScope.CurrentUser, forUser.Scope);
            Assert.AreEqual(RemovalScope.AllUsers, forAll.Scope);
            Assert.AreEqual(BlockReason.NotInstalledForUser, forUser.Plan(notes));
            Assert.AreEqual(BlockReason.None, forAll.Plan(notes));
            Assert.AreEqual(BlockReason.HasDependents, forUser.Plan(library));
            Assert.AreEqual(Strings.Reason_StoreBlocked, forAll.BlockReason(library));
            Assert.AreEqual(BlockReason.None, forUser.Plan(user));
            Assert.IsNull(forUser.BlockReason(user));
            Assert.AreEqual(BlockReason.None, forUser.Plan(Entry("Git")), "an entry that is no Store app");
        }

        [TestMethod]
        public void A_run_does_not_start_a_Store_app_that_the_planner_refuses_for_the_scope()
        {
            var rig = new Rig(StoreEntry("Notes", false, null, Other), StoreEntry("Photos", false, null, Me));

            var result = rig.Run(new UninstallOptions { Simulate = true, StoreScope = StoreRemovalScope.CurrentUser });

            var notes = result.Items.Single(x => x.Name == "Notes");
            Assert.AreEqual(UninstallOutcome.Skipped, notes.Outcome);
            Assert.AreEqual(Strings.Reason_StoreNotForThisUser, notes.Message);
            Assert.AreEqual(UninstallOutcome.Completed, result.Items.Single(x => x.Name == "Photos").Outcome);
            CollectionAssert.AreEqual(new[] { "Photos" }, rig.Started.Single().AllUninstallersList.Select(x => x.UninstallerEntry.DisplayName).ToArray());
        }

        [TestMethod]
        public void A_plan_that_marks_a_refused_Store_app_as_runnable_does_not_make_it_run()
        {
            var rig = new Rig(StoreEntry("Notes", false, null, Other));
            var forged = new UninstallPlan(new[]
            {
                new UninstallPlanItem { Application = rig.Infos[0], Method = UninstallMethod.Store, State = PlanState.WillRun }
            }, new UninstallOptions { Simulate = true });

            var run = rig.Service.RunAsync(forged, null, CancellationToken.None);
            Assert.IsTrue(run.Wait(TimeSpan.FromSeconds(60)));

            Assert.AreEqual(UninstallOutcome.Skipped, run.Result.Items.Single().Outcome);
            Assert.AreEqual(0, rig.Started.Count);
        }

        [TestMethod]
        public void The_command_of_a_Store_app_carries_the_scope_of_the_run()
        {
            var provisioned = StoreEntry("Notes", true, null, Me, Other);
            var plain = StoreEntry("Photos", false, null, Me, Other);
            var rig = new Rig(provisioned, plain);

            rig.Run(new UninstallOptions { Simulate = true, StoreScope = StoreRemovalScope.AllUsers, StoreDeprovision = true });

            StringAssert.Contains(provisioned.UninstallString, "--scope all");
            StringAssert.Contains(provisioned.UninstallString, "--deprovision");
            StringAssert.Contains(provisioned.UninstallString, provisioned.StorePackage.FullName);
            Assert.AreEqual(provisioned.UninstallString, provisioned.QuietUninstallString);
            StringAssert.Contains(plain.UninstallString, "--scope all");
            Assert.IsFalse(plain.UninstallString.Contains("--deprovision"), "only an app that Windows provisions is deprovisioned");

            rig.Run(new UninstallOptions { Simulate = true, StoreScope = StoreRemovalScope.AllUsers });
            Assert.IsFalse(provisioned.UninstallString.Contains("--deprovision"));

            // The scope of an earlier run does not stay
            rig.Run(new UninstallOptions { Simulate = true });
            StringAssert.Contains(provisioned.UninstallString, "--scope user");
            Assert.IsFalse(provisioned.UninstallString.Contains("--scope all"));
        }

        [TestMethod]
        public void Deprovisioning_is_not_used_with_the_scope_of_this_user()
        {
            var provisioned = StoreEntry("Notes", true, null, Me);
            var rig = new Rig(provisioned);

            rig.Run(new UninstallOptions { Simulate = true, StoreScope = StoreRemovalScope.CurrentUser, StoreDeprovision = true });

            StringAssert.Contains(provisioned.UninstallString, "--scope user");
            Assert.IsFalse(provisioned.UninstallString.Contains("--deprovision"));
        }

        [TestMethod]
        public void The_scope_does_not_change_the_command_of_another_application_or_of_a_protected_Store_app()
        {
            var git = Entry("Git");
            var guarded = StoreEntry("Shell", true, null, Me);
            guarded.IsProtected = true;
            var gitCommand = git.UninstallString;
            var guardedCommand = guarded.UninstallString;
            var rig = new Rig(git, guarded);

            var result = rig.Run(new UninstallOptions { Simulate = true, StoreScope = StoreRemovalScope.AllUsers, StoreDeprovision = true });

            Assert.AreEqual(gitCommand, git.UninstallString);
            Assert.AreEqual(guardedCommand, guarded.UninstallString);
            Assert.AreEqual(UninstallOutcome.Protected, result.Items.Single(x => x.Name == "Shell").Outcome);
        }

        // ---- Running programs ----

        private static ProcessSnapshot Snapshot(int id, string name, string? main, params string[] modules)
        {
            return new ProcessSnapshot(id, name, main, () => modules);
        }

        private static readonly string SystemFolder = @"C:\Windows\System32";

        [TestMethod]
        public void A_program_in_the_folder_of_an_application_is_found()
        {
            var found = RunningProcessCheck.Match(new[] { @"C:\Program Files\Git" }, new[]
            {
                Snapshot(10, "git-gui", @"C:\Program Files\Git\cmd\git-gui.exe"),
                Snapshot(11, "notepad", @"C:\Tools\notepad.exe")
            }, 1, SystemFolder);

            // The process list of the test gives no start time, so the program is listed and can not be stopped
            Assert.AreEqual(new RunningProcessInfo(10, "git-gui", @"C:\Program Files\Git\cmd\git-gui.exe") { CanStop = false }, found.Single());
        }

        [TestMethod]
        public void A_folder_matches_by_whole_path_segments_and_without_regard_to_case()
        {
            var found = RunningProcessCheck.Match(new[] { @"C:\Apps\Tool\" }, new[]
            {
                Snapshot(10, "other", @"C:\Apps\Tool2\other.exe"),
                Snapshot(11, "tool", @"c:\apps\TOOL\tool.exe"),
                Snapshot(12, "data", @"C:\Apps\ToolData\data.exe")
            }, 1, SystemFolder);

            CollectionAssert.AreEqual(new[] { 11 }, found.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public void A_program_that_loaded_a_file_of_the_application_is_found()
        {
            var found = RunningProcessCheck.Match(new[] { @"C:\Program Files\Codec" }, new[]
            {
                Snapshot(10, "player", @"C:\Player\player.exe", @"C:\Player\core.dll", @"C:\Program Files\Codec\codec.dll"),
                Snapshot(11, "editor", @"C:\Editor\editor.exe", @"C:\Editor\core.dll", "relative.dll", "")
            }, 1, SystemFolder);

            CollectionAssert.AreEqual(new[] { 10 }, found.Select(x => x.Id).ToArray());
            Assert.AreEqual(@"C:\Player\player.exe", found.Single().Path);
        }

        [TestMethod]
        public void The_modules_are_not_read_when_the_main_file_matches()
        {
            var process = new ProcessSnapshot(10, "git", @"C:\Program Files\Git\git.exe", () => throw new InvalidOperationException("modules were read"));

            var found = RunningProcessCheck.Match(new[] { @"C:\Program Files\Git" }, new[] { process }, 1, SystemFolder);

            Assert.AreEqual(1, found.Count);
        }

        [TestMethod]
        public void This_program_and_the_programs_of_the_system_folder_are_not_listed()
        {
            var found = RunningProcessCheck.Match(new[] { @"C:\Program Files\Git" }, new[]
            {
                Snapshot(1, "BCU.Avalonia", @"C:\Program Files\Git\bcu.exe"),
                Snapshot(20, "svchost", @"C:\Windows\System32\svchost.exe", @"C:\Program Files\Git\hook.dll"),
                Snapshot(21, "unknown", null, @"C:\Program Files\Git\hook.dll"),
                Snapshot(22, "empty", "", @"C:\Program Files\Git\hook.dll")
            }, 1, SystemFolder);

            Assert.AreEqual(0, found.Count);
        }

        [TestMethod]
        public void A_drive_root_and_a_blank_folder_are_no_filter_and_no_process_is_read_without_a_filter()
        {
            var read = false;
            IEnumerable<ProcessSnapshot> Processes()
            {
                read = true;
                yield return Snapshot(10, "anything", @"C:\Anything\anything.exe");
            }

            var found = RunningProcessCheck.Match(new[] { @"C:\", "", "   ", null }, Processes(), 1, SystemFolder);

            Assert.AreEqual(0, found.Count);
            Assert.IsFalse(read);
        }

        [TestMethod]
        public void The_check_uses_the_folders_of_the_applications_that_the_plan_runs()
        {
            var git = Entry("Git");
            git.InstallLocation = @"C:\Program Files\Git";
            var paint = Entry("Paint");
            paint.UninstallerLocation = @"C:\Paint Setup";
            var edge = Entry("Edge", isProtected: true);
            edge.InstallLocation = @"C:\Program Files\Edge";
            var rig = new Rig(git, paint, edge);
            rig.Processes.Add(Snapshot(10, "git", @"C:\Program Files\Git\git.exe"));
            rig.Processes.Add(Snapshot(11, "unins", @"C:\Paint Setup\unins.exe"));
            rig.Processes.Add(Snapshot(12, "edge", @"C:\Program Files\Edge\edge.exe"));
            rig.Processes.Add(Snapshot(13, "other", @"C:\Other\other.exe"));
            var plan = rig.Service.CreatePlan(rig.Infos.Append(new ApplicationInfo { Id = "foreign", Name = "Foreign" }).ToArray(), new UninstallOptions());

            var check = rig.Service.FindRunningProcessesAsync(plan, CancellationToken.None);
            Assert.IsTrue(check.Wait(TimeSpan.FromSeconds(30)));

            // The protected application is not run, so its programs do not matter
            CollectionAssert.AreEqual(new[] { 10, 11 }, check.Result.Select(x => x.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "processes" }, rig.Log);
            Assert.AreEqual(0, rig.Started.Count);
        }

        [TestMethod]
        public void The_check_needs_no_administrator_rights_and_stops_at_a_cancel()
        {
            var git = Entry("Git");
            git.InstallLocation = @"C:\Program Files\Git";
            var rig = new Rig(git) { Elevated = false };
            rig.Processes.Add(Snapshot(10, "git", @"C:\Program Files\Git\git.exe"));
            var plan = rig.Service.CreatePlan(rig.Infos, new UninstallOptions());

            var check = rig.Service.FindRunningProcessesAsync(plan, CancellationToken.None);
            Assert.IsTrue(check.Wait(TimeSpan.FromSeconds(30)));
            Assert.AreEqual(1, check.Result.Count);

            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            var cancelled = rig.Service.FindRunningProcessesAsync(plan, cancellation.Token);
            Assert.ThrowsExactly<AggregateException>(() => cancelled.Wait(TimeSpan.FromSeconds(30)));
            Assert.IsTrue(cancelled.IsCanceled);
        }

        // ---- The real seams, as far as they start nothing ----

        [TestMethod]
        [DataRow(@"C:\bcu-fixture-that-does-not-exist\tool.exe /quiet")]
        [DataRow("bcu-fixture-no-such-program-0f3a /x")]
        [DataRow(@".\tool.exe")]
        [DataRow(@"subfolder\tool.exe")]
        public void A_command_with_no_program_at_a_full_path_or_in_the_system_folders_is_not_started(string commandLine)
        {
            Assert.AreEqual(Strings.Commands_FileNotFound, ExternalCommandRunner.Run(commandLine, CancellationToken.None));
        }

        [TestMethod]
        [DataRow("\"\"")]
        [DataRow("   ")]
        public void A_command_that_names_no_program_gives_a_reason_and_is_not_started(string commandLine)
        {
            Assert.IsFalse(string.IsNullOrEmpty(ExternalCommandRunner.Run(commandLine, CancellationToken.None)));
        }

        [TestMethod]
        [DataRow(0, true)]
        [DataRow(1058, false)]
        [DataRow(1, false)]
        [DataRow(-1, false)]
        public void Only_the_status_zero_of_Windows_is_a_restore_point(int status, bool expected)
        {
            Assert.AreEqual(expected, SystemRestorePoints.IsSuccess(status));
        }

        [TestMethod]
        public void A_command_starts_its_resolved_program_without_the_shell()
        {
            var info = ExternalCommandRunner.CreateStartInfo("cmd /c exit 0");

            Assert.IsFalse(info.UseShellExecute);
            Assert.AreEqual(System.IO.Path.Combine(Environment.SystemDirectory, "cmd.exe"), info.FileName, true);
            Assert.AreEqual("/c exit 0", info.Arguments.Trim());
        }

        [TestMethod]
        public void A_document_is_not_opened_by_its_file_association()
        {
            var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "bcu-fixtures", "avalonia-commands", Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                var document = System.IO.Path.Combine(folder, "notes.txt");
                System.IO.File.WriteAllText(document, "text");

                Assert.IsFalse(ExternalCommandRunner.CreateStartInfo("\"" + document + "\"").UseShellExecute);
                var reason = ExternalCommandRunner.Run("\"" + document + "\"", CancellationToken.None);

                Assert.IsFalse(string.IsNullOrEmpty(reason), "a document counted as a command that ran");
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        [TestMethod]
        public void The_process_list_holds_this_process_with_its_main_file()
        {
            var own = RunningProcessCheck.ListProcesses().Single(x => x.Id == Environment.ProcessId);

            Assert.IsFalse(string.IsNullOrEmpty(own.Name));
            Assert.AreEqual(Environment.ProcessPath, own.MainPath, true);
        }

        [TestMethod]
        public void The_default_seams_are_the_real_ones()
        {
            var seams = new EngineSeams();

            Assert.IsInstanceOfType<SystemRestorePoints>(seams.RestorePoints);
            Assert.AreEqual(System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value, seams.CurrentUserSid());
        }
    }
}
