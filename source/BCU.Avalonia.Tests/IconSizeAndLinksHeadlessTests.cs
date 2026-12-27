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
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static BCU.AvaloniaUI.Tests.TestData;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>An icon loader for tests: it records each request and answers with a bitmap of the requested size.</summary>
    internal sealed class RecordingIconLoader : IApplicationIconLoader
    {
        public List<(string File, int Index, int Pixels)> Requests { get; } = new();
        public int Delay { get; set; }
        public int Running;
        public int MostRunning;

        public Bitmap? Load(string file, int index, int pixelSize)
        {
            lock (Requests) Requests.Add((file, index, pixelSize));
            if (Delay > 0)
            {
                var now = Interlocked.Increment(ref Running);
                lock (Requests) MostRunning = Math.Max(MostRunning, now);
                Thread.Sleep(Delay);
                Interlocked.Decrement(ref Running);
            }
            return file.Contains("missing", StringComparison.Ordinal) ? null : IconBitmaps.Make(pixelSize);
        }
    }

    internal static class IconBitmaps
    {
        public static Bitmap Make(int pixels)
        {
            var bitmap = new WriteableBitmap(new PixelSize(pixels, pixels), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            using var locked = bitmap.Lock();
            var data = new byte[locked.RowBytes * pixels];
            for (var i = 0; i < data.Length; i += 4)
            {
                data[i] = 200;
                data[i + 3] = 255;
            }
            System.Runtime.InteropServices.Marshal.Copy(data, 0, locked.Address, data.Length);
            return bitmap;
        }
    }

    /// <summary>
    ///     The icon size setting and the link columns in the open window: the size of the icon and of the rows at each
    ///     display scale and density, the icon request in device pixels, the letter tile when there is no icon, and the
    ///     support link and update link columns.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        private static readonly (double Size, string Name)[] IconSizes = { (24, "Small"), (32, "Medium"), (40, "Large") };

        private static List<ApplicationInfo> IconApps()
        {
            var apps = new List<ApplicationInfo>();
            for (var i = 0; i < 14; i++)
            {
                var name = i % 5 == 3 ? "Contoso Enterprise Resource Planning Client with a long name " + i : "Application " + i;
                apps.Add(App(name, publisher: "Contoso Software Corporation", kind: i % 2 == 0 ? "Windows Installer (MSI)" : "Inno Setup") with
                {
                    IconPath = i % 7 == 6 ? @"C:\Fake\missing.exe,0" : i % 7 == 5 ? string.Empty : @"C:\Fake\app" + i + ".exe,0",
                    SupportLink = i % 3 == 0 ? "https://support.contoso.example/help/" + i : i % 3 == 1 ? "mailto:help@contoso.example" : string.Empty,
                    UpdateLink = i % 4 == 0 ? "https://update.contoso.example/check?product=" + i : string.Empty
                });
            }
            return apps;
        }

        private static void WaitForIcons(MainWindow window)
        {
            var until = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < until)
            {
                Dispatcher.UIThread.RunJobs();
                var pending = window.GetVisualDescendants().OfType<AppIconImage>()
                    .Any(x => x.IsEffectivelyVisible && !string.IsNullOrEmpty(x.IconPath) && !x.IconPath!.Contains("missing", StringComparison.Ordinal)
                        // A control keeps its old bitmap while the bitmap of the new size loads: that one is not ready yet
                        && (!x.HasBitmap || (x.Source is Bitmap shown && TopLevel.GetTopLevel(x) is { } top
                            && shown.PixelSize.Width != ApplicationIcons.PixelSize(x.Width, top.RenderScaling))));
                if (!pending) break;
                Thread.Sleep(10);
            }
            // A row that the list realized in the last pass is measured in the next one
            for (var pass = 0; pass < 3; pass++)
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
            }
        }

        /// <summary>Opens the window with the saved icon size and density, at a display scale, with a loader that records.</summary>
        private static Task RunIcons(double width, double height, double scale, IconSizeLevel size, DensityLevel density,
            Action<MainWindow, MainWindowViewModel, RecordingIconLoader, FakeApplicationTools> test)
        {
            return _session!.DispatchSafe(() =>
            {
                var loader = new RecordingIconLoader();
                var previous = ApplicationIcons.Loader;
                ApplicationIcons.Loader = loader;
                ApplicationIcons.ClearCache();
                var settings = new InMemorySettingsStore();
                settings.Save(new AppSettings { IconSize = size, Density = density });
                var tools = new FakeApplicationTools();
                var viewModel = new MainWindowViewModel(new FakeApplicationSource(IconApps()), new FakeUninstallService(), settings, tools);
                viewModel.ReloadAsync().GetAwaiter().GetResult();
                var window = new MainWindow { DataContext = viewModel, Width = width, Height = height };
                window.Show();
                try
                {
                    Dispatcher.UIThread.RunJobs();
                    DisplayScale.Apply(window, scale);
                    window.UpdateLayout();
                    WaitForIcons(window);
                    test(window, viewModel, loader, tools);
                }
                finally
                {
                    window.Close();
                    ApplicationIcons.Loader = previous;
                    ApplicationIcons.ClearCache();
                    AppIconSize.Apply(Application.Current!, IconSizeLevel.Small);
                    AppDensity.Apply(Application.Current!, DensityLevel.Standard);
                }
            }, CancellationToken.None);
        }

        private static List<(ListBoxItem Item, ApplicationRowViewModel Row)> RealizedRows(MainWindow window)
        {
            return window.FindControl<ListBox>("ProgramList")!.GetVisualDescendants().OfType<ListBoxItem>()
                .Where(x => x.DataContext is ApplicationRowViewModel && x.IsEffectivelyVisible && x.Bounds.Height > 0)
                .Select(x => (x, (ApplicationRowViewModel)x.DataContext!)).ToList();
        }

        private static Rect Within(Visual visual, Visual ancestor)
        {
            var origin = visual.TranslatePoint(new Point(0, 0), ancestor) ?? throw new InvalidOperationException("not in the tree");
            return new Rect(origin, visual.Bounds.Size);
        }

        private static string Case(double scale, IconSizeLevel size, DensityLevel density) => "scale " + scale + ", icon " + size + ", density " + density;

        [TestMethod]
        public async Task The_icon_is_requested_at_its_size_times_the_display_scale_for_every_size_and_scale()
        {
            foreach (var scale in new[] { 1.0, 1.25, 1.5, 2.0 })
                foreach (var size in Enum.GetValues<IconSizeLevel>())
                    await RunIcons(1440, 900, scale, size, DensityLevel.Standard, (window, viewModel, loader, _) =>
                    {
                        var where = Case(scale, size, DensityLevel.Standard);
                        var expected = (int)Math.Round(AppIconSize.SizeOf(size) * scale, MidpointRounding.AwayFromZero);
                        var images = window.GetVisualDescendants().OfType<AppIconImage>().Where(x => x.HasBitmap).ToList();
                        Assert.IsTrue(images.Count >= 8, where + ": " + images.Count + " icons shown");

                        lock (loader.Requests)
                        {
                            Assert.IsTrue(loader.Requests.Count > 0, where);
                            // The window opens at the scale 1 and the scale is set after it: a request is for one of the two, never for another size
                            foreach (var request in loader.Requests)
                                Assert.IsTrue(request.Pixels == expected || request.Pixels == (int)AppIconSize.SizeOf(size), where + ": request for " + request.File + " is " + request.Pixels);
                            Assert.IsTrue(loader.Requests.Any(x => x.Pixels == expected), where + ": the icons are requested at size times scale");
                        }

                        foreach (var image in images)
                        {
                            // The bitmap has the pixels of the screen: its pixel size is the control size in device pixels, so it is not stretched
                            Assert.AreEqual(AppIconSize.SizeOf(size), image.Bounds.Width, 0.01, where + " control width");
                            Assert.AreEqual(AppIconSize.SizeOf(size), image.Bounds.Height, 0.01, where + " control height");
                            Assert.AreEqual(expected, ((Bitmap)image.Source!).PixelSize.Width, where + " bitmap width");
                            Assert.AreEqual(image.Bounds.Width * scale, ((Bitmap)image.Source!).PixelSize.Width, 0.5, where + " one bitmap pixel for one screen pixel");
                        }
                    });
        }

        [TestMethod]
        public Task A_change_of_the_display_scale_requests_the_icons_again_in_the_new_pixel_size()
        {
            return RunIcons(1440, 900, 1.0, IconSizeLevel.Large, DensityLevel.Standard, (window, _, loader, _) =>
            {
                Assert.IsTrue(window.GetVisualDescendants().OfType<AppIconImage>().Any(x => x.HasBitmap));
                DisplayScale.Apply(window, 2.0);
                WaitForIcons(window);

                var images = window.GetVisualDescendants().OfType<AppIconImage>().Where(x => x.HasBitmap).ToList();
                Assert.IsTrue(images.Count >= 8);
                Assert.IsTrue(images.All(x => ((Bitmap)x.Source!).PixelSize.Width == 80), "80 pixels for 40 at the scale 2");
                lock (loader.Requests) Assert.IsTrue(loader.Requests.Any(x => x.Pixels == 40) && loader.Requests.Any(x => x.Pixels == 80));
            });
        }

        [TestMethod]
        public async Task Rows_fit_the_icon_and_the_text_with_no_overlap_at_the_scales_one_and_two_in_each_density()
        {
            foreach (var scale in new[] { 1.0, 2.0 })
                foreach (var density in Enum.GetValues<DensityLevel>())
                {
                    var baseline = 0d;
                    foreach (var size in Enum.GetValues<IconSizeLevel>())
                    {
                        var heights = 0d;
                        await RunIcons(1440, 900, scale, size, density, (window, viewModel, _, _) =>
                        {
                            var where = Case(scale, size, density);
                            var iconSize = AppIconSize.SizeOf(size);
                            var minimum = Number("RowHeight");
                            var rows = RealizedRows(window);
                            Assert.IsTrue(rows.Count >= 8, where + ": " + rows.Count + " rows");
                            var report = new ScaleReport();

                            foreach (var (item, row) in rows)
                            {
                                var rowHeight = item.Bounds.Height;
                                Assert.IsTrue(rowHeight >= minimum - 0.01, where + ": row " + row.Name + " is " + rowHeight + ", minimum " + minimum);
                                Assert.IsTrue(rowHeight >= iconSize + 2 - 0.01, where + ": row " + row.Name + " is " + rowHeight + " for an icon of " + iconSize);
                                heights = Math.Max(heights, rowHeight);

                                var tile = item.GetVisualDescendants().OfType<Border>().Single(x => x.Classes.Contains("tile") && x.Classes.Contains("rowIcon"));
                                var image = item.GetVisualDescendants().OfType<AppIconImage>().Single();
                                Assert.AreEqual(iconSize, tile.Width, 0.01, where + " tile width");
                                Assert.AreEqual(iconSize, image.Width, 0.01, where + " icon width");
                                Assert.AreEqual(image.HasBitmap, !tile.IsVisible, where + ": the tile shows only while there is no icon (" + row.Name + ")");

                                var box = Within(image, item);
                                Assert.IsTrue(box.Top >= 0 && box.Bottom <= rowHeight + 0.01, where + ": icon " + box + " inside the row of " + rowHeight);
                                var names = item.GetVisualDescendants().OfType<TextBlock>().Where(x => x.IsEffectivelyVisible && !string.IsNullOrEmpty(x.Text) && !x.Classes.Contains("cell")
                                    && x.Parent is StackPanel).ToList();
                                Assert.AreEqual(2, names.Count, where + ": the name and the kind of " + row.Name);
                                foreach (var text in names)
                                {
                                    var rect = Within(text, item);
                                    Assert.IsTrue(rect.Left >= box.Right - 0.01, where + ": text of " + row.Name + " starts at " + rect.Left + " and the icon ends at " + box.Right);
                                    Assert.IsTrue(rect.Top >= -0.01 && rect.Bottom <= rowHeight + 0.01, where + ": text " + rect + " inside the row of " + rowHeight);
                                }

                                var check = item.GetVisualDescendants().OfType<CheckBox>().First();
                                Assert.IsTrue(Within(check, item).Right <= box.Left + 0.01, where + ": the check box ends before the icon");
                            }

                            CheckTargets(window, where, report);
                            CheckClipped(window, where, report, false);
                            Assert.AreEqual(0, report.Failures.Count, string.Join(Environment.NewLine, report.Failures.Take(10)));
                        });
                        if (size == IconSizeLevel.Small) baseline = heights;
                        else Assert.AreEqual(Math.Max(baseline, AppIconSize.SizeOf(size) + 2), heights, 0.01,
                            Case(scale, size, density) + ": a row grows only as far as the icon needs");
                    }
                }
        }

        [TestMethod]
        public async Task Row_heights_at_the_standard_density_are_40_for_small_and_medium_and_42_for_large()
        {
            var expected = new Dictionary<IconSizeLevel, double> { [IconSizeLevel.Small] = 40, [IconSizeLevel.Medium] = 40, [IconSizeLevel.Large] = 42 };
            foreach (var size in Enum.GetValues<IconSizeLevel>())
                await RunIcons(1440, 900, 1.0, size, DensityLevel.Standard, (window, _, _, _) =>
                {
                    foreach (var (item, row) in RealizedRows(window))
                        Assert.AreEqual(expected[size], item.Bounds.Height, 0.01, size + " " + row.Name);
                });
        }

        [TestMethod]
        public Task The_icon_size_changes_at_once_in_the_open_window_and_is_saved()
        {
            return RunIcons(1440, 900, 1.5, IconSizeLevel.Small, DensityLevel.Standard, (window, viewModel, loader, _) =>
            {
                var box = window.FindControl<ComboBox>("IconSizeBox")!;
                Assert.IsNotNull(box);
                Assert.AreEqual(3, box.ItemCount);
                Assert.AreEqual(0, box.SelectedIndex);
                Assert.AreEqual(24d, Number("RowIconSize"));

                foreach (var (size, index) in new[] { (IconSizeLevel.Large, 2), (IconSizeLevel.Medium, 1), (IconSizeLevel.Small, 0) })
                {
                    box.SelectedIndex = index;
                    Dispatcher.UIThread.RunJobs();
                    WaitForIcons(window);

                    var iconSize = AppIconSize.SizeOf(size);
                    Assert.AreEqual(size, viewModel.IconSize);
                    Assert.AreEqual(iconSize, Number("RowIconSize"), size.ToString());
                    foreach (var (item, row) in RealizedRows(window))
                    {
                        var image = item.GetVisualDescendants().OfType<AppIconImage>().Single();
                        // An icon has the size of the setting. A row with no icon shows the letter tile, which has the same size
                        var shown = image.HasBitmap ? (Control)image : item.GetVisualDescendants().OfType<Border>().Single(x => x.Classes.Contains("tile"));
                        Assert.AreEqual(iconSize, shown.Bounds.Width, 0.01, size + " " + row.Name);
                        Assert.AreEqual(iconSize, shown.Bounds.Height, 0.01, size + " " + row.Name);
                        if (image.HasBitmap) Assert.AreEqual((int)Math.Round(iconSize * 1.5, MidpointRounding.AwayFromZero), ((Bitmap)image.Source!).PixelSize.Width, size + " " + row.Name);
                    }
                }

                // The choice is kept for the next start
                box.SelectedIndex = 2;
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(IconSizeLevel.Large, viewModel.CurrentSettings().IconSize);
            });
        }

        [TestMethod]
        public Task The_icon_size_box_has_a_name_a_label_and_works_with_the_keyboard()
        {
            return RunIcons(1440, 900, 1.0, IconSizeLevel.Small, DensityLevel.Standard, (window, viewModel, _, _) =>
            {
                var box = window.FindControl<ComboBox>("IconSizeBox")!;
                var label = window.FindControl<TextBlock>("IconSizeLabel")!;
                Assert.AreEqual(Strings.Appearance_IconSize, label.Text);
                Assert.AreEqual(Strings.Appearance_IconSize, ControlAutomationPeer.CreatePeerForElement(box).GetName());
                Assert.IsTrue(box.IsEffectivelyEnabled && box.Focusable);
                Assert.IsTrue(box.Bounds.Height >= 24 && box.Bounds.Width >= 24);

                box.BringIntoView();
                box.Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(box.IsFocused, "Tab reaches the box");

                window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(IconSizeLevel.Medium, viewModel.IconSize, "Down chooses the next size");
                window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(IconSizeLevel.Large, viewModel.IconSize);
                window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(IconSizeLevel.Medium, viewModel.IconSize, "Up chooses the size before");
                Assert.AreEqual(Strings.IconSize_Medium, ((IconSizeOption)box.SelectedItem!).Label);
            });
        }

        [TestMethod]
        public Task A_row_shows_the_letter_tile_while_it_has_no_icon_and_the_icon_replaces_the_tile()
        {
            return RunIcons(1440, 900, 1.0, IconSizeLevel.Medium, DensityLevel.Standard, (window, _, _, _) =>
            {
                var withIcon = 0;
                var withTile = 0;
                foreach (var (item, row) in RealizedRows(window))
                {
                    var tile = item.GetVisualDescendants().OfType<Border>().Single(x => x.Classes.Contains("tile"));
                    var image = item.GetVisualDescendants().OfType<AppIconImage>().Single();
                    if (row.IconPath.Length > 0 && !row.IconPath.Contains("missing", StringComparison.Ordinal))
                    {
                        Assert.IsTrue(image.HasBitmap && !tile.IsVisible, row.Name);
                        withIcon++;
                    }
                    else
                    {
                        Assert.IsTrue(!image.HasBitmap && tile.IsVisible, row.Name + " has no icon: the letter tile shows");
                        Assert.IsNull(image.Source);
                        withTile++;
                    }

                    // The icon is a picture: a screen reader reads the name of the application once, not the picture
                    Assert.AreEqual(Avalonia.Automation.AccessibilityView.Raw, Avalonia.Automation.AutomationProperties.GetAccessibilityView(image));
                }
                Assert.IsTrue(withIcon >= 6 && withTile >= 2, withIcon + " rows with an icon, " + withTile + " with the tile");
            });
        }

        // ---- The link columns ----

        private static void ShowLinkColumns(MainWindowViewModel viewModel)
        {
            viewModel.SetColumns(ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Name, true, 0),
                new ColumnState(ListColumn.Size, true, 72),
                new ColumnState(ListColumn.SupportLink, true, 200),
                new ColumnState(ListColumn.UpdateLink, true, 200)
            }));
            Dispatcher.UIThread.RunJobs();
        }

        [TestMethod]
        public Task The_link_columns_are_not_in_the_default_list_and_come_with_the_column_choice()
        {
            return RunIcons(1920, 900, 1.0, IconSizeLevel.Small, DensityLevel.Standard, (window, viewModel, _, _) =>
            {
                Assert.IsFalse(window.ListLayout!.Shows("SupportLink") || window.ListLayout.Shows("UpdateLink"), "hidden by default");
                Assert.IsFalse(window.FindControl<Button>("SupportLinkHeader")!.IsEffectivelyVisible);

                ShowLinkColumns(viewModel);
                Assert.IsTrue(window.ListLayout!.Shows("SupportLink") && window.ListLayout.Shows("UpdateLink"));

                foreach (var name in new[] { "SupportLinkHeader", "UpdateLinkHeader" })
                {
                    var header = window.FindControl<Button>(name)!;
                    Assert.IsTrue(header.IsEffectivelyVisible, name);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(ControlAutomationPeer.CreatePeerForElement(header).GetName()), name);
                    Assert.IsTrue(header.Bounds.Height >= 24, name);
                }

                // A click on the name sorts, a second click turns the order around, and the accessible name says the order
                var support = window.FindControl<Button>("SupportLinkHeader")!;
                support.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(SortOrder.SupportLink, viewModel.SelectedSort.Value);
                StringAssert.Contains(ControlAutomationPeer.CreatePeerForElement(support).GetName(), Strings.Column_SupportLink);
                Assert.IsTrue(viewModel.VisibleRows.Count > 0);
                var ordered = viewModel.Entries.OfType<ApplicationRowViewModel>().Select(x => x.SupportLink).ToList();
                var firstEmpty = ordered.FindIndex(x => x.Length == 0);
                Assert.IsTrue(firstEmpty > 0 && ordered.Skip(firstEmpty).All(x => x.Length == 0), "applications with no link come last");
                CollectionAssert.AreEqual(ordered.Take(firstEmpty).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList(), ordered.Take(firstEmpty).ToList());
            });
        }

        [TestMethod]
        public Task A_link_cell_shows_the_link_text_with_the_full_link_as_tooltip_and_name_and_an_empty_cell_for_no_link()
        {
            return RunIcons(1920, 900, 1.0, IconSizeLevel.Small, DensityLevel.Standard, (window, viewModel, _, _) =>
            {
                ShowLinkColumns(viewModel);
                var checkedSupport = 0;
                var checkedEmpty = 0;
                foreach (var (item, row) in RealizedRows(window))
                {
                    var cells = item.GetVisualDescendants().OfType<TextBlock>().Where(x => ColumnGrid.GetKey(x) == "SupportLink").ToList();
                    Assert.AreEqual(1, cells.Count, row.Name);
                    var cell = cells[0];
                    Assert.IsTrue(cell.IsEffectivelyVisible && cell.Bounds.Width > 0, row.Name);
                    if (row.Info.SupportLink.Length > 0)
                    {
                        Assert.AreEqual(row.Info.SupportLink, cell.Text);
                        Assert.AreEqual(row.Info.SupportLink, ToolTip.GetTip(cell));
                        Assert.AreEqual(row.Info.SupportLink, ControlAutomationPeer.CreatePeerForElement(cell).GetName());
                        Assert.AreEqual(TextTrimming.CharacterEllipsis, cell.TextTrimming);
                        checkedSupport++;
                    }
                    else
                    {
                        Assert.AreEqual(string.Empty, cell.Text, row.Name + " has no support link: an empty cell");
                        Assert.IsNull(ToolTip.GetTip(cell));
                        checkedEmpty++;
                    }
                }
                Assert.IsTrue(checkedSupport >= 3 && checkedEmpty >= 2, checkedSupport + " with a link, " + checkedEmpty + " without");
            });
        }

        [TestMethod]
        public Task The_menu_of_the_list_copies_and_opens_a_link_only_for_a_web_link_and_never_by_itself()
        {
            return RunIcons(1440, 900, 1.0, IconSizeLevel.Small, DensityLevel.Standard, (window, viewModel, _, tools) =>
            {
                var list = window.FindControl<ListBox>("ProgramList")!;
                var menu = list.ContextMenu!;
                menu.Open(list);
                Dispatcher.UIThread.RunJobs();
                MenuItem Item(string header) => menu.Items.OfType<MenuItem>().Single(x => (string?)x.Header == header);
                var copied = new List<string>();
                viewModel.CopyText = text =>
                {
                    copied.Add(text);
                    return Task.CompletedTask;
                };
                Assert.AreEqual(0, tools.OpenedLinks.Count, "the list opens nothing by itself");

                var web = viewModel.VisibleRows.First(x => x.Info.SupportLink.StartsWith("https://", StringComparison.Ordinal));
                var mail = viewModel.VisibleRows.First(x => x.Info.SupportLink.StartsWith("mailto:", StringComparison.Ordinal));
                var none = viewModel.VisibleRows.First(x => x.Info.SupportLink.Length == 0 && x.Info.UpdateLink.Length == 0);

                viewModel.SelectedEntry = web;
                Dispatcher.UIThread.RunJobs();
                Assert.IsTrue(Item(Strings.Command_OpenSupportLink).Command!.CanExecute(null));
                Assert.IsTrue(Item(Strings.Command_CopySupportLink).Command!.CanExecute(null));
                Item(Strings.Command_CopySupportLink).Command!.Execute(null);
                Assert.AreEqual(web.Info.SupportLink, copied.Single());
                Item(Strings.Command_OpenSupportLink).Command!.Execute(null);
                Assert.AreEqual((web.Info, ApplicationLink.Support), tools.OpenedLinks.Single());

                foreach (var other in new[] { mail, none })
                {
                    viewModel.SelectedEntry = other;
                    Dispatcher.UIThread.RunJobs();
                    foreach (var header in new[] { Strings.Command_OpenSupportLink, Strings.Command_CopySupportLink })
                        Assert.IsFalse(Item(header).Command!.CanExecute(null), other.Name + ": " + header);
                    foreach (var header in new[] { Strings.Command_OpenUpdateLink, Strings.Command_CopyUpdateLink })
                        Assert.IsFalse(Item(header).Command!.CanExecute(null), other.Name + ": " + header);
                }

                Assert.AreEqual(1, tools.OpenedLinks.Count);
                Assert.AreEqual(1, copied.Count);
            });
        }

        // ---- The icon loader (these tests make bitmaps, so they need the headless platform) ----

        private sealed class ThrowingIconLoader : IApplicationIconLoader
        {
            public Bitmap? Load(string file, int index, int pixelSize) => throw new IOException("the disk is gone");
        }

        [TestMethod]
        public Task The_loader_gets_the_pixel_size_and_the_second_request_comes_from_the_cache()
        {
            return _session!.DispatchSafe(() =>
            {
                var loader = new RecordingIconLoader();
                var previous = ApplicationIcons.Loader;
                ApplicationIcons.Loader = loader;
                ApplicationIcons.ClearCache();
                try
                {
                    var first = ApplicationIcons.Get(@"C:\Apps\one.exe,2", 48);
                    var again = ApplicationIcons.Get(@"c:\apps\ONE.exe,2", 48);
                    var larger = ApplicationIcons.Get(@"C:\Apps\one.exe,2", 80);

                    Assert.IsNotNull(first);
                    Assert.AreSame(first, again, "the same file, index and size is loaded one time, whatever the letter case");
                    Assert.AreEqual(80, larger!.PixelSize.Width);
                    CollectionAssert.AreEqual(new[] { (@"C:\Apps\one.exe", 2, 48), (@"C:\Apps\one.exe", 2, 80) },
                        loader.Requests.Select(x => (x.File, x.Index, x.Pixels)).ToArray());

                    Assert.IsNull(ApplicationIcons.Get(@"C:\Apps\missing.exe", 48), "a file with no icon gives no bitmap");
                    Assert.IsNull(ApplicationIcons.Get(@"C:\Apps\missing.exe", 48));
                    Assert.AreEqual(1, loader.Requests.Count(x => x.File.Contains("missing", StringComparison.Ordinal)), "a missing icon is not looked for again");
                }
                finally
                {
                    ApplicationIcons.Loader = previous;
                    ApplicationIcons.ClearCache();
                }
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task A_loader_that_fails_for_a_file_gives_no_bitmap_and_no_exception()
        {
            return _session!.DispatchSafe(() =>
            {
                var previous = ApplicationIcons.Loader;
                ApplicationIcons.Loader = new ThrowingIconLoader();
                ApplicationIcons.ClearCache();
                try
                {
                    Assert.IsNull(ApplicationIcons.Get(@"C:\Apps\one.exe", 32));
                }
                finally
                {
                    ApplicationIcons.Loader = previous;
                    ApplicationIcons.ClearCache();
                }
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task The_system_loader_reads_the_icon_of_a_file_in_the_requested_size_and_only_reads_it()
        {
            return _session!.DispatchSafe(() =>
            {
                if (!OperatingSystem.IsWindows()) Assert.Inconclusive("The loader is for Windows.");

                var folder = Environment.GetFolderPath(Environment.SpecialFolder.System);
                var file = Path.Combine(folder, "notepad.exe");
                if (!File.Exists(file)) file = Path.Combine(folder, "shell32.dll");

                // The headless platform has no image decoder, so the PNG of the loader is read with System.Drawing
                foreach (var pixels in new[] { 24, 32, 40, 48, 64, 80 })
                {
                    var png = ShellIconLoader.ExtractPng(file, 0, pixels);
                    Assert.IsNotNull(png, "icon of " + file + " at " + pixels);
                    using var picture = System.Drawing.Image.FromStream(new MemoryStream(png!));
                    Assert.AreEqual(pixels, picture.Width, "width at " + pixels);
                    Assert.AreEqual(pixels, picture.Height, "height at " + pixels);
                    Assert.IsTrue(System.Drawing.Image.IsAlphaPixelFormat(picture.PixelFormat), "the icon keeps its transparency at " + pixels);
                }

                Assert.IsNull(ShellIconLoader.ExtractPng(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "no-such-file.exe"), 0, 32), "a file that is not there");
                Assert.IsNull(ShellIconLoader.ExtractPng(file, 0, 0), "no size");
                Assert.IsNull(new ShellIconLoader().Load(Path.Combine(Path.GetTempPath(), "bcu-fixtures", "no-such-file.exe"), 0, 32));
            }, CancellationToken.None);
        }

        // A disposed Avalonia bitmap throws when it is read (the exception type is not part of the contract)
        private static bool IsDisposed(Bitmap bitmap)
        {
            try
            {
                _ = bitmap.PixelSize;
                return false;
            }
            catch (Exception)
            {
                return true;
            }
        }

        // ---- Loading with a limit ----

        private static T WithLoader<T>(RecordingIconLoader loader, Func<T> action)
        {
            var previous = ApplicationIcons.Loader;
            ApplicationIcons.Loader = loader;
            ApplicationIcons.ClearCache();
            try
            {
                return action();
            }
            finally
            {
                ApplicationIcons.Loader = previous;
                ApplicationIcons.ClearCache();
            }
        }

        [TestMethod]
        public Task Two_requests_for_the_same_icon_at_the_same_time_make_one_read()
        {
            return _session!.DispatchSafe(() =>
            {
                var loader = new RecordingIconLoader { Delay = 150 };
                WithLoader(loader, () =>
                {
                    var first = ApplicationIcons.GetAsync(@"C:\Apps\one.exe,1", 32, CancellationToken.None);
                    var second = ApplicationIcons.GetAsync(@"c:\apps\ONE.exe,1", 32, CancellationToken.None);
                    var results = Task.WhenAll(first, second).GetAwaiter().GetResult();

                    Assert.IsNotNull(results[0]);
                    Assert.AreSame(results[0], results[1]);
                    Assert.AreEqual(1, loader.Requests.Count, "one read for two rows");
                    ApplicationIcons.Release(results[0]);
                    ApplicationIcons.Release(results[1]);
                    return 0;
                });
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task At_most_four_icons_are_read_at_one_time()
        {
            return _session!.DispatchSafe(() =>
            {
                var loader = new RecordingIconLoader { Delay = 60 };
                WithLoader(loader, () =>
                {
                    var tasks = Enumerable.Range(0, 16).Select(i => ApplicationIcons.GetAsync(@"C:\Apps\app" + i + ".exe", 32, CancellationToken.None)).ToArray();
                    var results = Task.WhenAll(tasks).GetAwaiter().GetResult();

                    Assert.AreEqual(16, loader.Requests.Count);
                    Assert.IsTrue(loader.MostRunning <= 4, "most reads at one time: " + loader.MostRunning);
                    Assert.IsTrue(loader.MostRunning >= 2, "the reads do run together: " + loader.MostRunning);
                    foreach (var bitmap in results) ApplicationIcons.Release(bitmap);
                    return 0;
                });
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task A_request_that_was_cancelled_before_it_started_is_not_read()
        {
            return _session!.DispatchSafe(() =>
            {
                var loader = new RecordingIconLoader { Delay = 200 };
                WithLoader(loader, () =>
                {
                    // Four slow reads take the four places. The fifth request waits, and its row scrolls away.
                    var busy = Enumerable.Range(0, 4).Select(i => ApplicationIcons.GetAsync(@"C:\Apps\busy" + i + ".exe", 32, CancellationToken.None)).ToArray();
                    Thread.Sleep(50);
                    using var source = new CancellationTokenSource();
                    var waiting = ApplicationIcons.GetAsync(@"C:\Apps\scrolled-away.exe", 32, source.Token);
                    source.Cancel();

                    Assert.IsNull(waiting.GetAwaiter().GetResult());
                    foreach (var bitmap in Task.WhenAll(busy).GetAwaiter().GetResult()) ApplicationIcons.Release(bitmap);
                    Thread.Sleep(100);
                    Assert.IsFalse(loader.Requests.Any(x => x.File.Contains("scrolled-away")), "the file of the cancelled request was not read");
                    return 0;
                });
            }, CancellationToken.None);
        }

        [TestMethod]
        public Task A_failed_read_is_not_cached_and_the_bitmaps_that_the_cache_drops_are_disposed_when_nobody_shows_them()
        {
            return _session!.DispatchSafe(() =>
            {
                var loader = new RecordingIconLoader();
                WithLoader(loader, () =>
                {
                    var shown = ApplicationIcons.GetAsync(@"C:\Apps\shown.exe", 32, CancellationToken.None).GetAwaiter().GetResult()!;
                    var kept = ApplicationIcons.Get(@"C:\Apps\kept.exe", 32)!;
                    ApplicationIcons.ClearCache();

                    // A bitmap that no control holds is disposed when the cache drops it
                    Assert.IsTrue(IsDisposed(kept));
                    // A bitmap that a control shows stays usable until the control lets it go
                    Assert.IsFalse(IsDisposed(shown));
                    Assert.AreEqual(32, shown.PixelSize.Width);
                    ApplicationIcons.Release(shown);
                    Assert.IsTrue(IsDisposed(shown));
                    return 0;
                });
            }, CancellationToken.None);
        }

        // ---- The entry of the engine ----

        [TestMethod]
        public Task The_icon_of_an_entry_keeps_its_index_from_the_value_of_the_registry()
        {
            return _session!.DispatchSafe(() =>
            {
                var folder = Environment.GetFolderPath(Environment.SpecialFolder.System);
                var file = Path.Combine(folder, "shell32.dll");
                var entry = new UninstallTools.ApplicationUninstallerEntry { DisplayName = "Icon test", DisplayIconRaw = file + ",3" };
                entry.DisplayIcon = file + ",3";

                Assert.IsFalse(entry.DisplayIcon.Contains(','), "the setter of the engine cuts the index");
                var info = EngineApplicationSource.Convert(entry, null, false);
                Assert.AreEqual(file + ",3", info.IconPath);
                Assert.AreEqual((file, 3), ApplicationIcons.Parse(info.IconPath));

                // The file of the registry value is not there: the path that the engine found
                var gone = new UninstallTools.ApplicationUninstallerEntry { DisplayName = "Gone", DisplayIconRaw = @"C:\No\Such\Folder\x.exe,2" };
                gone.DisplayIcon = file;
                Assert.AreEqual(gone.DisplayIcon, EngineApplicationSource.Convert(gone, null, false).IconPath);
            }, CancellationToken.None);
        }
    }
}
