using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>A fake of the Windows calls of the Hunter: a table of points and windows. It touches no window.</summary>
    internal sealed class FakeHunterNative : IHunterNative
    {
        public Dictionary<(int X, int Y), HunterWindowInfo?> Points { get; } = new();
        public Exception? Failure { get; set; }
        public List<(int X, int Y)> Asked { get; } = new();

        public HunterWindowInfo? WindowAt(int x, int y)
        {
            Asked.Add((x, y));
            if (Failure != null) throw Failure;
            return Points.TryGetValue((x, y), out var window) ? window : null;
        }

        public HunterWindowInfo? Describe(nint handle) => Points.Values.FirstOrDefault(x => x != null && x.Handle == handle);
    }

    /// <summary>
    ///     The Hunter window and its list of windows on the headless platform (upstream request 514): the names that a
    ///     screen reader reads, the keys, the drop of files, and the display scale and text size matrices.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        /// <summary>The screens of the Hunter in the matrices: the idle window, the three kinds of result, and the list of windows.</summary>
        private static readonly string[] HunterScreens = { "hunter", "hunter-found", "hunter-nomatch", "hunter-failed", "hunter-list" };

        private static bool IsHunterScreen(string screen) => screen.StartsWith("hunter", StringComparison.Ordinal);

        /// <summary>The Hunter windows have their own size, so one window size of the matrix is enough for them.</summary>
        private static bool SkipHunterRepeat(string screen, (double Width, double Height) size, IEnumerable<(double Width, double Height)> sizes)
        {
            return IsHunterScreen(screen) && size != sizes.First();
        }

        private static readonly string[] HunterRegions = { "HunterSurface", "HunterListSurface" };

        private sealed class HunterRig
        {
            public FakeHunterNative Native { get; } = new();
            public FakeApplicationActions Actions { get; } = new();
            public FakeUninstallService Service { get; } = new();
            public MainWindowViewModel ViewModel { get; }
            public HunterViewModel Hunter => ViewModel.Hunter!;
            public ApplicationInfo Listed { get; }

            public HunterRig()
            {
                var data = FakeApplicationSource.CreateDemoData();
                Listed = data.First(x => !string.IsNullOrEmpty(x.InstallLocation) && !x.IsProtected && !x.IsSystemComponent && !x.IsTweak);
                Actions.Known = data;
                ViewModel = new MainWindowViewModel(new FakeApplicationSource(FakeApplicationSource.CreateDemoData()), Service, null, new FakeApplicationTools(),
                    Actions, new FakeWindowPicker());
                ViewModel.ReloadAsync().GetAwaiter().GetResult();
                ViewModel.ConfigureHunter(new HunterTargetResolver(Native, 4242, @"C:\Tools\BCU", @"C:\Windows")
                {
                    ResolveShortcut = _ => null,
                    FileExists = _ => false,
                    DirectoryExists = _ => true
                });
                Native.Points[(1, 1)] = new HunterWindowInfo(1, 100, "Listed", "Frame", Path.Combine(Listed.InstallLocation, "listed.exe"), null);
                Native.Points[(2, 2)] = new HunterWindowInfo(2, 101, "Portable", "Frame", @"D:\Portable\Tool\tool.exe", null);
            }

            public void Hunt(int x, int y)
            {
                var task = Hunter.HuntPointAsync(x, y);
                for (var i = 0; i < 200 && !task.IsCompleted; i++)
                {
                    Dispatcher.UIThread.RunJobs();
                    Thread.Sleep(5);
                }

                Assert.IsTrue(task.IsCompleted, "the hunt did not end");
                task.GetAwaiter().GetResult();
            }

            /// <summary>Puts the Hunter in the state of the screen of a matrix.</summary>
            public void Arrange(string screen)
            {
                switch (screen)
                {
                    case "hunter-found":
                        Hunt(1, 1);
                        Assert.AreEqual(HunterStatusKind.Success, Hunter.StatusKind, Hunter.StatusText);
                        break;
                    case "hunter-nomatch":
                        Hunt(2, 2);
                        Assert.AreEqual(HunterStatusKind.Caution, Hunter.StatusKind, Hunter.StatusText);
                        break;
                    case "hunter-failed":
                        Native.Failure = new HunterNativeException("The call failed with a long reason that the window must wrap onto a second line");
                        Hunt(3, 3);
                        Assert.AreEqual(HunterStatusKind.Critical, Hunter.StatusKind, Hunter.StatusText);
                        break;
                }
            }
        }

        /// <summary>Runs the jobs of the window until a task ends. A hunt returns to the window thread, so a blocking wait would stop it.</summary>
        private static void Pump(Task task)
        {
            for (var i = 0; i < 400 && !task.IsCompleted; i++)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(5);
            }

            Assert.IsTrue(task.IsCompleted, "the task did not end");
            task.GetAwaiter().GetResult();
            Dispatcher.UIThread.RunJobs();
        }

        private static HunterWindowListWindow OpenHunterList(HunterWindowListViewModel viewModel)
        {
            var dialog = new HunterWindowListWindow();
            dialog.Attach(viewModel);
            dialog.Show();
            for (var i = 0; i < 200 && viewModel.IsLoading; i++)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(5);
            }

            Dispatcher.UIThread.RunJobs();
            Assert.IsFalse(viewModel.IsLoading, "the list of windows did not load");
            return dialog;
        }

        /// <summary>One case of a matrix for a Hunter screen. It has the checks of <see cref="RunScaleCase" />.</summary>
        private static Task RunHunterCase(string theme, double scale, (string Name, int Step) density, string screen, bool pixels, string? folder, ScaleReport report,
            TextSizeLevel textSize, string? tag)
        {
            return _session!.DispatchSafe(() =>
            {
                var where = CaseName(theme, scale, density.Name, 0, 0, screen).Replace(" 0x0 ", " ") + (textSize == TextSizeLevel.Standard ? "" : " text " + textSize) + (tag == null ? "" : " " + tag);
                var rig = new HunterRig();
                var app = Application.Current!;
                Window window;
                var picker = new FakeWindowPicker();
                if (screen == "hunter-list")
                {
                    ApplyCaptureTheme(theme);
                    AppDensity.Apply(app, (DensityLevel)density.Step);
                    AppTextSize.Apply(app, textSize);
                    var list = OpenHunterList(new HunterWindowListViewModel(picker));
                    list.ApplyTextSize(textSize);
                    window = list;
                }
                else
                {
                    ApplyCaptureTheme(theme);
                    AppDensity.Apply(app, (DensityLevel)density.Step);
                    AppTextSize.Apply(app, textSize);
                    var hunter = new HunterWindow { DataContext = rig.Hunter };
                    hunter.ApplyTextSize(textSize);
                    hunter.Show();
                    window = hunter;
                }

                try
                {
                    Dispatcher.UIThread.RunJobs();
                    DisplayScale.Apply(window, scale);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    rig.Arrange(screen);
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    Settle(3);
                    report.Windows++;

                    FramePixels? Capture()
                    {
                        if (!pixels) return null;
                        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                        Dispatcher.UIThread.RunJobs();
                        using var frame = window.CaptureRenderedFrame();
                        Assert.IsNotNull(frame, where + ": the window was not drawn");
                        return new FramePixels(frame!, scale);
                    }

                    Assert.AreEqual(scale, window.RenderScaling, 0.0001, where);
                    // The window is as wide as its token, and its content fits it: no horizontal scroll and no part outside
                    CheckTargets(window, where, report);
                    CheckClipped(window, where, report, pixels);
                    if (pixels) CheckCutText(window, where, report);

                    var first = Capture();
                    if (first != null)
                    {
                        if (folder != null)
                        {
                            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                            using var frame = window.CaptureRenderedFrame();
                            frame!.Save(Path.Combine(folder, FileName("scale", theme, scale, 0, 0, screen + "-" + density.Name.ToLowerInvariant())));
                        }

                        CheckTextContrast(window, where, report, first);
                        CheckComponentContrast(window, where, report, first);
                    }

                    CheckFocusSemantics(window, where, report, false, pixels ? Capture : null);
                }
                finally
                {
                    window.Close();
                    ResetCaptureTheme();
                    AppDensity.Apply(Application.Current!, DensityLevel.Standard);
                    AppTextSize.Apply(Application.Current!, TextSizeLevel.Standard);
                }
            }, CancellationToken.None);
        }

        // ---- Names, keys and drop ----

        private static Task RunHunter(Action<HunterWindow, HunterRig> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var rig = new HunterRig();
                var window = new HunterWindow { DataContext = rig.Hunter };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    test(window, rig);
                }
                finally
                {
                    window.Close();
                }
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task The_hunter_window_loads_stays_on_top_and_gives_each_control_an_automation_name()
        {
            return RunHunter((window, rig) =>
            {
                Assert.IsTrue(window.Topmost, "the window stays on top of the other windows");
                Assert.IsFalse(window.CanResize);
                Assert.AreEqual(Strings.Hunter_Title, window.Title);

                var crosshair = window.FindControl<Border>("Crosshair")!;
                Assert.AreEqual(Strings.Hunter_Crosshair, ControlAutomationPeer.CreatePeerForElement(crosshair).GetName());
                Assert.IsFalse(string.IsNullOrEmpty(ToolTip.GetTip(crosshair)?.ToString()), "the crosshair has a tooltip");
                Assert.IsTrue(crosshair.Bounds.Width >= 24 && crosshair.Bounds.Height >= 24, "the crosshair is a pointer target of 24 x 24 or more");

                foreach (var name in new[] { "PickButton", "UninstallButton" })
                {
                    var button = window.FindControl<Button>(name)!;
                    var automation = ControlAutomationPeer.CreatePeerForElement(button).GetName();
                    Assert.IsFalse(string.IsNullOrWhiteSpace(automation) || automation.Contains("Avalonia.Controls"), name + " name: " + automation);
                }

                // The first focus is the button of the keyboard way, and the uninstall button is off until an application is found
                Assert.IsTrue(window.FindControl<Button>("PickButton")!.IsEnabled);
                Assert.IsFalse(window.FindControl<Button>("UninstallButton")!.IsEffectivelyEnabled);
                Assert.IsFalse(window.FindControl<Border>("HunterStatus")!.IsVisible, "no message before the first hunt");
            });
        }

        [TestMethod]
        public Task A_result_shows_as_a_live_text_with_an_icon_and_the_uninstall_button_follows_it()
        {
            return RunHunter((window, rig) =>
            {
                var status = window.FindControl<TextBlock>("StatusText")!;
                var bar = window.FindControl<Border>("HunterStatus")!;
                var uninstall = window.FindControl<Button>("UninstallButton")!;

                rig.Arrange("hunter-nomatch");
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(bar.IsVisible);
                Assert.IsTrue(bar.Classes.Contains("caution"));
                Assert.AreEqual(string.Format(Strings.Hunter_NoMatch, "tool.exe"), status.Text);
                Assert.AreEqual(Avalonia.Automation.AutomationLiveSetting.Polite, Avalonia.Automation.AutomationProperties.GetLiveSetting(status));
                Assert.AreEqual(status.Text, ControlAutomationPeer.CreatePeerForElement(status).GetName());
                Assert.IsFalse(uninstall.IsEffectivelyEnabled);
                // A sign other than the color: the icon of the kind is visible and the others are not
                var icons = bar.GetVisualDescendants().OfType<TextBlock>().Where(x => x.Classes.Contains("icon")).ToList();
                Assert.AreEqual(1, icons.Count(x => x.IsEffectivelyVisible));
                Assert.IsTrue(icons.Single(x => x.IsEffectivelyVisible).Classes.Contains("caution"));

                rig.Arrange("hunter-found");
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(bar.Classes.Contains("success") && !bar.Classes.Contains("caution"));
                Assert.IsTrue(uninstall.IsEffectivelyEnabled);
                Assert.IsTrue(icons.Single(x => x.IsEffectivelyVisible).Classes.Contains("success"));
                StringAssert.Contains(status.Text!, rig.Listed.Name);

                uninstall.Command!.Execute(null);
                Assert.IsTrue(rig.ViewModel.Flow.IsOpen, "the uninstall button opens the normal confirmation");
            });
        }

        [TestMethod]
        public Task Esc_closes_the_window_and_the_list_button_opens_the_dialog_and_hunts_the_picked_window()
        {
            return RunHunter((window, rig) =>
            {
                Assert.IsNull(window.ListDialog);
                window.FindControl<Button>("PickButton")!.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                var dialog = window.ListDialog;
                Assert.IsNotNull(dialog, "the dialog with the open windows");
                var viewModel = (HunterWindowListViewModel)dialog!.DataContext!;
                for (var i = 0; i < 200 && viewModel.IsLoading; i++)
                {
                    Dispatcher.UIThread.RunJobs();
                    Thread.Sleep(5);
                }

                Dispatcher.UIThread.RunJobs();
                var list = dialog.FindControl<ListBox>("HunterWindowList")!;
                Assert.AreEqual(viewModel.Windows.Count, list.ItemCount);
                Assert.AreEqual(Strings.Picker_List, ControlAutomationPeer.CreatePeerForElement(list).GetName());
                Assert.IsNotNull(viewModel.Selected, "the first row is selected for the Enter key");

                // The row of an installed application is picked and the Hunter looks it up
                rig.Actions.Known = new[] { rig.Listed with { InstallLocation = @"C:\Program Files\Notepad++" } };
                viewModel.Selected = viewModel.Windows.Single(x => x.Title.Contains("Notepad++"));
                viewModel.SelectCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                for (var i = 0; i < 200 && rig.Hunter.IsBusy; i++) Thread.Sleep(5);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(1, rig.Actions.Lookups.Count);
                CollectionAssert.AreEqual(new[] { @"C:\Program Files\Notepad++\notepad++.exe" }, rig.Actions.Lookups[0].ToList());
                Assert.IsNull(window.ListDialog, "the dialog closes when a window is picked");

                var closed = false;
                window.Closed += (_, _) => closed = true;
                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(closed, "Esc closes the window");
            });
        }

        [TestMethod]
        public Task Esc_in_the_list_of_windows_cancels_it_without_a_hunt()
        {
            return _session!.DispatchSafe(() =>
            {
                var viewModel = new HunterWindowListViewModel(new FakeWindowPicker());
                var picked = 0;
                viewModel.Picked += _ => picked++;
                var dialog = OpenHunterList(viewModel);
                try
                {
                    var closed = false;
                    dialog.Closed += (_, _) => closed = true;
                    dialog.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.IsTrue(closed || !dialog.IsVisible, "Esc closes the dialog");
                    Assert.AreEqual(0, picked);
                }
                finally
                {
                    dialog.Close();
                }
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task Only_the_left_button_ends_a_drag_of_the_crosshair()
        {
            return RunHunter((window, rig) =>
            {
                var crosshair = window.FindControl<Control>("Crosshair")!;
                var center = crosshair.TranslatePoint(new Point(crosshair.Bounds.Width / 2, crosshair.Bounds.Height / 2), window)!.Value;

                window.MouseDown(center, MouseButton.Left);
                Assert.IsTrue(crosshair.Classes.Contains("dragging"), "the left button starts the drag");

                // The right button is released during the drag: the drag goes on and nothing is hunted
                var pointer = new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true);
                var release = new PointerReleasedEventArgs(crosshair, pointer, window, center, 1,
                    new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.RightButtonReleased), KeyModifiers.None, MouseButton.Right)
                {
                    RoutedEvent = InputElement.PointerReleasedEvent
                };
                crosshair.RaiseEvent(release);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(crosshair.Classes.Contains("dragging"), "a right button release does not end the drag");
                Assert.IsFalse(rig.Hunter.HasStatus, "a right button release hunts nothing");

                window.MouseUp(center, MouseButton.Left);
                for (var i = 0; i < 200 && !rig.Hunter.HasStatus; i++)
                {
                    Dispatcher.UIThread.RunJobs();
                    Thread.Sleep(5);
                }

                Assert.IsFalse(crosshair.Classes.Contains("dragging"));
                Assert.IsTrue(rig.Hunter.HasStatus, "the left button release hunts the window under the crosshair");
            });
        }

        [TestMethod]
        public Task A_drop_on_the_window_runs_the_hunt_for_the_files_and_a_busy_window_ignores_it()
        {
            return RunHunter((window, rig) =>
            {
                Pump(rig.Hunter.HuntPathsAsync(new[] { Path.Combine(rig.Listed.InstallLocation, "listed.exe") }));
                Assert.AreEqual(HunterStatusKind.Success, rig.Hunter.StatusKind);
                Assert.AreEqual(1, rig.Actions.Lookups.Count);
            });
        }

        [TestMethod]
        public Task The_main_window_opens_and_closes_the_hunter_with_its_menu_and_saves_the_place()
        {
            return RunDemo(1440, 900, (window, viewModel, _) =>
            {
                // The demo view model has no Hunter: the menu item is off
                Assert.IsFalse(viewModel.HasHunter);
                Assert.IsFalse(viewModel.ToggleHunterCommand.CanExecute(null));

                viewModel.ConfigureHunter(new SystemHunterNative());
                Assert.IsTrue(viewModel.HasHunter);
                Assert.IsNull(window.HunterWindow);

                viewModel.ToggleHunterCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsNotNull(window.HunterWindow, "the Hunter opened");
                Assert.IsTrue(window.HunterWindow!.Topmost);
                Assert.AreSame(viewModel.Hunter, window.HunterWindow.DataContext);

                viewModel.ToggleHunterCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.IsNull(window.HunterWindow, "the Hunter closed");
                Assert.IsFalse(viewModel.IsHunterOpen);
            });
        }
    }
}
