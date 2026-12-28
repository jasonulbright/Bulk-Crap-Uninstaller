using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The Hunter (upstream request 514) with fakes for the Windows calls: matching a program file to an
    ///     application, the rule for the own windows and the windows of the shell, the message for no match, the saved
    ///     place and the keyboard way. No test touches a window of another program.
    /// </summary>
    [TestClass]
    public class HunterTests
    {
        private const int OwnProcess = 4242;
        private const string OwnFolder = @"C:\Tools\BCU";
        private const string WindowsFolder = @"C:\Windows";

        private static HunterWindowInfo Window(string file, int process = 100, string title = "Window", string className = "Frame")
        {
            return new HunterWindowInfo(process, process, title, className, file, null);
        }

        private static HunterTargetResolver Resolver(FakeHunterNative? native = null, Func<string, string?>? shortcut = null, params string[] existing)
        {
            var files = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
            return new HunterTargetResolver(native ?? new FakeHunterNative(), OwnProcess, OwnFolder, WindowsFolder)
            {
                ResolveShortcut = shortcut ?? (_ => null),
                FileExists = files.Contains,
                DirectoryExists = _ => true
            };
        }

        private static ApplicationInfo Installed(string name, string folder, bool isProtected = false)
        {
            return TestData.App(name, isProtected: isProtected) with
            {
                UninstallCommand = "\"" + folder + "\\uninstall.exe\"",
                InstallLocation = folder
            };
        }

        private sealed class Rig
        {
            public FakeHunterNative Native { get; } = new();
            public FakeApplicationActions Actions { get; } = new();
            public FakeWindowPicker Picker { get; } = new();
            public FakeUninstallService Service { get; } = new();
            public InMemorySettingsStore Store { get; } = new();
            public MainWindowViewModel ViewModel { get; }
            public HunterViewModel Hunter => ViewModel.Hunter!;
            public List<ApplicationRowViewModel> Revealed { get; } = new();
            public int UninstallStarted;

            public Rig(params ApplicationInfo[] applications)
            {
                Actions.Known = applications;
                ViewModel = new MainWindowViewModel(new FakeApplicationSource(applications), Service, Store, new FakeApplicationTools(), Actions, Picker);
                ViewModel.ReloadAsync().GetAwaiter().GetResult();
                ViewModel.ConfigureHunter(new HunterTargetResolver(Native, OwnProcess, OwnFolder, WindowsFolder)
                {
                    ResolveShortcut = _ => null,
                    FileExists = _ => false,
                    DirectoryExists = _ => true
                });
                ViewModel.ApplicationRevealed += Revealed.Add;
                ViewModel.HunterUninstallStarted += () => UninstallStarted++;
            }
        }

        // ---- Matching a program file ----

        [TestMethod]
        public void A_window_of_a_program_gives_its_program_file_as_the_target()
        {
            var native = new FakeHunterNative();
            native.Points[(10, 20)] = Window(@"C:\Program Files\Example\example.exe", title: "Example - notes");
            var target = Resolver(native).FromPoint(10, 20);

            Assert.AreEqual(HunterTargetKind.Program, target.Kind);
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Example\example.exe" }, target.Paths.ToList());
            Assert.AreEqual("example.exe", target.Label);
        }

        [TestMethod]
        public async Task The_program_file_of_a_window_selects_the_installed_application_that_owns_its_folder()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"), Installed("Beta", @"C:\Program Files\Beta"));
            rig.Native.Points[(5, 5)] = Window(@"C:\Program Files\Beta\bin\beta.exe");

            await rig.Hunter.HuntPointAsync(5, 5);

            Assert.AreEqual(HunterStatusKind.Success, rig.Hunter.StatusKind);
            Assert.AreEqual("Beta", ((ApplicationRowViewModel)rig.ViewModel.SelectedEntry!).Name);
            Assert.AreEqual(1, rig.Revealed.Count);
            Assert.AreEqual("Beta", rig.Revealed[0].Name);
            CollectionAssert.AreEqual(new[] { "Beta" }, rig.Hunter.Matches.Select(x => x.Name).ToList());
            StringAssert.Contains(rig.Hunter.StatusText, "Beta");
            Assert.AreEqual(0, rig.UninstallStarted, "finding an application removes nothing");
        }

        [TestMethod]
        public async Task A_program_without_an_installed_application_says_so_in_plain_words()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));
            rig.Native.Points[(5, 5)] = Window(@"D:\Portable\Tool\tool.exe");

            await rig.Hunter.HuntPointAsync(5, 5);

            Assert.AreEqual(HunterStatusKind.Caution, rig.Hunter.StatusKind);
            Assert.AreEqual(string.Format(Strings.Hunter_NoMatch, "tool.exe"), rig.Hunter.StatusText);
            Assert.AreEqual(0, rig.Hunter.Matches.Count);
            Assert.IsFalse(rig.Hunter.CanUninstall);
            Assert.IsNull(rig.ViewModel.SelectedEntry, "the selection did not change");
            Assert.AreEqual(0, rig.Revealed.Count);
        }

        [TestMethod]
        public async Task An_application_that_a_filter_hides_is_named_and_the_list_stays_as_it_is()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"), Installed("Beta", @"C:\Program Files\Beta"));
            rig.ViewModel.SearchText = "Alpha";
            Assert.AreEqual(1, rig.ViewModel.VisibleRows.Count);
            rig.Native.Points[(5, 5)] = Window(@"C:\Program Files\Beta\beta.exe");

            await rig.Hunter.HuntPointAsync(5, 5);

            Assert.AreEqual(HunterStatusKind.Caution, rig.Hunter.StatusKind);
            Assert.AreEqual(string.Format(Strings.Hunter_Hidden, "Beta"), rig.Hunter.StatusText);
            Assert.AreEqual(1, rig.ViewModel.VisibleRows.Count);
            Assert.IsFalse(rig.Hunter.CanUninstall, "an application that the list hides is not removed from the Hunter");
        }

        // ---- Own windows and windows of the shell ----

        [TestMethod]
        public void A_window_of_this_program_is_ignored_with_a_message()
        {
            var native = new FakeHunterNative();
            native.Points[(1, 1)] = Window(@"C:\Tools\BCU\BCU.exe", OwnProcess);
            native.Points[(2, 2)] = Window(@"C:\Tools\BCU\BCU-console.exe", 77);

            var byProcess = Resolver(native).FromPoint(1, 1);
            var byFolder = Resolver(native).FromPoint(2, 2);

            Assert.AreEqual(HunterTargetKind.OwnProgram, byProcess.Kind);
            Assert.AreEqual(HunterTargetKind.OwnProgram, byFolder.Kind);
            Assert.AreEqual(Strings.Hunter_OwnWindow, byProcess.Message);
            Assert.AreEqual(0, byProcess.Paths.Count);
        }

        [TestMethod]
        public void The_desktop_the_task_bar_and_the_file_manager_are_not_applications()
        {
            var native = new FakeHunterNative();
            native.Points[(1, 1)] = new HunterWindowInfo(1, 900, "Program Manager", "Progman", @"C:\Windows\explorer.exe", null);
            native.Points[(2, 2)] = new HunterWindowInfo(2, 900, "", "Shell_TrayWnd", null, "Access is denied");
            native.Points[(3, 3)] = Window(@"C:\Windows\explorer.exe", 900, "Documents", "CabinetWClass");
            native.Points[(4, 4)] = Window(@"C:\Windows\SystemApps\Microsoft.Windows.Search_x\SearchHost.exe", 901);

            foreach (var point in new[] { 1, 2, 3, 4 })
            {
                var target = Resolver(native).FromPoint(point, point);
                Assert.AreEqual(HunterTargetKind.SystemShell, target.Kind, "point " + point);
                Assert.AreEqual(Strings.Hunter_ShellWindow, target.Message);
            }
        }

        [TestMethod]
        public void A_program_of_the_windows_folder_that_is_not_the_shell_is_a_normal_target()
        {
            var native = new FakeHunterNative();
            native.Points[(1, 1)] = Window(@"C:\Windows\System32\mspaint.exe");

            Assert.AreEqual(HunterTargetKind.Program, Resolver(native).FromPoint(1, 1).Kind);
        }

        [TestMethod]
        public void A_window_whose_program_file_cannot_be_read_gives_the_reason()
        {
            var native = new FakeHunterNative();
            native.Points[(1, 1)] = new HunterWindowInfo(1, 300, "Admin tool", "Frame", null, "Access is denied");

            var target = Resolver(native).FromPoint(1, 1);

            Assert.AreEqual(HunterTargetKind.Unreadable, target.Kind);
            Assert.AreEqual(string.Format(Strings.Hunter_Unreadable, "Admin tool", "Access is denied"), target.Message);
        }

        [TestMethod]
        public void A_point_with_no_window_and_a_failed_call_give_their_own_messages()
        {
            var native = new FakeHunterNative();
            var none = Resolver(native).FromPoint(9, 9);
            Assert.AreEqual(HunterTargetKind.NoWindow, none.Kind);
            Assert.AreEqual(Strings.Hunter_NoWindow, none.Message);

            native.Failure = new HunterNativeException("The call failed");
            var failed = Resolver(native).FromPoint(9, 9);
            Assert.AreEqual(HunterTargetKind.Failed, failed.Kind);
            Assert.AreEqual(string.Format(Strings.Hunter_Failed, "The call failed"), failed.Message);
        }

        [TestMethod]
        public async Task The_view_model_shows_each_ignored_target_as_a_message_and_looks_up_nothing()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));
            rig.Native.Points[(1, 1)] = Window(@"C:\Tools\BCU\BCU.exe", OwnProcess);
            rig.Native.Points[(2, 2)] = new HunterWindowInfo(2, 900, "Program Manager", "Progman", @"C:\Windows\explorer.exe", null);

            await rig.Hunter.HuntPointAsync(1, 1);
            Assert.AreEqual(Strings.Hunter_OwnWindow, rig.Hunter.StatusText);
            Assert.AreEqual(HunterStatusKind.Caution, rig.Hunter.StatusKind);

            await rig.Hunter.HuntPointAsync(2, 2);
            Assert.AreEqual(Strings.Hunter_ShellWindow, rig.Hunter.StatusText);

            await rig.Hunter.HuntPointAsync(3, 3);
            Assert.AreEqual(Strings.Hunter_NoWindow, rig.Hunter.StatusText);

            rig.Native.Failure = new HunterNativeException("No answer");
            await rig.Hunter.HuntPointAsync(4, 4);
            Assert.AreEqual(HunterStatusKind.Critical, rig.Hunter.StatusKind);

            Assert.AreEqual(0, rig.Actions.Lookups.Count, "an ignored target starts no lookup");
        }

        // ---- Dropped files ----

        [TestMethod]
        public void A_dropped_shortcut_stands_for_its_target_and_a_folder_and_a_program_file_are_used_as_they_are()
        {
            const string link = @"C:\Users\Public\Desktop\Example.lnk";
            var resolver = Resolver(null, path => path == link ? @"C:\Program Files\Example\example.exe" : null, link);

            var shortcut = resolver.FromPaths(new[] { link });
            Assert.AreEqual(HunterTargetKind.Program, shortcut.Kind);
            CollectionAssert.AreEqual(new[] { @"C:\Program Files\Example\example.exe" }, shortcut.Paths.ToList());

            var file = resolver.FromPaths(new[] { @"D:\Portable\Tool\tool.exe" });
            CollectionAssert.AreEqual(new[] { @"D:\Portable\Tool\tool.exe" }, file.Paths.ToList());

            var folder = resolver.FromPaths(new[] { @"D:\Portable\Tool" });
            CollectionAssert.AreEqual(new[] { @"D:\Portable\Tool" }, folder.Paths.ToList());
        }

        [TestMethod]
        public void A_shortcut_with_no_target_and_a_drop_of_this_program_give_messages()
        {
            const string link = @"C:\Users\Public\Desktop\Broken.lnk";
            var resolver = Resolver(null, _ => null, link);

            var broken = resolver.FromPaths(new[] { link });
            Assert.AreEqual(HunterTargetKind.Failed, broken.Kind);
            Assert.AreEqual(string.Format(Strings.Hunter_ShortcutNoTarget, "Broken.lnk"), broken.Message);

            var own = resolver.FromPaths(new[] { @"C:\Tools\BCU\BCU.exe" });
            Assert.AreEqual(HunterTargetKind.OwnProgram, own.Kind);

            Assert.AreEqual(HunterTargetKind.Failed, resolver.FromPaths(Array.Empty<string>()).Kind);
        }

        [TestMethod]
        public async Task A_dropped_program_file_selects_its_application()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));

            await rig.Hunter.HuntPathsAsync(new[] { @"C:\Program Files\Alpha\alpha.exe" });

            Assert.AreEqual("Alpha", ((ApplicationRowViewModel)rig.ViewModel.SelectedEntry!).Name);
        }

        // ---- Protected applications and the uninstall command ----

        [TestMethod]
        public async Task A_protected_application_is_shown_with_a_note_and_the_uninstall_flow_blocks_it()
        {
            var rig = new Rig(Installed("Core", @"C:\Program Files\Core", isProtected: true));
            rig.Native.Points[(1, 1)] = Window(@"C:\Program Files\Core\core.exe");

            // The list hides protected applications by default, and the Hunter says so
            await rig.Hunter.HuntPointAsync(1, 1);
            Assert.AreEqual(string.Format(Strings.Hunter_Hidden, "Core"), rig.Hunter.StatusText);

            rig.ViewModel.ShowProtected = true;
            await rig.Hunter.HuntPointAsync(1, 1);

            Assert.AreEqual("Core", ((ApplicationRowViewModel)rig.ViewModel.SelectedEntry!).Name);
            StringAssert.Contains(rig.Hunter.StatusText, string.Format(Strings.Hunter_Protected, "Core"));

            rig.Hunter.UninstallCommand.Execute(null);

            Assert.IsTrue(rig.ViewModel.Flow.IsOpen);
            Assert.IsTrue(rig.ViewModel.Flow.PlanRows.All(x => !x.WillRun), "the plan skips the protected application");
        }

        [TestMethod]
        public async Task The_uninstall_command_opens_the_normal_confirmation_and_removes_nothing()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));
            Assert.IsFalse(rig.Hunter.UninstallCommand.CanExecute(null), "nothing is found yet");
            rig.Native.Points[(1, 1)] = Window(@"C:\Program Files\Alpha\alpha.exe");

            await rig.Hunter.HuntPointAsync(1, 1);
            Assert.IsTrue(rig.Hunter.UninstallCommand.CanExecute(null));
            rig.Hunter.UninstallCommand.Execute(null);

            Assert.IsTrue(rig.ViewModel.Flow.IsOpen);
            Assert.AreEqual(1, rig.UninstallStarted);
            Assert.AreEqual(0, rig.Service.Runs.Count, "the user has to confirm in the flow first");
        }

        [TestMethod]
        public async Task A_new_hunt_clears_the_applications_of_the_one_before()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));
            rig.Native.Points[(1, 1)] = Window(@"C:\Program Files\Alpha\alpha.exe");
            await rig.Hunter.HuntPointAsync(1, 1);
            Assert.IsTrue(rig.Hunter.CanUninstall);

            await rig.Hunter.HuntPointAsync(8, 8);

            Assert.IsFalse(rig.Hunter.CanUninstall);
            Assert.AreEqual(0, rig.Hunter.Matches.Count);
        }

        // ---- Time limits ----

        [TestMethod]
        public async Task A_lookup_that_does_not_end_is_stopped_by_cancel_and_says_so()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));
            rig.Actions.LookupGate = new TaskCompletionSource<bool>();
            rig.Native.Points[(1, 1)] = Window(@"C:\Program Files\Alpha\alpha.exe");

            var hunt = rig.Hunter.HuntPointAsync(1, 1);
            Assert.IsTrue(rig.Hunter.IsBusy);
            Assert.IsFalse(rig.Hunter.PickFromListCommand.CanExecute(null), "no second hunt starts while one runs");

            rig.Hunter.Cancel();
            await hunt.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.IsFalse(rig.Hunter.IsBusy);
            Assert.AreEqual(Strings.Hunter_Timeout, rig.Hunter.StatusText);
            Assert.AreEqual(HunterStatusKind.Caution, rig.Hunter.StatusKind);
        }

        // ---- Keyboard way ----

        [TestMethod]
        public async Task The_list_of_windows_picks_a_window_without_the_pointer()
        {
            var rig = new Rig(Installed("Notepad++", @"C:\Program Files\Notepad++"), Installed("Alpha", @"C:\Program Files\Alpha"));
            var asked = 0;
            rig.Hunter.ListRequested += () => asked++;
            Assert.IsTrue(rig.Hunter.PickFromListCommand.CanExecute(null));
            rig.Hunter.PickFromListCommand.Execute(null);
            Assert.AreEqual(1, asked);

            var list = new HunterWindowListViewModel(rig.Picker);
            OpenWindowInfo? picked = null;
            list.Picked += x => picked = x;
            await list.LoadAsync();
            Assert.IsTrue(list.Windows.Count > 0);
            Assert.IsFalse(list.SelectCommand.CanExecute(null), "no window is selected yet");

            list.Selected = list.Windows.Single(x => x.Title.Contains("Notepad++"));
            list.SelectCommand.Execute(null);
            Assert.IsNotNull(picked);

            await rig.Hunter.HuntWindowAsync(picked!);

            Assert.AreEqual("Notepad++", ((ApplicationRowViewModel)rig.ViewModel.SelectedEntry!).Name);
        }

        [TestMethod]
        public async Task The_list_of_windows_reports_a_failed_read_and_a_read_that_does_not_end()
        {
            var failing = new HunterWindowListViewModel(new ThrowingPicker());
            await failing.LoadAsync();
            Assert.IsTrue(failing.HasMessage);
            StringAssert.Contains(failing.Message, "read failed");
            Assert.AreEqual(0, failing.Windows.Count);
            Assert.IsFalse(failing.HasNoWindows, "the message explains the empty list");

            var empty = new HunterWindowListViewModel(new FakeWindowPicker(Array.Empty<OpenWindowInfo>()));
            await empty.LoadAsync();
            Assert.IsTrue(empty.HasNoWindows);
        }

        private sealed class ThrowingPicker : IWindowPicker
        {
            public IReadOnlyList<OpenWindowInfo> ListWindows() => throw new InvalidOperationException("read failed");
        }

        // ---- The place of the window ----

        [TestMethod]
        public void The_place_is_saved_and_read_again_by_the_next_start()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));
            Assert.IsNull(rig.ViewModel.HunterLeft);

            rig.ViewModel.SetHunterPlace(1500, 80);

            Assert.AreEqual(1500, rig.Store.Load().HunterLeft);
            Assert.AreEqual(80, rig.Store.Load().HunterTop);
            var next = new MainWindowViewModel(new FakeApplicationSource(), null, rig.Store);
            Assert.AreEqual(1500, next.HunterLeft);
            Assert.AreEqual(80, next.HunterTop);
        }

        [TestMethod]
        public void A_place_that_is_not_a_pair_of_numbers_keeps_the_place_that_was_saved()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));
            rig.ViewModel.SetHunterPlace(1500, 80);

            rig.ViewModel.SetHunterPlace(double.NaN, 5);
            rig.ViewModel.SetHunterPlace(10, double.PositiveInfinity);

            Assert.AreEqual(1500, rig.ViewModel.HunterLeft);
            Assert.AreEqual(80, rig.ViewModel.HunterTop);
        }

        [TestMethod]
        public void The_saved_place_is_used_only_when_a_screen_shows_it()
        {
            var screens = new[] { new ScreenArea(new PixelRect(0, 0, 1920, 1040), 1) };
            var size = new Size(380, 200);

            Assert.AreEqual(new PixelPoint(1500, 80), WindowPlacement.ResolvePosition(1500, 80, size, screens));
            Assert.IsNull(WindowPlacement.ResolvePosition(5000, 80, size, screens), "a screen that was removed");
            Assert.IsNull(WindowPlacement.ResolvePosition(null, null, size, screens));
            Assert.IsNull(WindowPlacement.ResolvePosition(1500, null, size, screens));
            Assert.AreEqual(new PixelPoint(1500, 80), WindowPlacement.ResolvePosition(1500, 80, size, null), "a run with no list of screens");
        }

        [TestMethod]
        public void The_settings_file_keeps_the_place_and_drops_a_half_pair()
        {
            var saved = new AppSettings { HunterLeft = 100, HunterTop = 200 }.Sanitized();
            Assert.AreEqual(100, saved.HunterLeft);
            Assert.AreEqual(200, saved.HunterTop);

            var half = new AppSettings { HunterLeft = 100 }.Sanitized();
            Assert.IsNull(half.HunterLeft);
            Assert.IsNull(half.HunterTop);

            var bad = new AppSettings { HunterLeft = double.NaN, HunterTop = 1 }.Sanitized();
            Assert.IsNull(bad.HunterLeft);
        }

        [TestMethod]
        public void A_window_that_has_no_hunter_keeps_the_command_disabled()
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource());

            Assert.IsFalse(viewModel.HasHunter);
            Assert.IsFalse(viewModel.ToggleHunterCommand.CanExecute(null));
            viewModel.IsHunterOpen = true;
            Assert.IsFalse(viewModel.IsHunterOpen);
        }

        [TestMethod]
        public void The_command_opens_and_closes_the_hunter()
        {
            var rig = new Rig(Installed("Alpha", @"C:\Program Files\Alpha"));

            rig.ViewModel.ToggleHunterCommand.Execute(null);
            Assert.IsTrue(rig.ViewModel.IsHunterOpen);
            Assert.IsTrue(rig.Hunter.IsOpen);

            rig.ViewModel.ToggleHunterCommand.Execute(null);
            Assert.IsFalse(rig.ViewModel.IsHunterOpen);
            Assert.IsFalse(rig.Hunter.IsOpen);
        }

        // ---- Own use of the engine matching ----

        [TestMethod]
        public async Task The_engine_matches_the_program_file_of_a_window_to_a_listed_application()
        {
            var folder = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-hunter", Guid.NewGuid().ToString("N"), "Listed App");
            try
            {
                Directory.CreateDirectory(Path.Combine(folder, "bin"));
                var program = Path.Combine(folder, "bin", "listed.exe");
                File.WriteAllBytes(program, new byte[] { 0x4D, 0x5A });
                var entry = new UninstallTools.ApplicationUninstallerEntry { DisplayName = "Listed App", InstallLocation = folder, UninstallString = "\"" + Path.Combine(folder, "unins.exe") + "\"" };
                var session = new EngineSession();
                session.SetScan(new[] { "scan-0" }, new[] { entry }, Array.Empty<UninstallTools.Factory.FactoryFailure>());
                var actions = new EngineApplicationActions(session, new ActionSeams());

                var native = new FakeHunterNative();
                native.Points[(1, 1)] = Window(program);
                var target = Resolver(native).FromPoint(1, 1);
                Assert.AreEqual(HunterTargetKind.Program, target.Kind);
                var found = await actions.FindInstalledApplicationsAsync(target.Paths, CancellationToken.None);

                Assert.AreEqual(1, found.Applications.Count);
                Assert.AreEqual("Listed App", found.Applications[0].Name);
                Assert.AreEqual("scan-0", found.Applications[0].Id);

                var none = await actions.FindInstalledApplicationsAsync(new[] { Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-hunter", "unlisted.exe") }, CancellationToken.None);
                Assert.AreEqual(0, none.Applications.Count);
            }
            finally
            {
                var root = Path.GetDirectoryName(folder)!;
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
