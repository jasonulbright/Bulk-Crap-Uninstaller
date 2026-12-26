using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Junk.Containers;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The check for running programs before leftovers are deleted, the stop of listed programs and the
    ///     start with administrator rights, in the engine service. Every seam is replaced: no test reads the
    ///     process list, stops a program or starts a program. The tests of <see cref="ProcessStopper" /> pass
    ///     their own stop action, which stops nothing.
    /// </summary>
    [TestClass]
    public class EngineProcessAndRestartTests
    {
        private const string Leftovers = @"C:\bcu-fixture-that-does-not-exist\leftovers";
        private const string SystemFolder = @"C:\Windows\System32";
        private const string WindowsFolder = @"C:\Windows";
        private static readonly DateTime Started = new(2026, 12, 25, 7, 0, 0);

        private sealed class Rig
        {
            public List<ProcessSnapshot> Processes { get; } = new();
            public List<RunningProcessInfo> Stopped { get; } = new();
            public List<string> Started { get; } = new();
            public Func<RunningProcessInfo, ProcessStopResult>? OnStop { get; set; }
            public bool Elevated { get; set; } = true;
            public string? ProgramPath { get; set; } = @"C:\Program Files\BCU\BCU.Avalonia.exe";
            public Func<string, string?> OnStart { get; set; } = _ => null;
            public EngineSession Session { get; } = new();
            public EngineUninstallService Service { get; }

            public Rig()
            {
                var entry = new ApplicationUninstallerEntry
                {
                    DisplayName = "Git", IsValid = true, InstallLocation = @"C:\Program Files\Git",
                    UninstallString = @"C:\bcu-fixture-that-does-not-exist\Git\uninstall.exe"
                };
                Session.SetScan(new[] { "scan-0" }, new[] { entry }, Array.Empty<UninstallTools.Factory.FactoryFailure>());
                Service = new EngineUninstallService(Session, () => Elevated, _ => Assert.Fail("no task starts in these tests"),
                    new EngineSeams
                    {
                        ListProcesses = () => Processes,
                        StopProcess = info =>
                        {
                            Stopped.Add(info);
                            return OnStop?.Invoke(info) ?? new ProcessStopResult(info, ProcessStopOutcome.Stopped, string.Empty);
                        },
                        OwnProgramPath = () => ProgramPath,
                        StartElevated = path =>
                        {
                            Started.Add(path);
                            return OnStart(path);
                        }
                    });
            }

            public IReadOnlyList<RunningProcessInfo> CheckUninstall()
            {
                var plan = Service.CreatePlan(new[] { new ApplicationInfo { Id = "scan-0", Name = "Git" } }, new UninstallOptions());
                return Wait(Service.FindRunningProcessesAsync(plan, CancellationToken.None));
            }

            public IReadOnlyList<ProcessStopResult> Stop(params RunningProcessInfo[] processes)
            {
                return Wait(Service.StopProcessesAsync(processes, CancellationToken.None));
            }
        }

        private static T Wait<T>(System.Threading.Tasks.Task<T> task)
        {
            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(30)), "the call did not end");
            return task.Result;
        }

        private static ProcessSnapshot Snapshot(int id, string name, string main, DateTime? started = null, params string[] modules)
        {
            return new ProcessSnapshot(id, name, main, () => modules) { StartTime = started ?? Started };
        }

        private static EngineUninstallService.EngineLeftoverItem FolderItem(string name)
        {
            var folder = new DirectoryInfo(Path.Combine(Leftovers, name));
            return new EngineUninstallService.EngineLeftoverItem(new FileSystemJunk(folder, new ApplicationUninstallerEntry { DisplayName = "Git" }, null))
            {
                Path = folder.FullName, Application = "Git", Kind = "Folder", Confidence = LeftoverConfidence.VeryGood
            };
        }

        private static EngineUninstallService.EngineLeftoverScan Scan(params LeftoverItem[] items)
        {
            return new EngineUninstallService.EngineLeftoverScan(items, Array.Empty<string>(), Array.Empty<ApplicationUninstallerEntry>());
        }

        // ---- Running programs before leftovers are deleted ----

        [TestMethod]
        public void The_leftover_check_lists_the_programs_in_the_selected_folders_only()
        {
            var rig = new Rig();
            var cache = FolderItem("cache");
            var data = FolderItem("data");
            rig.Processes.Add(Snapshot(10, "in-cache", Path.Combine(cache.Path, "bin", "tool.exe")));
            rig.Processes.Add(Snapshot(11, "in-data", Path.Combine(data.Path, "tool.exe")));
            rig.Processes.Add(Snapshot(12, "elsewhere", @"C:\Program Files\Other\other.exe"));

            var found = Wait(rig.Service.FindLeftoverProcessesAsync(Scan(cache, data), new LeftoverItem[] { cache }, CancellationToken.None));

            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(10, found[0].Id);
            Assert.AreEqual("in-cache", found[0].Name);
        }

        [TestMethod]
        public void The_leftover_check_uses_no_item_that_is_not_in_the_scan_and_no_registry_item()
        {
            var rig = new Rig();
            var cache = FolderItem("cache");
            var foreign = FolderItem("foreign");
            var plain = new LeftoverItem { Path = Path.Combine(Leftovers, "plain"), Confidence = LeftoverConfidence.VeryGood };
            rig.Processes.Add(Snapshot(10, "in-foreign", Path.Combine(foreign.Path, "tool.exe")));
            rig.Processes.Add(Snapshot(11, "in-plain", Path.Combine(plain.Path, "tool.exe")));

            var found = Wait(rig.Service.FindLeftoverProcessesAsync(Scan(cache, plain), new[] { foreign, plain }, CancellationToken.None));

            Assert.AreEqual(0, found.Count);
        }

        [TestMethod]
        public void The_leftover_check_refuses_a_scan_of_another_service()
        {
            var rig = new Rig();
            var scan = new LeftoverScanResult(Array.Empty<LeftoverItem>());

            Assert.ThrowsExactly<ArgumentException>(() =>
                rig.Service.FindLeftoverProcessesAsync(scan, Array.Empty<LeftoverItem>(), CancellationToken.None));
        }

        // ---- Stopping listed programs ----

        [TestMethod]
        public void A_listed_program_is_stopped_once_with_its_number_file_and_start_time()
        {
            var rig = new Rig();
            var started = new DateTime(2026, 12, 25, 8, 0, 0);
            rig.Processes.Add(Snapshot(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe", started));
            var listed = rig.CheckUninstall().Single();

            var results = rig.Stop(listed);

            Assert.AreEqual(ProcessStopOutcome.Stopped, results.Single().Outcome);
            Assert.AreEqual(1, rig.Stopped.Count);
            Assert.AreEqual(4120, rig.Stopped[0].Id);
            Assert.AreEqual(@"C:\Program Files\Git\git-gui.exe", rig.Stopped[0].Path);
            Assert.AreEqual(started, rig.Stopped[0].StartTime);
        }

        [TestMethod]
        public void A_program_that_the_service_did_not_list_is_refused_and_never_reaches_the_stop()
        {
            var rig = new Rig();
            var started = new DateTime(2026, 12, 25, 8, 0, 0);
            rig.Processes.Add(Snapshot(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe", started));
            var listed = rig.CheckUninstall().Single();

            var results = rig.Stop(
                new RunningProcessInfo(999, "explorer", @"C:\Windows\explorer.exe"),
                listed with { Path = @"C:\Program Files\Other\other.exe" },
                listed with { StartTime = started.AddSeconds(1) },
                listed with { Name = "another-name" });

            Assert.AreEqual(4, results.Count);
            Assert.IsTrue(results.All(x => x.Outcome == ProcessStopOutcome.Refused));
            Assert.IsTrue(results.All(x => x.Message == Strings.Stop_NotListed));
            Assert.AreEqual(0, rig.Stopped.Count);
        }

        [TestMethod]
        public void Nothing_is_stopped_before_a_check()
        {
            var rig = new Rig();

            var results = rig.Stop(new RunningProcessInfo(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe"));

            Assert.AreEqual(ProcessStopOutcome.Refused, results.Single().Outcome);
            Assert.AreEqual(0, rig.Stopped.Count);
        }

        [TestMethod]
        public void A_new_check_replaces_the_list_of_the_check_before()
        {
            var rig = new Rig();
            rig.Processes.Add(Snapshot(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe"));
            var listed = rig.CheckUninstall().Single();
            rig.Processes.Clear();
            Assert.AreEqual(0, rig.CheckUninstall().Count);

            var results = rig.Stop(listed);

            Assert.AreEqual(ProcessStopOutcome.Refused, results.Single().Outcome);
            Assert.AreEqual(0, rig.Stopped.Count);
        }

        [TestMethod]
        public void No_program_is_stopped_without_administrator_rights()
        {
            var rig = new Rig();
            rig.Processes.Add(Snapshot(4120, "git-gui", @"C:\Program Files\Git\git-gui.exe"));
            var listed = rig.CheckUninstall().Single();
            rig.Elevated = false;

            var results = rig.Stop(listed);

            Assert.AreEqual(ProcessStopOutcome.Refused, results.Single().Outcome);
            Assert.AreEqual(Strings.Uninstall_NeedsAdministrator, results.Single().Message);
            Assert.AreEqual(0, rig.Stopped.Count);
        }

        [TestMethod]
        public void A_stop_that_fails_is_reported_and_the_next_program_is_still_stopped()
        {
            var rig = new Rig();
            rig.Processes.Add(Snapshot(1, "first", @"C:\Program Files\Git\first.exe"));
            rig.Processes.Add(Snapshot(2, "second", @"C:\Program Files\Git\second.exe"));
            var listed = rig.CheckUninstall();
            rig.OnStop = info => info.Id == 1 ? throw new InvalidOperationException("access denied") : null!;

            var results = rig.Stop(listed.ToArray());

            Assert.AreEqual(ProcessStopOutcome.Failed, results[0].Outcome);
            Assert.AreEqual("access denied", results[0].Message);
            Assert.AreEqual(ProcessStopOutcome.Stopped, results[1].Outcome);
            Assert.AreEqual(2, rig.Stopped.Count);
        }

        [TestMethod]
        public void A_cancel_stops_no_program()
        {
            var rig = new Rig();
            rig.Processes.Add(Snapshot(1, "first", @"C:\Program Files\Git\first.exe"));
            var listed = rig.CheckUninstall();
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            var results = Wait(rig.Service.StopProcessesAsync(listed, cancellation.Token));

            Assert.AreEqual(ProcessStopOutcome.Refused, results.Single().Outcome);
            Assert.AreEqual(Strings.Stop_Cancelled, results.Single().Message);
            Assert.AreEqual(0, rig.Stopped.Count);
        }

        // ---- The stop itself. The stop action of each test stops nothing. ----

        private static ProcessStopResult StopWith(RunningProcessInfo info, List<int> killed, int ownProcessId = -1)
        {
            return ProcessStopper.Stop(info, ownProcessId, WindowsFolder, process => killed.Add(process.Id), TimeSpan.FromMilliseconds(1));
        }

        private static RunningProcessInfo ThisTestProcess()
        {
            using var process = Process.GetCurrentProcess();
            return new RunningProcessInfo(process.Id, process.ProcessName, process.MainModule!.FileName) { StartTime = process.StartTime };
        }

        [TestMethod]
        public void The_stop_refuses_the_program_itself()
        {
            var killed = new List<int>();
            var me = ThisTestProcess();

            var result = StopWith(me, killed, me.Id);

            Assert.AreEqual(ProcessStopOutcome.Refused, result.Outcome);
            Assert.AreEqual(Strings.Stop_OwnProgram, result.Message);
            Assert.AreEqual(0, killed.Count);
        }

        [TestMethod]
        public void The_stop_refuses_a_program_in_the_system_folder_the_Steam_client_and_a_path_that_is_not_full()
        {
            var killed = new List<int>();
            var me = ThisTestProcess();

            Assert.AreEqual(Strings.Stop_SystemProgram, StopWith(me with { Path = SystemFolder + @"\svchost.exe" }, killed).Message);
            Assert.AreEqual(Strings.Stop_SystemProgram, StopWith(me with { Path = @"C:\Windows\SysWOW64\tool.exe" }, killed).Message);
            Assert.AreEqual(Strings.Stop_SystemProgram, StopWith(me with { Path = @"c:\windows\explorer.exe" }, killed).Message);
            Assert.AreEqual(Strings.Stop_Steam, StopWith(me with { Name = "Steam" }, killed).Message);
            Assert.AreEqual(Strings.Stop_NotListed, StopWith(me with { Path = "tool.exe" }, killed).Message);
            Assert.AreEqual(Strings.Stop_NotListed, StopWith(me with { Path = string.Empty }, killed).Message);
            Assert.AreEqual(0, killed.Count);
        }

        [TestMethod]
        public void The_stop_refuses_a_process_number_that_now_belongs_to_another_file()
        {
            var killed = new List<int>();
            var me = ThisTestProcess();

            var result = StopWith(me with { Path = @"C:\Program Files\Git\git-gui.exe" }, killed);

            Assert.AreEqual(ProcessStopOutcome.Refused, result.Outcome);
            Assert.AreEqual(Strings.Stop_OtherProgram, result.Message);
            Assert.AreEqual(0, killed.Count);
        }

        [TestMethod]
        public void The_stop_refuses_a_process_number_whose_program_started_at_another_time()
        {
            var killed = new List<int>();
            var me = ThisTestProcess();

            var result = StopWith(me with { StartTime = me.StartTime!.Value.AddSeconds(-5) }, killed);

            Assert.AreEqual(ProcessStopOutcome.Refused, result.Outcome);
            Assert.AreEqual(Strings.Stop_OtherProgram, result.Message);
            Assert.AreEqual(0, killed.Count);
        }

        [TestMethod]
        public void The_stop_reaches_the_stop_action_only_for_the_listed_program_and_reports_one_that_did_not_end()
        {
            var killed = new List<int>();
            var me = ThisTestProcess();

            // The stop action of the test stops nothing, so the program "did not end"
            var result = StopWith(me, killed);

            CollectionAssert.AreEqual(new[] { me.Id }, killed);
            Assert.AreEqual(ProcessStopOutcome.Failed, result.Outcome);
            Assert.AreEqual(Strings.Stop_StillRuns, result.Message);
        }

        [TestMethod]
        public void A_program_that_is_gone_is_reported_as_ended()
        {
            var killed = new List<int>();
            // Windows gives no process this number
            var gone = new RunningProcessInfo(0x7FFFFFF1, "gone", @"C:\Program Files\Git\gone.exe") { StartTime = Started };

            var result = StopWith(gone, killed);

            Assert.AreEqual(ProcessStopOutcome.AlreadyEnded, result.Outcome);
            Assert.AreEqual(0, killed.Count);
        }

        [TestMethod]
        public void The_stop_refuses_a_program_without_a_start_time_also_when_number_and_file_match()
        {
            var killed = new List<int>();
            var me = ThisTestProcess();

            var result = StopWith(me with { StartTime = null }, killed);

            Assert.AreEqual(ProcessStopOutcome.Refused, result.Outcome);
            Assert.AreEqual(Strings.Stop_NoStartTime, result.Message);
            Assert.AreEqual(0, killed.Count);
        }

        [TestMethod]
        public void The_stop_refuses_a_program_that_only_loaded_a_file_and_one_that_is_marked_as_never_stopped()
        {
            var killed = new List<int>();
            var me = ThisTestProcess();

            Assert.AreEqual(Strings.Stop_LoadsFileOnly, StopWith(me with { IsModuleOnly = true }, killed).Message);
            Assert.AreEqual(Strings.Stop_LoadsFileOnly, StopWith(me with { CanStop = false }, killed).Message);
            Assert.AreEqual(0, killed.Count);
        }

        [TestMethod]
        public void A_folder_whose_name_starts_like_the_Windows_folder_is_not_the_Windows_folder()
        {
            Assert.IsTrue(RunningProcessCheck.IsInWindowsFolder(@"C:\Windows\explorer.exe", @"C:\Windows"));
            Assert.IsTrue(RunningProcessCheck.IsInWindowsFolder(@"C:\WINDOWS\SysWOW64\a.exe", @"C:\Windows\"));
            Assert.IsFalse(RunningProcessCheck.IsInWindowsFolder(@"C:\WindowsApps\tool.exe", @"C:\Windows"));
            Assert.IsFalse(RunningProcessCheck.IsInWindowsFolder(@"C:\Windows.old\tool.exe", @"C:\Windows"));
            Assert.IsFalse(RunningProcessCheck.IsInWindowsFolder(@"C:\Windows\explorer.exe", null));

            // The system folder as a filter of the list: System32Tools is another folder
            var found = RunningProcessCheck.Match(new[] { @"C:\Program Files\Git" }, new[]
            {
                Snapshot(1, "near", @"C:\Windows\System32Tools\near.exe", null, @"C:\Program Files\Git\a.dll"),
                Snapshot(2, "inside", @"C:\Windows\System32\inside.exe", null, @"C:\Program Files\Git\a.dll")
            }, 99, SystemFolder + @"\", WindowsFolder);

            Assert.AreEqual(1, found.Single().Id);
        }

        [TestMethod]
        public void A_program_that_only_loaded_a_file_from_the_folder_is_listed_and_marked_as_never_stopped()
        {
            var found = RunningProcessCheck.Match(new[] { @"C:\Program Files\Git" }, new[]
            {
                Snapshot(1, "git", @"C:\Program Files\Git\git.exe"),
                Snapshot(2, "explorer", @"C:\Windows\explorer.exe", null, @"C:\Program Files\Git\shellext.dll"),
                Snapshot(3, "editor", @"C:\Program Files\Editor\editor.exe", null, @"C:\Program Files\Git\plugin.dll"),
                new ProcessSnapshot(4, "old", @"C:\Program Files\Git\old.exe", Array.Empty<string?>)
            }, 99, SystemFolder, WindowsFolder);

            Assert.AreEqual(4, found.Count);
            Assert.IsTrue(found[0].CanStop);
            Assert.IsFalse(found[0].IsModuleOnly);
            Assert.IsFalse(found[1].CanStop, "the file manager with a shell extension");
            Assert.IsTrue(found[1].IsModuleOnly);
            Assert.IsFalse(found[2].CanStop, "another program with a plug-in from the folder");
            Assert.IsTrue(found[2].IsModuleOnly);
            Assert.IsFalse(found[3].CanStop, "no start time");
            Assert.IsFalse(found[3].IsModuleOnly);
        }

        [TestMethod]
        public void A_program_in_the_Windows_folder_is_marked_as_never_stopped_also_when_its_file_is_in_the_filter()
        {
            var found = RunningProcessCheck.Match(new[] { @"C:\Windows\Vendor\Tool" },
                new[] { Snapshot(1, "tool", @"C:\Windows\Vendor\Tool\tool.exe") }, 99, SystemFolder, WindowsFolder);

            Assert.IsFalse(found.Single().CanStop);
            Assert.IsFalse(found.Single().IsModuleOnly);
        }

        [TestMethod]
        public void The_service_refuses_a_listed_program_that_is_marked_as_never_stopped()
        {
            var rig = new Rig();
            rig.Processes.Add(Snapshot(5, "editor", @"C:\Program Files\Editor\editor.exe", null, @"C:\Program Files\Git\plugin.dll"));
            rig.Processes.Add(Snapshot(6, "git", @"C:\Program Files\Git\git.exe"));
            var listed = rig.CheckUninstall();
            Assert.IsFalse(listed[0].CanStop);

            var results = rig.Stop(listed[0], listed[0] with { CanStop = true, IsModuleOnly = false }, listed[1]);

            Assert.AreEqual(Strings.Stop_LoadsFileOnly, results[0].Message);
            Assert.AreEqual(Strings.Stop_NotListed, results[1].Message, "a changed record is not the listed program");
            Assert.AreEqual(ProcessStopOutcome.Stopped, results[2].Outcome);
            Assert.AreEqual(6, rig.Stopped.Single().Id);
        }

        [TestMethod]
        public void A_listed_program_keeps_the_start_time_of_the_process_list()
        {
            var started = new DateTime(2026, 12, 25, 8, 0, 0);
            var found = RunningProcessCheck.Match(new[] { @"C:\Program Files\Git" },
                new[] { Snapshot(7, "git", @"C:\Program Files\Git\git.exe", started) }, 1, SystemFolder);

            Assert.AreEqual(started, found.Single().StartTime);
        }

        // ---- A start with administrator rights ----

        [TestMethod]
        public void A_restart_is_offered_only_without_the_rights_and_with_a_program_file()
        {
            var rig = new Rig { Elevated = false };
            Assert.IsTrue(rig.Service.CanRestartElevated());

            rig.ProgramPath = null;
            Assert.IsFalse(rig.Service.CanRestartElevated());

            rig.ProgramPath = @"C:\Program Files\BCU\BCU.Avalonia.exe";
            rig.Elevated = true;
            Assert.IsFalse(rig.Service.CanRestartElevated());
            Assert.AreEqual(0, rig.Started.Count, "the question starts nothing");
        }

        [TestMethod]
        public void A_restart_starts_the_program_file_once()
        {
            var rig = new Rig { Elevated = false };

            var result = rig.Service.RestartElevated();

            Assert.IsTrue(result.Started);
            Assert.AreEqual(string.Empty, result.Message);
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\BCU\BCU.Avalonia.exe" }, rig.Started);
        }

        [TestMethod]
        public void A_restart_with_the_rights_or_without_a_program_file_starts_nothing()
        {
            var rig = new Rig();
            var elevated = rig.Service.RestartElevated();
            Assert.IsFalse(elevated.Started);
            Assert.AreEqual(Strings.Restart_AlreadyElevated, elevated.Message);

            rig.Elevated = false;
            rig.ProgramPath = null;
            var noFile = rig.Service.RestartElevated();
            Assert.IsFalse(noFile.Started);
            Assert.AreEqual(Strings.Restart_NoProgramFile, noFile.Message);

            Assert.AreEqual(0, rig.Started.Count);
        }

        [TestMethod]
        public void A_restart_that_Windows_refuses_gives_the_reason()
        {
            var rig = new Rig { Elevated = false, OnStart = _ => Strings.Restart_Cancelled };
            var refused = rig.Service.RestartElevated();
            Assert.IsFalse(refused.Started);
            Assert.AreEqual(Strings.Restart_Cancelled, refused.Message);

            rig.OnStart = _ => throw new InvalidOperationException("no shell");
            var failed = rig.Service.RestartElevated();
            Assert.IsFalse(failed.Started);
            Assert.AreEqual("no shell", failed.Message);
        }

        [TestMethod]
        public void The_program_file_is_the_process_file_only_when_it_is_the_program_itself()
        {
            Assert.AreEqual(@"C:\Apps\BCU.Avalonia.exe", ElevatedStarter.OwnProgramPath(@"C:\Apps\BCU.Avalonia.exe", "BCU.Avalonia"));
            Assert.AreEqual(@"C:\Apps\bcu.avalonia.EXE", ElevatedStarter.OwnProgramPath(@"C:\Apps\bcu.avalonia.EXE", "BCU.Avalonia"));

            // A host that runs the program: a start of the host alone starts nothing useful
            Assert.IsNull(ElevatedStarter.OwnProgramPath(@"C:\Program Files\dotnet\dotnet.exe", "BCU.Avalonia"));
            Assert.IsNull(ElevatedStarter.OwnProgramPath(@"BCU.Avalonia.exe", "BCU.Avalonia"));
            Assert.IsNull(ElevatedStarter.OwnProgramPath(null, "BCU.Avalonia"));
            Assert.IsNull(ElevatedStarter.OwnProgramPath(@"C:\Apps\BCU.Avalonia.exe", null));
        }

        [TestMethod]
        public void The_start_data_asks_for_administrator_rights_for_a_full_path_and_passes_no_arguments_without_the_switch()
        {
            var file = typeof(EngineProcessAndRestartTests).Assembly.Location;

            var info = ElevatedStarter.CreateStartInfo(file);

            Assert.AreEqual(file, info.FileName);
            Assert.AreEqual("runas", info.Verb);
            Assert.IsTrue(info.UseShellExecute);
            Assert.AreEqual(string.Empty, info.Arguments);
            Assert.AreEqual(0, info.ArgumentList.Count);
            Assert.AreEqual(Path.GetDirectoryName(file), info.WorkingDirectory);
        }

        [TestMethod]
        public void The_start_data_passes_the_language_switch_on_only_when_the_window_was_started_with_it()
        {
            var file = typeof(EngineProcessAndRestartTests).Assembly.Location;
            var previous = System.Globalization.CultureInfo.CurrentUICulture;
            var previousDefault = System.Globalization.CultureInfo.DefaultThreadCurrentUICulture;
            try
            {
                UiLanguage.ApplySwitch(new[] { "--culture=pt-BR" });
                var info = ElevatedStarter.CreateStartInfo(file);
                Assert.AreEqual("--culture=pt-BR", info.Arguments);
                Assert.IsTrue(info.UseShellExecute);
                Assert.AreEqual(0, info.ArgumentList.Count);

                // A wrong name is not passed on
                UiLanguage.ApplySwitch(new[] { "--culture=xx" });
                Assert.AreEqual(string.Empty, ElevatedStarter.CreateStartInfo(file).Arguments);

                UiLanguage.ApplySwitch(Array.Empty<string>());
                Assert.IsNull(UiLanguage.ExplicitName);
                Assert.AreEqual(string.Empty, ElevatedStarter.CreateStartInfo(file).Arguments);
            }
            finally
            {
                UiLanguage.ApplySwitch(Array.Empty<string>());
                System.Globalization.CultureInfo.CurrentUICulture = previous;
                System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = previousDefault;
            }
        }

        [TestMethod]
        public void The_start_data_refuses_a_file_that_does_not_exist_and_a_path_that_is_not_full()
        {
            Assert.ThrowsExactly<IOException>(() => ElevatedStarter.CreateStartInfo(@"C:\bcu-fixture-that-does-not-exist\BCU.Avalonia.exe"));
            Assert.ThrowsExactly<IOException>(() => ElevatedStarter.CreateStartInfo("BCU.Avalonia.exe"));
            Assert.ThrowsExactly<IOException>(() => ElevatedStarter.CreateStartInfo(string.Empty));
        }
    }
}
