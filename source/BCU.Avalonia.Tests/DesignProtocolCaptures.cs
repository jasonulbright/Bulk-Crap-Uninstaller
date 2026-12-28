using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Fluent2;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The screenshot protocol of doc/design/skill/review-checklist.md, section E. Each capture has the same
    ///     window size, data, theme and state in each run, so that two runs can be compared file by file.
    ///     File name: view-theme-scale-size-state.png.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static readonly string[] CaptureThemes = { "light", "dark", "hc-aquatic", "hc-desert" };

        /// <summary>
        ///     Writes the captures of the protocol to the folder of BCU_DESIGN_SHOTS. The uninstall flow uses the
        ///     service that changes nothing. Run it alone: dotnet test --filter Name=Capture_design_screens.
        /// </summary>
        [TestMethod]
        public async Task Capture_design_screens()
        {
            var folder = DesignCaptureSettings.Folder;
            if (folder == null) Assert.Inconclusive("Set " + DesignCaptureSettings.Variable + " to a folder to make the captures.");

            Directory.CreateDirectory(folder!);
            foreach (var theme in CaptureThemes)
            {
                await CaptureSheet(folder!, theme, 1);
                await CaptureSheet(folder!, theme, 1.5);
                await CaptureSheetOverlays(folder!, theme);

                foreach (var state in MainStates(full: true))
                    await CaptureMain(folder!, theme, 1440, 900, 1, state);
                foreach (var state in MainStates(full: false))
                {
                    await CaptureMain(folder!, theme, 1040, 560, 1, state);
                    await CaptureMain(folder!, theme, 1440, 900, 1.5, state);
                    await CaptureMain(folder!, theme, 1040, 560, 1.5, state);
                }

                // The view bar, the dialogs of the list and the options of the list, at each size and scale
                foreach (var state in ListViewStates())
                {
                    await CaptureMain(folder!, theme, 1440, 900, 1, state);
                    await CaptureMain(folder!, theme, 1040, 560, 1, state);
                    await CaptureMain(folder!, theme, 1440, 900, 1.5, state);
                    await CaptureMain(folder!, theme, 1040, 560, 1.5, state);
                }

                // The widths at which a column comes or goes: the smallest window, 16 more, and each side of a limit
                foreach (var width in new[] { 1056d, 1215d, 1216d, 1311d, 1312d, 1407d, 1408d })
                    await CaptureMain(folder!, theme, width, 560, 1, MainStates(full: false).First());

                // The density levels (DESIGN.md, section 10): Compact and Comfortable at each size and scale. Standard is the
                // capture of each state above.
                foreach (var density in new[] { (Step: 0, Name: "compact"), (Step: 2, Name: "comfortable") })
                    foreach (var state in DensityStates(density.Step, density.Name))
                    {
                        await CaptureMain(folder!, theme, 1440, 900, 1, state);
                        await CaptureMain(folder!, theme, 1040, 560, 1, state);
                        await CaptureMain(folder!, theme, 1040, 560, 1.5, state);
                    }
            }
        }

        // ---- Main window ----

        /// <param name="Actions">Changes the sample actions before the window opens, for a state that needs a gate.</param>
        private sealed record MainState(string Name, Action<MainWindow, MainWindowViewModel, FakeUninstallService> Arrange, bool Loading = false,
            Action<FakeApplicationActions>? Actions = null);

        /// <summary>The states of the density levels: the same window with another step of the density slider.</summary>
        private static IEnumerable<MainState> DensityStates(int step, string name)
        {
            foreach (var state in MainStates(full: false).Where(x => x.Name is "rest" or "row-selected" or "details-actions" or "combo-sort-open" or "dialog-confirm" or "menu-more-open"))
            {
                var inner = state;
                yield return inner with
                {
                    Name = "density-" + name + "-" + inner.Name,
                    Arrange = (window, viewModel, service) =>
                    {
                        viewModel.DensityStep = step;
                        Dispatcher.UIThread.RunJobs();
                        inner.Arrange(window, viewModel, service);
                    }
                };
            }
        }

        /// <summary>Opens the startup manager and waits for its list. The startup system is the fake.</summary>
        private static void OpenStartup(MainWindowViewModel viewModel)
        {
            viewModel.OpenStartupManagerCommand.Execute(null);
            WaitFor(((StartupManagerViewModel)viewModel.ActiveDialog!).LoadTask);
        }

        private static IEnumerable<MainState> MainStates(bool full)
        {
            yield return new MainState("rest", (_, _, _) => { });
            yield return new MainState("row-selected", (_, viewModel, _) => SelectLongRow(viewModel));
            // DF1: the actions of the details pane stay below the values and in view
            yield return new MainState("details-actions", (_, viewModel, _) =>
                viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Name == "Beacon Mail"));
            yield return new MainState("combo-sort-open", (window, _, _) => OpenCombo(window, "SortBox"));
            yield return new MainState("dialog-confirm", (_, viewModel, _) => OpenConfirm(viewModel));

            // The commands that are used less: their menu, and each dialog that they open
            yield return new MainState("menu-more-open", (window, viewModel, _) =>
            {
                SelectMsiRow(viewModel);
                Dispatcher.UIThread.RunJobs();
                var more = window.FindControl<Button>("MoreButton")!;
                more.Flyout!.ShowAt(more);
            });
            yield return new MainState("tool-modify", (_, viewModel, _) =>
            {
                SelectMsiRow(viewModel);
                viewModel.ModifyCommand.Execute(null);
            });
            yield return new MainState("tool-msi-quiet-done", (_, viewModel, _) =>
            {
                SelectMsiRow(viewModel);
                viewModel.MsiQuietUninstallCommand.Execute(null);
                WaitFor(viewModel.Dialog.StartActionAsync());
            });
            yield return new MainState("tool-properties", (_, viewModel, _) =>
            {
                SelectMsiRow(viewModel);
                viewModel.PropertiesCommand.Execute(null);
            });
            yield return new MainState("tool-properties-certificate", (_, viewModel, _) =>
            {
                SelectMsiRow(viewModel);
                viewModel.PropertiesCommand.Execute(null);
                viewModel.Dialog.PropertyPages[2].SelectCommand.Execute(null);
            });
            yield return new MainState("tool-window-picker", (_, viewModel, _) =>
            {
                viewModel.FindByWindowCommand.Execute(null);
                viewModel.Dialog.SelectedWindow = viewModel.Dialog.Windows[1];
            });
            yield return new MainState("tool-help", (_, viewModel, _) => viewModel.HelpCommand.Execute(null));
            yield return new MainState("tool-about", (_, viewModel, _) => viewModel.AboutCommand.Execute(null));
            yield return new MainState("dialog-manual-uninstall", (_, viewModel, _) =>
            {
                SelectMsiRow(viewModel);
                WaitFor(viewModel.Flow.OpenManualAsync(viewModel.ActionTargets()));
            });
            yield return new MainState("dialog-manual-uninstall-confirm", (_, viewModel, _) =>
            {
                SelectMsiRow(viewModel);
                WaitFor(viewModel.Flow.OpenManualAsync(viewModel.ActionTargets()));
                viewModel.Flow.LeftoverItems.First(x => x.CanSelect).IsChecked = true;
            });
            yield return new MainState("lookup-running", (_, viewModel, _) =>
            {
                var lookup = viewModel.FindAndOpenAsync(new[] { @"C:\Program Files\Atlas Map Studio" });
                Assert.IsFalse(lookup.IsCompleted);
            }, Actions: actions => actions.LookupGate = new TaskCompletionSource<bool>());
            if (!full) yield break;

            yield return new MainState("row-hover", (window, viewModel, _) =>
            {
                SelectLongRow(viewModel);
                Dispatcher.UIThread.RunJobs();
                SetPseudo(RowContainers(window).First(), ":pointerover");
            });
            yield return new MainState("focus-search", (window, _, _) => window.FindControl<TextBox>("SearchBox")!.Focus(NavigationMethod.Tab));
            yield return new MainState("focus-command-bar", (window, _, _) =>
                window.FindControl<Control>("CommandBar")!.GetVisualDescendants().OfType<Button>().First().Focus(NavigationMethod.Tab));
            yield return new MainState("focus-filter-pane", (window, _, _) =>
                window.GetVisualDescendants().OfType<ToggleSwitch>().First().Focus(NavigationMethod.Tab));
            yield return new MainState("focus-chip", (window, _, _) =>
                window.FindControl<ItemsControl>("ChipList")!.GetVisualDescendants().OfType<Button>().Skip(1).First().Focus(NavigationMethod.Tab));
            yield return new MainState("focus-list", (window, _, _) => RowContainers(window).Skip(1).First().Focus(NavigationMethod.Tab));
            yield return new MainState("combo-theme-open", (window, _, _) => OpenCombo(window, "ThemeBox"));
            yield return new MainState("menu-row-open", (window, viewModel, _) =>
            {
                SelectLongRow(viewModel);
                Dispatcher.UIThread.RunJobs();
                window.FindControl<ContextMenu>("RowMenu")!.Open(window.FindControl<ListBox>("ProgramList")!);
            });
            yield return new MainState("size-map", (_, viewModel, _) => viewModel.ShowSizeMap = true);
            yield return new MainState("empty", (_, viewModel, _) => viewModel.SearchText = "qqzzxx");
            yield return new MainState("loading", (_, _, _) => { }, Loading: true);
            yield return new MainState("dialog-confirm-options", (window, viewModel, _) =>
            {
                OpenConfirm(viewModel);
                Dispatcher.UIThread.RunJobs();
                window.FindControl<Expander>("OptionsExpander")!.IsExpanded = true;
            });
            yield return new MainState("dialog-progress", (_, viewModel, service) =>
            {
                service.RunGate = new TaskCompletionSource<bool>();
                OpenConfirm(viewModel);
                var run = viewModel.Flow.StartAsync();
                Assert.IsFalse(run.IsCompleted);
            });
            yield return new MainState("dialog-results-error", (_, viewModel, service) => RunToResults(viewModel, service));
            yield return new MainState("dialog-leftovers", (_, viewModel, service) =>
            {
                RunToResults(viewModel, service);
                WaitFor(viewModel.Flow.FindLeftoversAsync());
            });

            // Easy mode: the plain list, its confirmation with the one box for the leftover files, and the list of verified files
            yield return new MainState("easy-main", (_, viewModel, _) =>
            {
                viewModel.IsEasyMode = true;
                SelectLongRow(viewModel);
            });
            yield return new MainState("easy-confirm", (_, viewModel, _) => OpenEasyConfirm(viewModel));
            yield return new MainState("easy-leftovers", (_, viewModel, _) =>
            {
                OpenEasyConfirm(viewModel);
                WaitFor(viewModel.Flow.StartAsync());
            });
        }

        private static void OpenEasyConfirm(MainWindowViewModel viewModel)
        {
            viewModel.IsEasyMode = true;
            foreach (var name in new[] { "Cedar Code Editor", "Git", "Example Old Tool" })
                viewModel.VisibleRows.Single(x => x.Name == name).IsChecked = true;
            viewModel.UninstallCommand.Execute(null);
        }

        /// <summary>The states of the view bar, of the two dialogs of the list and of the options of the list.</summary>
        private static IEnumerable<MainState> ListViewStates()
        {
            yield return new MainState("view-box-open", (window, _, _) => OpenCombo(window, "QuickFilterBox"));
            yield return new MainState("view-web-browsers", (_, viewModel, _) => viewModel.ApplyQuickFilter(QuickFilter.WebBrowsers));
            yield return new MainState("view-options-menu", (window, _, _) =>
            {
                var button = window.FindControl<Button>("ViewOptionsButton")!;
                button.Focus(NavigationMethod.Tab);
                button.Flyout!.ShowAt(button);
            });
            yield return new MainState("focus-view-bar", (window, _, _) => window.FindControl<ComboBox>("QuickFilterBox")!.Focus(NavigationMethod.Tab));
            yield return new MainState("advanced-filter-active", (_, viewModel, _) => WaitFor(viewModel.SetAdvancedFilterAsync(CaptureFilter())));
            yield return new MainState("advanced-filter-timed-out", (_, viewModel, _) => WaitFor(viewModel.SetAdvancedFilterAsync(new FilterListModel
            {
                Rules = new[]
                {
                    new FilterRuleModel
                    {
                        Name = "Slow rule",
                        Conditions = new[]
                        {
                            new FilterConditionModel
                            {
                                Text = "^(?=.)(.+)+(?<=!!)!$", Comparison = FilterComparison.Regex,
                                Property = nameof(UninstallTools.ApplicationUninstallerEntry.DisplayName)
                            }
                        }
                    }
                }
            })));
            yield return new MainState("status-bar-hidden-failure", (_, viewModel, _) =>
            {
                viewModel.ShowStatusBar = false;
                WaitFor(viewModel.OpenUninstallListAsync());
            });
            yield return new MainState("toolbar-hidden-row-menu", (window, viewModel, _) =>
            {
                viewModel.ShowToolbar = false;
                SelectLongRow(viewModel);
                Dispatcher.UIThread.RunJobs();
                window.FindControl<ContextMenu>("RowMenu")!.Open(window.FindControl<ListBox>("ProgramList")!);
            });
            yield return new MainState("columns-of-the-user", (_, viewModel, _) => viewModel.SetColumns(ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Name, true, 0),
                new ColumnState(ListColumn.Publisher, true, 160),
                new ColumnState(ListColumn.Integrity, true, 144),
                new ColumnState(ListColumn.Kind, true, 160),
                new ColumnState(ListColumn.Size, true, 72),
                new ColumnState(ListColumn.ProductCode, true, 296)
            })));
            yield return new MainState("no-check-boxes", (window, viewModel, _) =>
            {
                viewModel.ShowCheckBoxes = false;
                Dispatcher.UIThread.RunJobs();
                var list = window.FindControl<ListBox>("ProgramList")!;
                foreach (var row in viewModel.VisibleRows.Take(4).Where((_, i) => i != 1))
                {
                    for (var i = 0; i < viewModel.Entries.Count; i++)
                    {
                        if (ReferenceEquals(viewModel.Entries[i], row)) list.Selection.Select(i);
                    }
                }
            });
            yield return new MainState("regions-hidden", (_, viewModel, _) =>
            {
                viewModel.ShowToolbar = false;
                viewModel.ShowSettingsPane = false;
                viewModel.ShowStatusBar = false;
            });
            yield return new MainState("details-more-values", (window, viewModel, _) =>
            {
                viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Info.ProductCode.Length > 0 && x.Info.CustomNote.Length > 0);
                Dispatcher.UIThread.RunJobs();
                var details = window.FindControl<ScrollViewer>("DetailsView")!;
                details.Offset = new Vector(0, details.Extent.Height);
            });
            yield return new MainState("dialog-startup", (_, viewModel, _) => OpenStartup(viewModel));
            yield return new MainState("dialog-startup-confirm", (_, viewModel, _) =>
            {
                OpenStartup(viewModel);
                var manager = (StartupManagerViewModel)viewModel.ActiveDialog!;
                manager.SelectedRow = manager.Rows.First(x => x.Name == "Contoso Sync");
                manager.DeleteCommand.Execute(null);
            });
            yield return new MainState("dialog-columns", (_, viewModel, _) => viewModel.OpenColumnsCommand.Execute(null));
            yield return new MainState("dialog-columns-width-not-valid", (_, viewModel, _) =>
            {
                viewModel.OpenColumnsCommand.Execute(null);
                var dialog = (ColumnChooserViewModel)viewModel.ActiveDialog!;
                dialog.Items.Single(x => x.Column == ListColumn.Kind).IsVisible = true;
                dialog.Items.Single(x => x.Column == ListColumn.Publisher).WidthText = "wide";
            });
            yield return new MainState("dialog-filter-empty", (_, viewModel, _) => viewModel.OpenAdvancedFilterCommand.Execute(null));
            yield return new MainState("dialog-filter-rules", (_, viewModel, _) =>
            {
                WaitFor(viewModel.SetAdvancedFilterAsync(CaptureFilter()));
                viewModel.OpenAdvancedFilterCommand.Execute(null);
            });
        }

        private static FilterListModel CaptureFilter()
        {
            return new FilterListModel
            {
                Rules = new[]
                {
                    new FilterRuleModel
                    {
                        Name = "Large applications of Contoso",
                        Conditions = new[]
                        {
                            new FilterConditionModel { Text = "Contoso", Comparison = FilterComparison.Contains, Property = nameof(UninstallTools.ApplicationUninstallerEntry.Publisher) },
                            new FilterConditionModel { Text = "True", Comparison = FilterComparison.Equals, Property = nameof(UninstallTools.ApplicationUninstallerEntry.SystemComponent), Invert = true }
                        }
                    },
                    new FilterRuleModel
                    {
                        Name = "No web browsers",
                        Exclude = true,
                        Conditions = new[]
                        {
                            new FilterConditionModel { Text = "True", Comparison = FilterComparison.Equals, Property = nameof(UninstallTools.ApplicationUninstallerEntry.IsWebBrowser) }
                        }
                    }
                }
            };
        }
        private static void SelectMsiRow(MainWindowViewModel viewModel)
        {
            viewModel.SelectedEntry = viewModel.VisibleRows.First(x => x.Info.ProductCode.Length > 0 && !x.Info.IsProtected);
        }

        private static IEnumerable<ListBoxItem> RowContainers(MainWindow window)
        {
            return window.FindControl<ListBox>("ProgramList")!.GetVisualDescendants().OfType<ListBoxItem>()
                .Where(x => x.DataContext is ApplicationRowViewModel);
        }

        private static void OpenCombo(Control root, string name)
        {
            var combo = root.GetVisualDescendants().OfType<ComboBox>().First(x => x.Name == name);
            OpenCombo(combo);
        }

        private static void OpenCombo(ComboBox combo)
        {
            // The list of a combo box is a window of its own. In the layer of the main window it is part of the capture.
            foreach (var popup in combo.GetVisualDescendants().OfType<Popup>()) popup.ShouldUseOverlayLayer = true;
            combo.IsDropDownOpen = true;
        }

        private static void SetPseudo(Control control, params string[] names)
        {
            foreach (var name in names) ((IPseudoClasses)control.Classes).Set(name, true);
        }

        private static Task CaptureMain(string folder, string theme, double width, double height, double scale, MainState state)
        {
            return _session!.DispatchSafe(() =>
            {
                var service = new FakeUninstallService();
                var source = state.Loading
                    ? (IApplicationSource)new PendingSource()
                    : new FakeApplicationSource(FakeApplicationSource.CreateDemoData());
                // The lookup of the sample actions knows the applications of the list
                var data = FakeApplicationSource.CreateDemoData();
                var actions = new FakeApplicationActions { Known = data };
                state.Actions?.Invoke(actions);
                // The file of the picker does not exist, so the command "Open uninstall list" shows its failure
                var viewModel = new MainWindowViewModel(source, service, null, new FakeApplicationTools(), actions, new FakeWindowPicker(),
                    new UninstallListFilterService(), new FakeFilePicker { OpenPath = @"C:\Lists\not-there.bcul" }, new FakeStartupSystem());
                var load = viewModel.ReloadAsync();
                if (!state.Loading) load.GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = width * scale, Height = height * scale };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    ApplyCaptureTheme(theme);
                    if (scale != 1)
                    {
                        var content = (Control)window.Content!;
                        window.Content = null;
                        window.Content = new LayoutTransformControl { LayoutTransform = new ScaleTransform(scale, scale), Child = content };
                        // The window is drawn larger to act as a display scale. The columns follow the width of the
                        // list card, which is a width before the scale.
                    }
                    Dispatcher.UIThread.RunJobs();

                    state.Arrange(window, viewModel, service);
                    Dispatcher.UIThread.RunJobs();
                    Settle();

                    SaveFrame(window, folder, FileName("main", theme, scale, width, height, state.Name));

                    // A run that waits at its gate is let go, so that the window can close
                    service.RunGate?.TrySetResult(true);
                    // A search that waits at its gate is stopped
                    viewModel.CancelLookup();
                    Dispatcher.UIThread.RunJobs();
                }
                finally
                {
                    window.Close();
                    ResetCaptureTheme();
                    AppDensity.Apply(Application.Current!, DensityLevel.Standard);
                }
            }, CancellationToken.None);
        }

        private static string FileName(string view, string theme, double scale, double width, double height, string state)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}-{1}-{2:0}-{3:0}x{4:0}-{5}.png", view, theme, scale * 100, width, height, state);
        }

        /// <summary>
        ///     Lets an animation of the theme end before a capture, for example the arrow of an expander or the
        ///     opacity of a tooltip. The transitions of Motion.axaml are not loaded in a test session.
        /// </summary>
        private static void Settle()
        {
            for (var i = 0; i < 12; i++)
            {
                Thread.Sleep(40);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Dispatcher.UIThread.RunJobs();
            }
        }

        private static void SaveFrame(TopLevel window, string folder, string fileName)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            using var frame = window.CaptureRenderedFrame();
            Assert.IsNotNull(frame, "the window was not drawn");
            frame!.Save(System.IO.Path.Combine(folder, fileName));
        }

        // ---- Themes of a capture ----

        /// <summary>The two contrast themes of the protocol: Aquatic is dark and Desert is light.</summary>
        internal static SystemPalette ContrastPalette(string theme)
        {
            return theme == "hc-aquatic"
                ? new SystemPalette(Color.Parse("#202020"), Color.Parse("#FFFFFF"), Color.Parse("#202020"), Color.Parse("#FFFFFF"),
                    Color.Parse("#8EE3F0"), Color.Parse("#263B50"), Color.Parse("#75E9FC"), Color.Parse("#A6A6A6"))
                : new SystemPalette(Color.Parse("#FFFAEF"), Color.Parse("#3D3D3D"), Color.Parse("#FFFAEF"), Color.Parse("#202020"),
                    Color.Parse("#903909"), Color.Parse("#FFF5E3"), Color.Parse("#1C5E75"), Color.Parse("#676767"));
        }

        internal static void ApplyCaptureTheme(string theme)
        {
            var app = Application.Current!;
            if (theme.StartsWith("hc-", StringComparison.Ordinal))
            {
                // The method of the skill for a test: the colors of the contrast theme are given, not read from Windows
                Fluent2HighContrast.Activate(app, ContrastPalette(theme));
            }
            else
            {
                app.RequestedThemeVariant = theme == "light" ? ThemeVariant.Light : ThemeVariant.Dark;
            }
        }

        private static void ResetCaptureTheme()
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }

        // ---- State sheet: each control type in each state ----

        private sealed record SheetCell(string Control, string State, Control Element);

        private static readonly string[] SheetStates = { "rest", "pointerover", "pressed", "disabled" };

        private static readonly string[] SheetParts =
        {
            "PART_ContentPresenter", "OuterBorder", "SwitchKnobBounds", "SwitchKnobOff", "SwitchKnobOn", "NormalRectangle", "CheckGlyph",
            "OuterEllipse", "CheckOuterEllipse", "PART_BorderElement", "Background", "HighlightBackground", "DropDownGlyph",
            "ProgressBarRoot", "PART_Indicator", "ToggleButtonBackground", "PART_LayoutRoot"
        };

        private static (string Name, Func<Control> Create)[] SheetControls()
        {
            static Control IconText(string glyph, string text)
            {
                return new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 8,
                    Children = { Icon(glyph), new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center } }
                };
            }

            static TextBlock Icon(string glyph)
            {
                var icon = new TextBlock { Text = glyph, VerticalAlignment = VerticalAlignment.Center };
                icon.Classes.Add("icon");
                return icon;
            }

            static T With<T>(T control, params string[] classes) where T : Control
            {
                foreach (var name in classes) control.Classes.Add(name);
                return control;
            }

            static ComboBox Combo(int selected)
            {
                return new ComboBox
                {
                    ItemsSource = new[] { "Name", "Publisher", "Size", "Install date" }, SelectedIndex = selected,
                    PlaceholderText = "Select a column", Width = 160
                };
            }

            return new (string, Func<Control>)[]
            {
                ("Button", () => new Button { Content = "Button" }),
                ("Button.accent", () => With(new Button { Content = "Uninstall" }, "accent")),
                ("Button.subtle", () => With(new Button { Content = IconText("\uE72C", "Reload") }, "subtle")),
                ("Button.subtle.icon", () => With(new Button { Content = Icon("\uE712") }, "subtle", "icon")),
                ("ToggleButton off", () => new ToggleButton { Content = "Advanced" }),
                ("ToggleButton on", () => new ToggleButton { Content = "Advanced", IsChecked = true }),
                ("ToggleButton.chip off", () => With(new ToggleButton { Content = "Store apps" }, "chip")),
                ("ToggleButton.chip on", () => With(new ToggleButton { Content = "Verified", IsChecked = true }, "chip")),
                ("ToggleSwitch off", () => new ToggleSwitch()),
                ("ToggleSwitch on", () => new ToggleSwitch { IsChecked = true }),
                ("CheckBox off", () => new CheckBox { Content = "Show updates" }),
                ("CheckBox on", () => new CheckBox { Content = "Show updates", IsChecked = true }),
                ("CheckBox mixed", () => new CheckBox { Content = "Show updates", IsThreeState = true, IsChecked = null }),
                ("RadioButton off", () => new RadioButton { Content = "Standard" }),
                ("RadioButton on", () => new RadioButton { Content = "Standard", IsChecked = true }),
                ("TextBox empty", () => new TextBox { Watermark = "Search", Width = 160 }),
                ("TextBox text", () => new TextBox { Text = "C:\\Program Files", Width = 160 }),
                ("ComboBox value", () => Combo(0)),
                ("ComboBox empty", () => Combo(-1)),
                ("Slider", () => new Slider { Minimum = 0, Maximum = 100, Value = 40, Width = 160 }),
                ("ProgressBar", () => new ProgressBar { Minimum = 0, Maximum = 100, Value = 40, Width = 160, MinWidth = 0 }),
                ("Expander", () => new Expander { Header = "Options", Width = 160 }),
            };
        }

        private static Control BuildSheet(List<SheetCell> cells, out ListBox list)
        {
            var grid = new Grid { Margin = new Thickness(16) };
            grid.ColumnDefinitions.Add(new ColumnDefinition(168, GridUnitType.Pixel));
            foreach (var _ in SheetStates) grid.ColumnDefinitions.Add(new ColumnDefinition(208, GridUnitType.Pixel));

            void Place(Control control, int row, int column)
            {
                control.HorizontalAlignment = HorizontalAlignment.Left;
                control.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(control, row);
                Grid.SetColumn(control, column);
                grid.Children.Add(control);
            }

            grid.RowDefinitions.Add(new RowDefinition(32, GridUnitType.Pixel));
            for (var i = 0; i < SheetStates.Length; i++) Place(new TextBlock { Text = SheetStates[i] }, 0, i + 1);

            var row = 1;
            foreach (var (name, create) in SheetControls())
            {
                grid.RowDefinitions.Add(new RowDefinition(52, GridUnitType.Pixel));
                Place(new TextBlock { Text = name }, row, 0);
                for (var i = 0; i < SheetStates.Length; i++)
                {
                    var control = create();
                    cells.Add(new SheetCell(name, SheetStates[i], control));
                    Place(control, row, i + 1);
                }
                row++;
            }

            // Rows of a list: a header, then one row for each state
            list = new ListBox { Width = 400, SelectionMode = SelectionMode.Multiple };
            var header = new ListBoxItem { Content = Classed(new TextBlock { Text = "N" }, "groupHeader") };
            header.Classes.Add("header");
            list.Items.Add(header);
            foreach (var state in new[] { "rest", "pointerover", "pressed", "selected", "selected pointerover", "disabled" })
            {
                var item = new ListBoxItem
                {
                    Content = new StackPanel
                    {
                        Orientation = Orientation.Horizontal, Spacing = 12,
                        Children =
                        {
                            new TextBlock { Text = "Row, " + state, VerticalAlignment = VerticalAlignment.Center },
                            Classed(new TextBlock { Text = "14.2 MB", VerticalAlignment = VerticalAlignment.Center }, "caption", "secondary")
                        }
                    }
                };
                cells.Add(new SheetCell("ListBoxItem", state, item));
                list.Items.Add(item);
            }

            var surfaces = new StackPanel { Spacing = 8, Width = 400 };
            var badges = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            foreach (var kind in new[] { "", "success", "caution", "critical", "attention" })
            {
                var badge = Classed(new Border { Child = new TextBlock { Text = kind.Length == 0 ? "Neutral" : kind } }, "badge");
                if (kind.Length > 0) badge.Classes.Add(kind);
                badges.Children.Add(badge);
            }
            surfaces.Children.Add(badges);
            surfaces.Children.Add(Classed(new Border { Height = 48, Child = new TextBlock { Text = "Border.bar", VerticalAlignment = VerticalAlignment.Center } }, "bar"));
            surfaces.Children.Add(Classed(new Border { Child = new TextBlock { Text = "Border.card" } }, "card"));
            surfaces.Children.Add(Classed(new Border { Child = new TextBlock { Text = "Border.row selected", VerticalAlignment = VerticalAlignment.Center } }, "row", "selected"));
            surfaces.Children.Add(Classed(new Border
            {
                Child = new TextBlock { Text = "Border.infoBar caution", VerticalAlignment = VerticalAlignment.Center }
            }, "infoBar", "caution"));
            var scroll = new ScrollViewer
            {
                Height = 96, Width = 400,
                Content = new StackPanel { Children = { new TextBlock { Text = "ScrollViewer", Height = 80 }, new TextBlock { Text = "Line 2", Height = 80 }, new TextBlock { Text = "Line 3", Height = 80 } } }
            };
            surfaces.Children.Add(scroll);

            var lower = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 32, Margin = new Thickness(16, 0, 16, 16), Children = { list, surfaces } };
            return new StackPanel { Children = { grid, lower } };
        }

        private static T Classed<T>(T control, params string[] classes) where T : Control
        {
            foreach (var name in classes) control.Classes.Add(name);
            return control;
        }

        private static void ApplySheetState(Control control, string state)
        {
            foreach (var part in state.Split(' '))
            {
                switch (part)
                {
                    case "pointerover": SetPseudo(control, ":pointerover"); break;
                    case "pressed": SetPseudo(control, ":pointerover", ":pressed"); break;
                    case "disabled": control.IsEnabled = false; break;
                    case "selected": ((ListBoxItem)control).IsSelected = true; break;
                }
            }
        }

        private static Window ShowSheet(Control content, double width, double height, double scale)
        {
            Control root = scale == 1 ? content : new LayoutTransformControl { LayoutTransform = new ScaleTransform(scale, scale), Child = content };
            var window = new Window { Width = width * scale, Height = height * scale, Content = root, SystemDecorations = SystemDecorations.None };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private static Task CaptureSheet(string folder, string theme, double scale)
        {
            return _session!.DispatchSafe(() =>
            {
                ApplyCaptureTheme(theme);
                var cells = new List<SheetCell>();
                var window = ShowSheet(BuildSheet(cells, out _), 1040, 1640, scale);
                try
                {
                    foreach (var cell in cells) ApplySheetState(cell.Element, cell.State);
                    Dispatcher.UIThread.RunJobs();
                    Settle();

                    SaveFrame(window, folder, FileName("sheet", theme, scale, 1040, 1640, "states"));
                    if (scale == 1)
                        File.WriteAllText(System.IO.Path.Combine(folder, "sheet-" + theme + "-values.txt"), SheetValues(cells));
                }
                finally
                {
                    window.Close();
                    ResetCaptureTheme();
                }
            }, CancellationToken.None);
        }

        /// <summary>The focus outline of each control type, and the open list, menu and tooltip.</summary>
        private static Task CaptureSheetOverlays(string folder, string theme)
        {
            return _session!.DispatchSafe(() =>
            {
                ApplyCaptureTheme(theme);
                try
                {
                    foreach (var (name, create) in SheetControls())
                    {
                        if (name is "ProgressBar") continue;

                        var control = create();
                        var window = ShowSheet(new Border { Padding = new Thickness(24), Child = control }, 240, 96, 1);
                        control.Focus(NavigationMethod.Tab);
                        Dispatcher.UIThread.RunJobs();
                        SaveFrame(window, folder, FileName("sheet", theme, 1, 240, 96, "focus-" + Slug(name)));
                        window.Close();
                    }

                    var combo = (ComboBox)SheetControls().Single(x => x.Name == "ComboBox value").Create();
                    var menuHost = Classed(new Border { Height = 40, Width = 200, Background = Brushes.Transparent, Child = new TextBlock { Text = "Row with a menu", VerticalAlignment = VerticalAlignment.Center } }, "row");
                    var menu = new ContextMenu();
                    menu.Items.Add(new MenuItem { Header = "Uninstall", InputGesture = new KeyGesture(Key.Delete) });
                    menu.Items.Add(new MenuItem { Header = "Open install location" });
                    menu.Items.Add(new Separator());
                    menu.Items.Add(new MenuItem { Header = "Properties", IsEnabled = false });
                    menuHost.ContextMenu = menu;
                    var tipHost = new Button { Content = "Button with a tooltip" };
                    var tip = new ToolTip { Content = "The full text of a label that is cut" };
                    ToolTip.SetTip(tipHost, tip);

                    var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 64, Margin = new Thickness(24), VerticalAlignment = VerticalAlignment.Top, Children = { combo, menuHost, tipHost } };
                    var overlays = ShowSheet(panel, 880, 320, 1);
                    OpenCombo(combo);
                    Dispatcher.UIThread.RunJobs();
                    SaveFrame(overlays, folder, FileName("sheet", theme, 1, 880, 320, "combo-open"));
                    var comboItems = Enumerable.Range(0, combo.ItemCount).Select(x => combo.ContainerFromIndex(x)).OfType<ComboBoxItem>().ToList();
                    File.WriteAllText(System.IO.Path.Combine(folder, "sheet-" + theme + "-combo-values.txt"), ComboValues(combo, comboItems));
                    combo.IsDropDownOpen = false;

                    menu.Open(menuHost);
                    Dispatcher.UIThread.RunJobs();
                    SaveOverlay(overlays, menu, folder, FileName("sheet", theme, 1, 880, 320, "menu-open"));
                    menu.Close();

                    ToolTip.SetIsOpen(tipHost, true);
                    Dispatcher.UIThread.RunJobs();
                    Settle();
                    SaveOverlay(overlays, tip, folder, FileName("sheet", theme, 1, 880, 320, "tooltip-open"));
                    ToolTip.SetIsOpen(tipHost, false);
                    overlays.Close();
                }
                finally
                {
                    ResetCaptureTheme();
                }
            }, CancellationToken.None);
        }

        /// <summary>
        ///     Saves the window. When the overlay is a window of its own (a menu, a tooltip), its picture is saved
        ///     too, with the word popup in the name.
        /// </summary>
        private static void SaveOverlay(TopLevel window, Control? overlay, string folder, string fileName)
        {
            SaveFrame(window, folder, fileName);
            if (overlay?.GetVisualRoot() is TopLevel root && !ReferenceEquals(root, window))
                SaveFrame(root, folder, fileName.Replace(".png", "-popup.png", StringComparison.Ordinal));
        }

        private static string Slug(string name)
        {
            return name.ToLowerInvariant().Replace(' ', '-').Replace('.', '-');
        }

        private static string SheetValues(IEnumerable<SheetCell> cells)
        {
            var text = new StringBuilder();
            text.AppendLine("control\tstate\tpart\tsize\tfill\toutline\tthickness\tradius\ttext");
            foreach (var cell in cells)
            {
                text.AppendLine(string.Join("\t", cell.Control, cell.State, "(control)", Size(cell.Element), "", "", "", "",
                    cell.Element is TemplatedControl templated ? Describe(templated.Foreground) : ""));
                foreach (var name in SheetParts)
                {
                    var part = cell.Element.GetVisualDescendants().OfType<Control>().FirstOrDefault(x => x.Name == name);
                    if (part != null) text.AppendLine(string.Join("\t", cell.Control, cell.State, DescribePart(part)));
                }
            }
            return text.ToString();
        }

        private static string ComboValues(ComboBox combo, IEnumerable<ComboBoxItem> items)
        {
            var text = new StringBuilder();
            text.AppendLine("part\tsize\tfill\toutline\tthickness\tradius\ttext");
            var border = combo.GetVisualDescendants().OfType<Popup>().Select(x => x.Child).OfType<Control>().FirstOrDefault(x => x.Name == "PopupBorder");
            if (border != null) text.AppendLine(DescribePart(border));
            foreach (var item in items)
            {
                var presenter = item.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault();
                if (presenter != null) text.AppendLine((item.IsSelected ? "selected item\t" : "item\t") + DescribePart(presenter));
            }
            return text.ToString();
        }

        private static string DescribePart(Control part)
        {
            var fill = part switch { Border b => b.Background, ContentPresenter p => p.Background, Shape s => s.Fill, TemplatedControl t => t.Background, _ => null };
            var outline = part switch { Border b => b.BorderBrush, ContentPresenter p => p.BorderBrush, Shape s => s.Stroke, _ => null };
            var thickness = part switch { Border b => b.BorderThickness.ToString(), ContentPresenter p => p.BorderThickness.ToString(), _ => "" };
            var radius = part switch { Border b => b.CornerRadius.ToString(), ContentPresenter p => p.CornerRadius.ToString(), _ => "" };
            var foreground = part switch { ContentPresenter p => p.Foreground, TemplatedControl t => t.Foreground, _ => null };
            return string.Join("\t", part.Name, Size(part), Describe(fill), Describe(outline), thickness, radius, Describe(foreground));
        }

        private static string Size(Control control)
        {
            return control.Bounds.Width.ToString("0.#", CultureInfo.InvariantCulture) + "x" + control.Bounds.Height.ToString("0.#", CultureInfo.InvariantCulture);
        }

        internal static string Describe(IBrush? brush)
        {
            switch (brush)
            {
                case null: return "(none)";
                case ISolidColorBrush solid:
                    var color = solid.Color;
                    if (solid.Opacity < 1) color = new Color((byte)Math.Round(color.A * solid.Opacity), color.R, color.G, color.B);
                    return color.ToString();
                case IGradientBrush gradient:
                    return "gradient " + string.Join(" ", gradient.GradientStops.Select(x => x.Color.ToString()));
                default: return brush.GetType().Name;
            }
        }
    }
}
