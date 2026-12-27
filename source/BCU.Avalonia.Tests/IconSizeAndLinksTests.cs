using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.Themes;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using static BCU.AvaloniaUI.Tests.TestData;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The icon size setting (request 685), and the support link and update link columns (request 323). The
    ///     settings tests write only below the fixture folder in the temporary folder, and no test reads or writes the
    ///     settings file of the user. No test starts a program or opens a web page: the start is replaced.
    /// </summary>
    [TestClass]
    public class IconSizeAndLinksTests
    {
        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-icons-links", Guid.NewGuid().ToString("N"));

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
            ApplicationIcons.Loader = OperatingSystem.IsWindows() ? new ShellIconLoader() : null;
            ApplicationIcons.ClearCache();
        }

        private static string WriteFile(string name, string content)
        {
            var path = Path.Combine(FixtureRoot, name, JsonSettingsStore.FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            return path;
        }

        // ---- The icon size setting ----

        [TestMethod]
        public void The_default_icon_size_is_small_the_size_the_list_always_had()
        {
            Assert.AreEqual(IconSizeLevel.Small, new AppSettings().IconSize);
            Assert.AreEqual(0, (int)IconSizeLevel.Small);
            Assert.AreEqual(IconSizeLevel.Small, new MainWindowViewModel(new FakeApplicationSource()).IconSize);
            Assert.AreEqual(24d, AppIconSize.SizeOf(IconSizeLevel.Small));
        }

        [TestMethod]
        public void The_icon_size_is_saved_as_text_and_read_back()
        {
            var path = Path.Combine(FixtureRoot, "icon-size", JsonSettingsStore.FileName);
            new JsonSettingsStore(path).Save(new AppSettings { IconSize = IconSizeLevel.Large });

            StringAssert.Contains(File.ReadAllText(path), "\"IconSize\": \"Large\"");
            Assert.AreEqual(IconSizeLevel.Large, new JsonSettingsStore(path).Load().IconSize);
        }

        [TestMethod]
        public void An_icon_size_that_is_not_a_level_gives_small_and_keeps_the_other_settings()
        {
            foreach (var text in new[] { "\"Huge\"", "\"\"", "7", "-1", "true", "[1]", "null", "{}" })
            {
                var path = WriteFile("icon-size-bad", "{ \"Theme\": \"Dark\", \"IconSize\": " + text + ", \"HideMicrosoft\": true }");

                var loaded = new JsonSettingsStore(path).Load();
                Assert.AreEqual(IconSizeLevel.Small, loaded.IconSize, text);
                Assert.AreEqual(ThemeChoice.Dark, loaded.Theme, text);
                Assert.IsTrue(loaded.HideMicrosoft, text);
            }

            Assert.AreEqual(IconSizeLevel.Small, new AppSettings { IconSize = (IconSizeLevel)9 }.Sanitized().IconSize);
            Assert.AreEqual(IconSizeLevel.Medium, new JsonSettingsStore(WriteFile("icon-size-case", "{ \"IconSize\": \"medium\" }")).Load().IconSize);
            Assert.AreEqual(IconSizeLevel.Small, new JsonSettingsStore(WriteFile("icon-size-missing", "{ \"Theme\": \"Dark\" }")).Load().IconSize);
        }

        [TestMethod]
        public void The_view_model_offers_three_sizes_keeps_the_choice_and_saves_it()
        {
            var store = new InMemorySettingsStore();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, store);

            CollectionAssert.AreEqual(new[] { Strings.IconSize_Small, Strings.IconSize_Medium, Strings.IconSize_Large },
                viewModel.IconSizeOptions.Select(x => x.Label).ToArray());
            Assert.AreEqual(IconSizeLevel.Small, viewModel.SelectedIconSize.Value);

            var changed = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            viewModel.SelectedIconSize = viewModel.IconSizeOptions[2];
            Assert.AreEqual(IconSizeLevel.Large, viewModel.IconSize);
            Assert.AreEqual(IconSizeLevel.Large, store.Load().IconSize);
            CollectionAssert.Contains(changed, nameof(MainWindowViewModel.IconSize));

            // A list control sets null while its items change: the size stays
            viewModel.SelectedIconSize = null!;
            Assert.AreEqual(IconSizeLevel.Large, viewModel.IconSize);

            // The saved size comes back with the next window
            Assert.AreEqual(IconSizeLevel.Large, new MainWindowViewModel(new FakeApplicationSource(), null, store).IconSize);
        }

        [TestMethod]
        public void The_size_files_replace_only_the_icon_key_and_the_sizes_are_on_the_four_pixel_grid()
        {
            var ns = XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml");
            double Read(string relative, string key)
            {
                var root = XDocument.Load(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "BCU.Avalonia", relative)).Root!;
                return double.Parse(root.Elements().Single(x => (string?)x.Attribute(ns + "Key") == key).Value.Trim(), System.Globalization.CultureInfo.InvariantCulture);
            }

            Assert.AreEqual(AppIconSize.SizeOf(IconSizeLevel.Small), Read(Path.Combine("Themes", "DesignTokens.axaml"), "RowIconSize"));
            Assert.AreEqual(AppIconSize.SizeOf(IconSizeLevel.Medium), Read(Path.Combine("Themes", "IconSize", "Medium.axaml"), "RowIconSize"));
            Assert.AreEqual(AppIconSize.SizeOf(IconSizeLevel.Large), Read(Path.Combine("Themes", "IconSize", "Large.axaml"), "RowIconSize"));
            foreach (var level in Enum.GetValues<IconSizeLevel>())
                Assert.AreEqual(0d, AppIconSize.SizeOf(level) % 4, level.ToString());
            Assert.IsNull(AppIconSize.FileOf(IconSizeLevel.Small));
            foreach (var file in new[] { "Medium.axaml", "Large.axaml" })
            {
                var root = XDocument.Load(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "BCU.Avalonia", "Themes", "IconSize", file)).Root!;
                Assert.AreEqual(1, root.Elements().Count(), file + " holds one key");
            }
        }

        private static string ThisFile([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

        // ---- The icon is requested at its size times the display scale ----

        [TestMethod]
        [DataRow(24d, 1d, 24)]
        [DataRow(24d, 1.25, 30)]
        [DataRow(24d, 1.5, 36)]
        [DataRow(24d, 2d, 48)]
        [DataRow(32d, 1d, 32)]
        [DataRow(32d, 1.25, 40)]
        [DataRow(32d, 1.5, 48)]
        [DataRow(32d, 2d, 64)]
        [DataRow(40d, 1d, 40)]
        [DataRow(40d, 1.25, 50)]
        [DataRow(40d, 1.5, 60)]
        [DataRow(40d, 2d, 80)]
        [DataRow(40d, 4d, 160)]
        public void The_pixel_size_is_the_size_times_the_scale(double size, double scale, int expected)
        {
            Assert.AreEqual(expected, ApplicationIcons.PixelSize(size, scale));
        }

        [TestMethod]
        public void The_pixel_size_never_leaves_its_range_for_a_value_that_is_not_a_size()
        {
            Assert.AreEqual(1, ApplicationIcons.PixelSize(double.NaN, 1));
            Assert.AreEqual(1, ApplicationIcons.PixelSize(0, 1));
            Assert.AreEqual(1, ApplicationIcons.PixelSize(-4, 1));
            Assert.AreEqual(24, ApplicationIcons.PixelSize(24, 0), "no scale counts as 1");
            Assert.AreEqual(24, ApplicationIcons.PixelSize(24, double.NaN));
            Assert.AreEqual(256, ApplicationIcons.PixelSize(100000, 4));
        }

        [TestMethod]
        [DataRow(@"C:\Program Files\App\app.exe", @"C:\Program Files\App\app.exe", 0)]
        [DataRow(@"C:\Program Files\App\app.exe,0", @"C:\Program Files\App\app.exe", 0)]
        [DataRow(@"C:\Program Files\App\app.exe,3", @"C:\Program Files\App\app.exe", 3)]
        [DataRow("\"C:\\Program Files\\App\\app.exe\",-101", @"C:\Program Files\App\app.exe", -101)]
        [DataRow("\"C:\\Program Files\\App\\app.exe\"", @"C:\Program Files\App\app.exe", 0)]
        [DataRow("  d:/Apps/tool.ico  ", "d:/Apps/tool.ico", 0)]
        [DataRow(@"C:\Program Files\App, Inc\app.ico", @"C:\Program Files\App, Inc\app.ico", 0)]
        public void The_icon_text_gives_the_file_and_the_index(string text, string file, int index)
        {
            var parsed = ApplicationIcons.Parse(text);

            Assert.IsNotNull(parsed, text);
            Assert.AreEqual(file, parsed!.Value.File);
            Assert.AreEqual(index, parsed.Value.Index);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(@"\\server\share\app.exe,0")]
        [DataRow(@"\\?\C:\app.exe")]
        [DataRow(@"\\.\C:\app.exe")]
        [DataRow(@"app.exe")]
        [DataRow(@"..\app.exe")]
        [DataRow(@"C:app.exe")]
        [DataRow("https://example.com/app.ico")]
        [DataRow("C:\\app\0.exe")]
        public void A_network_path_a_relative_path_and_other_text_name_no_icon_file(string? text)
        {
            Assert.IsNull(ApplicationIcons.Parse(text));
        }

        [TestMethod]
        public void A_network_path_never_reaches_the_loader()
        {
            var loader = new RecordingIconLoader();
            var previous = ApplicationIcons.Loader;
            ApplicationIcons.Loader = loader;
            ApplicationIcons.ClearCache();
            try
            {
                Assert.IsNull(ApplicationIcons.Get(@"\\server\share\app.exe", 32));
                Assert.IsNull(ApplicationIcons.Get(string.Empty, 32));
                Assert.AreEqual(0, loader.Requests.Count);
            }
            finally
            {
                ApplicationIcons.Loader = previous;
                ApplicationIcons.ClearCache();
            }
        }

        [TestMethod]
        [DataRow(@"C:\App\app.exe,1", @"C:\App\app.exe", 1)]
        [DataRow(@"C:\App\app.exe,-5", @"C:\App\app.exe", -5)]
        [DataRow("\"C:\\App\\app.exe\",2", @"C:\App\app.exe", 2)]
        [DataRow("\"C:\\Program Files\\App\\app.exe\"", @"C:\Program Files\App\app.exe", 0)]
        public void The_icon_text_of_the_registry_gives_the_file_and_the_index(string text, string file, int index)
        {
            Assert.AreEqual((file, index), ApplicationIcons.Parse(text));
        }

        [TestMethod]
        public void Environment_variables_are_expanded_before_the_check_of_the_drive()
        {
            var parsed = ApplicationIcons.Parse(@"%SystemRoot%\system32\x.dll,3");

            Assert.IsNotNull(parsed);
            Assert.AreEqual(3, parsed!.Value.Index);
            Assert.AreEqual(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\system32\x.dll"), parsed.Value.File);
            Assert.IsTrue(parsed.Value.File.Length > 3 && parsed.Value.File[1] == ':');

            // A variable that expands to a network path or that is not defined names no icon
            Assert.IsNull(ApplicationIcons.Parse(@"%BCU_NO_SUCH_VARIABLE_7%\x.dll,3"));
        }

        [TestMethod]
        public void The_value_of_the_registry_with_the_index_is_chosen_when_its_file_is_there()
        {
            // The engine keeps only the file of its own icon value: the index is in the value of the registry
            Assert.AreEqual(@"C:\App\app.exe,1", ApplicationIcons.Choose(@" C:\App\app.exe,1 ", @"C:\App\app.exe", _ => true));
            Assert.AreEqual(@"C:\Other\found.exe", ApplicationIcons.Choose(@"C:\App\app.exe,1", @"C:\Other\found.exe", _ => false), "the file of the registry is gone: the file that the engine found");
            Assert.AreEqual(@"C:\Other\found.exe", ApplicationIcons.Choose(null, @"C:\Other\found.exe", _ => true));
            Assert.AreEqual(string.Empty, ApplicationIcons.Choose(null, null));
        }

        [TestMethod]
        public void A_file_on_a_drive_that_is_not_fixed_is_not_read()
        {
            var loader = new RecordingIconLoader();
            var previous = (ApplicationIcons.Loader, ApplicationIcons.DriveCheck);
            ApplicationIcons.Loader = loader;
            ApplicationIcons.DriveCheck = file => !file.StartsWith("Z:", StringComparison.OrdinalIgnoreCase);
            ApplicationIcons.ClearCache();
            try
            {
                Assert.IsNull(ApplicationIcons.Get(@"Z:\mapped\app.exe", 32), "a mapped network drive");
                Assert.IsNull(ApplicationIcons.GetAsync(@"Z:\mapped\app.exe", 32, CancellationToken.None).GetAwaiter().GetResult());
                Assert.AreEqual(0, loader.Requests.Count);
            }
            finally
            {
                (ApplicationIcons.Loader, ApplicationIcons.DriveCheck) = previous;
                ApplicationIcons.ClearCache();
            }
        }

        [TestMethod]
        public void The_default_drive_check_accepts_the_system_drive_and_refuses_a_drive_that_is_not_there()
        {
            var system = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe");
            Assert.IsTrue(ApplicationIcons.DriveCheck(system));
            Assert.IsFalse(ApplicationIcons.DriveCheck(@"\\server\share\app.exe"));
        }

        [TestMethod]
        public void A_loader_that_throws_any_exception_gives_no_bitmap_and_is_asked_again()
        {
            var loader = new ThrowOnceLoader(new DivideByZeroException("damaged"));
            var previous = ApplicationIcons.Loader;
            ApplicationIcons.Loader = loader;
            ApplicationIcons.ClearCache();
            try
            {
                Assert.IsNull(ApplicationIcons.Get(@"C:\Apps\one.exe", 32));
                Assert.IsNull(ApplicationIcons.Get(@"C:\Apps\one.exe", 32));
                // The failure is not remembered as "no icon": the second request read the file again
                Assert.AreEqual(2, loader.Calls);
            }
            finally
            {
                ApplicationIcons.Loader = previous;
                ApplicationIcons.ClearCache();
            }
        }

        private sealed class ThrowOnceLoader : IApplicationIconLoader
        {
            private readonly Exception _failure;
            public ThrowOnceLoader(Exception failure) => _failure = failure;
            public int Calls;

            public Avalonia.Media.Imaging.Bitmap? Load(string file, int index, int pixelSize)
            {
                Calls++;
                throw _failure;
            }
        }

        // ---- The links ----

        private static MainWindowViewModel WithLinks(FakeApplicationTools tools, out ApplicationRowViewModel row, string support, string update)
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[]
            {
                App("Linked") with { SupportLink = support, UpdateLink = update },
                App("Plain")
            }), null, new InMemorySettingsStore(), tools);
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            row = viewModel.VisibleRows.Single(x => x.Name == "Linked");
            viewModel.SelectedEntry = row;
            return viewModel;
        }

        [TestMethod]
        public void The_link_columns_are_hidden_by_default_after_the_website_and_in_the_column_chooser()
        {
            foreach (var column in new[] { ListColumn.SupportLink, ListColumn.UpdateLink })
            {
                var state = ListColumns.Defaults.Single(x => x.Column == column);
                Assert.IsFalse(state.IsVisible, column + " is hidden by default");
                Assert.IsTrue(ListColumns.Defaults.ToList().IndexOf(state) > ListColumns.Defaults.ToList().FindIndex(x => x.Column == ListColumn.Website));
                Assert.AreNotEqual(column.ToString(), ListColumnNames.Of(column), "the column has a name of its own");
                Assert.IsFalse(ListColumnRulesAlwaysShows(column));
            }

            Assert.AreEqual(Strings.Column_SupportLink, ListColumnNames.Of(ListColumn.SupportLink));
            Assert.AreEqual(Strings.Column_UpdateLink, ListColumnNames.Of(ListColumn.UpdateLink));

            var chooser = new ColumnChooserViewModel(ListColumns.Defaults, _ => { });
            Assert.IsFalse(chooser.Items.Single(x => x.Column == ListColumn.SupportLink).IsVisible);
            Assert.IsFalse(chooser.Items.Single(x => x.Column == ListColumn.UpdateLink).IsVisible);
        }

        private static bool ListColumnRulesAlwaysShows(ListColumn column) => Views.ListColumnRules.AlwaysShows(column);

        [TestMethod]
        public void Settings_of_an_older_version_get_the_two_link_columns_hidden_and_a_chosen_column_comes_back()
        {
            // A file from before the two columns existed: the shown columns are named, the new ones are not
            var settings = new ColumnSettings { Shown = new[] { new ColumnSetting(ListColumn.Name, 0), new ColumnSetting(ListColumn.Size, 72) } };
            var columns = ListColumns.FromSettings(settings);
            Assert.IsFalse(columns.Single(x => x.Column == ListColumn.SupportLink).IsVisible);

            var chosen = ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Name, true, 0),
                new ColumnState(ListColumn.UpdateLink, true, 300)
            });
            var saved = ListColumns.ToSettings(chosen)!;
            CollectionAssert.AreEqual(new[] { ListColumn.Name, ListColumn.UpdateLink }, saved.Shown.Select(x => x.Column).ToArray());
            Assert.IsTrue(ListColumns.FromSettings(saved).Single(x => x.Column == ListColumn.UpdateLink).IsVisible);
        }

        [TestMethod]
        public void A_cell_shows_the_trimmed_link_and_an_empty_cell_when_there_is_none()
        {
            var viewModel = WithLinks(new FakeApplicationTools(), out var row, "  https://support.example.com/help  ", "");
            var plain = viewModel.VisibleRows.Single(x => x.Name == "Plain");

            Assert.AreEqual("https://support.example.com/help", row.SupportLink);
            Assert.AreEqual("https://support.example.com/help", row.SupportLinkTip, "the full link is the tooltip and the accessible name");
            Assert.AreEqual("https://support.example.com/help", row.ColumnText(ListColumn.SupportLink));
            Assert.AreEqual(string.Empty, row.UpdateLink);
            Assert.IsNull(row.UpdateLinkTip, "no empty tooltip");
            Assert.AreEqual(string.Empty, plain.ColumnText(ListColumn.SupportLink));
            Assert.AreEqual(string.Empty, plain.ColumnText(ListColumn.UpdateLink));
            StringAssert.Contains(row.DetailsText(), Strings.Column_SupportLink);
            StringAssert.Contains(row.DetailsText(), "https://support.example.com/help");
        }

        [TestMethod]
        [DataRow("https://support.example.com/help", true)]
        [DataRow("http://support.example.com/help?x=1&y=2", true)]
        [DataRow("HTTPS://SUPPORT.EXAMPLE.COM", true)]
        [DataRow("file:///C:/Windows/System32/calc.exe", false)]
        [DataRow(@"C:\Windows\System32\calc.exe", false)]
        [DataRow(@"\\server\share\x.exe", false)]
        [DataRow("javascript:alert(1)", false)]
        [DataRow("mailto:support@example.com", false)]
        [DataRow("ftp://ftp.example.com/", false)]
        [DataRow("ms-settings:windowsupdate", false)]
        [DataRow("search-ms:query=x", false)]
        [DataRow("www.example.com", false)]
        [DataRow("example.com/support", false)]
        [DataRow("http://user:secret@example.com/", false)]
        [DataRow("https://example.com/a b", false)]
        [DataRow("https://example.com/\"&calc", false)]
        [DataRow("", false)]
        public void Only_an_http_or_https_link_can_be_opened_or_copied(string link, bool allowed)
        {
            foreach (var kind in new[] { ApplicationLink.Support, ApplicationLink.Update })
            {
                var tools = new FakeApplicationTools();
                var viewModel = WithLinks(tools, out var row, kind == ApplicationLink.Support ? link : string.Empty, kind == ApplicationLink.Update ? link : string.Empty);
                var copied = new List<string>();
                viewModel.CopyText = text =>
                {
                    copied.Add(text);
                    return Task.CompletedTask;
                };
                var open = kind == ApplicationLink.Support ? viewModel.OpenSupportLinkCommand : viewModel.OpenUpdateLinkCommand;
                var copy = kind == ApplicationLink.Support ? viewModel.CopySupportLinkCommand : viewModel.CopyUpdateLinkCommand;

                Assert.AreEqual(allowed, viewModel.CanOpenLink(kind), link + " open");
                Assert.AreEqual(allowed, viewModel.CanCopyLink(kind), link + " copy");
                Assert.AreEqual(allowed, open.CanExecute(null), link + " open command");
                Assert.AreEqual(allowed, copy.CanExecute(null), link + " copy command");

                open.Execute(null);
                viewModel.CopyLinkAsync(kind).GetAwaiter().GetResult();
                Assert.AreEqual(allowed ? 1 : 0, tools.OpenedLinks.Count, link + " opened");
                Assert.AreEqual(allowed ? 1 : 0, copied.Count, link + " copied");
                if (allowed) Assert.AreEqual(SafeLauncher.CheckUrl(link, out _), copied[0], "the copy is the checked form that Open starts");
            }
        }

        [TestMethod]
        public void A_link_is_never_opened_by_the_list_and_only_the_command_of_the_user_opens_it()
        {
            var tools = new FakeApplicationTools();
            var viewModel = WithLinks(tools, out var row, "https://support.example.com/", "https://update.example.com/");

            // Loading, selecting, sorting and showing the columns opened nothing
            viewModel.SetColumns(ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Name, true, 0),
                new ColumnState(ListColumn.SupportLink, true, 200),
                new ColumnState(ListColumn.UpdateLink, true, 200)
            }));
            viewModel.SupportLinkColumn.SortCommand.Execute(null);
            Assert.AreEqual(0, tools.OpenedLinks.Count);
            Assert.AreEqual(0, tools.OpenedWebsites.Count);

            viewModel.OpenUpdateLinkCommand.Execute(null);
            Assert.AreEqual(1, tools.OpenedLinks.Count);
            Assert.AreEqual(ApplicationLink.Update, tools.OpenedLinks[0].Link);
            Assert.AreSame(row.Info, tools.OpenedLinks[0].Application);
            Assert.AreEqual(string.Format(Strings.Open_UpdateLinkDone, "Linked"), viewModel.StatusText);

            viewModel.OpenSupportLinkCommand.Execute(null);
            Assert.AreEqual(ApplicationLink.Support, tools.OpenedLinks[1].Link);
            Assert.AreEqual(string.Format(Strings.Open_SupportLinkDone, "Linked"), viewModel.StatusText);
        }

        [TestMethod]
        public void The_link_commands_follow_the_selected_application()
        {
            var tools = new FakeApplicationTools();
            var viewModel = WithLinks(tools, out _, "https://support.example.com/", "");
            Assert.IsTrue(viewModel.OpenSupportLinkCommand.CanExecute(null));
            Assert.IsFalse(viewModel.OpenUpdateLinkCommand.CanExecute(null));

            var raised = 0;
            viewModel.OpenSupportLinkCommand.CanExecuteChanged += (_, _) => raised++;
            viewModel.SelectedEntry = viewModel.VisibleRows.Single(x => x.Name == "Plain");
            Assert.IsTrue(raised > 0, "the command tells the menu that the selection changed");
            Assert.IsFalse(viewModel.OpenSupportLinkCommand.CanExecute(null));
            Assert.IsFalse(viewModel.CopySupportLinkCommand.CanExecute(null));
        }

        [TestMethod]
        public void A_failed_copy_is_a_problem_in_the_status_and_not_an_exception()
        {
            var viewModel = WithLinks(new FakeApplicationTools(), out _, "https://support.example.com/", "");
            viewModel.CopyText = _ => throw new InvalidOperationException("clipboard is busy");

            viewModel.CopyLinkAsync(ApplicationLink.Support).GetAwaiter().GetResult();

            StringAssert.Contains(viewModel.StatusText, "clipboard is busy");
        }

        [TestMethod]
        public void The_copy_of_a_link_reports_the_application()
        {
            var viewModel = WithLinks(new FakeApplicationTools(), out _, "https://support.example.com/", "");
            viewModel.CopyText = _ => Task.CompletedTask;

            viewModel.CopyLinkAsync(ApplicationLink.Support).GetAwaiter().GetResult();

            Assert.AreEqual(string.Format(Strings.Copy_LinkDone, "Linked"), viewModel.StatusText);
        }

        [TestMethod]
        public void Sorting_by_a_link_orders_the_links_and_puts_applications_with_no_link_last_in_both_orders()
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[]
            {
                App("A none"),
                App("B zeta") with { SupportLink = "https://z.example.com/" },
                App("C alpha") with { SupportLink = " https://a.example.com/ " },
                App("D none")
            }), null, new InMemorySettingsStore(), new FakeApplicationTools());
            viewModel.ReloadAsync().GetAwaiter().GetResult();

            viewModel.SupportLinkColumn.SortCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "C alpha", "B zeta", "A none", "D none" }, viewModel.Names());
            Assert.IsTrue(viewModel.SupportLinkColumn.IsSorted && viewModel.SupportLinkColumn.IsAscending);
            StringAssert.Contains(viewModel.SupportLinkColumn.AccessibleName, Strings.Column_SupportLink);

            viewModel.SupportLinkColumn.SortCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "B zeta", "C alpha", "A none", "D none" }, viewModel.Names());
            Assert.IsFalse(viewModel.SupportLinkColumn.IsAscending);

            viewModel.UpdateLinkColumn.SortCommand.Execute(null);
            Assert.IsTrue(viewModel.UpdateLinkColumn.IsSorted);
            Assert.IsFalse(viewModel.SupportLinkColumn.IsSorted);
            CollectionAssert.AreEqual(new[] { "A none", "B zeta", "C alpha", "D none" }, viewModel.Names(), "no link at all: the order is by name");
        }

        [TestMethod]
        public void The_sort_order_of_a_link_is_saved_and_the_sort_box_offers_it()
        {
            var store = new InMemorySettingsStore();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, store);
            CollectionAssert.IsSubsetOf(new[] { SortOrder.SupportLink, SortOrder.UpdateLink }, viewModel.SortOptions.Select(x => x.Value).ToArray());

            viewModel.UpdateLinkColumn.SortCommand.Execute(null);

            Assert.AreEqual(SortOrder.UpdateLink, store.Load().Sort);
            Assert.AreEqual(SortOrder.UpdateLink, new MainWindowViewModel(new FakeApplicationSource(), null, store).SelectedSort.Value);
        }

        // ---- The tools of the engine open a link with the checked address only ----

        [TestMethod]
        public void The_engine_tools_start_the_browser_with_the_checked_address_for_a_web_link_only()
        {
            var started = new List<ProcessStartInfo>();
            var tools = new EngineApplicationTools(new EngineSession(), new ToolSeams { StartProcess = started.Add });

            var web = App("Web") with { SupportLink = " https://support.example.com/a?b=1 ", UpdateLink = "http://update.example.com/" };
            Assert.IsNull(tools.OpenLink(web, ApplicationLink.Support));
            Assert.IsNull(tools.OpenLink(web, ApplicationLink.Update));
            Assert.AreEqual(2, started.Count);
            Assert.AreEqual("https://support.example.com/a?b=1", started[0].FileName);
            Assert.AreEqual("http://update.example.com/", started[1].FileName);
            Assert.IsTrue(started.All(x => x.UseShellExecute && x.Arguments.Length == 0));

            foreach (var bad in new[] { "file:///C:/Windows/notepad.exe", "cmd.exe /c calc", "mailto:a@b.c", "ms-settings:", @"\\server\x", "javascript:1", "www.example.com", "" })
            {
                var application = App("Bad") with { SupportLink = bad, UpdateLink = bad };
                Assert.IsFalse(tools.CanOpenLink(application, ApplicationLink.Support), bad);
                Assert.IsFalse(string.IsNullOrEmpty(tools.OpenLink(application, ApplicationLink.Update)), bad + " gives the reason");
            }

            Assert.AreEqual(2, started.Count, "no other link started anything");
        }

        // ---- The display text of a link ----

        [TestMethod]
        public void A_link_with_line_breaks_and_control_characters_shows_on_one_line()
        {
            var text = "https://example.com/a\r\nb\tc\u001b[31m\u0085d\u2028e";
            var shown = ApplicationLinks.Display("  " + text + "  ");

            Assert.IsFalse(shown.Any(char.IsControl), shown);
            Assert.IsFalse(shown.Contains('\n') || shown.Contains('\r') || shown.Contains('\t'));
            StringAssert.StartsWith(shown, "https://example.com/a");

            var viewModel = WithLinks(new FakeApplicationTools(), out var row, text, text);
            Assert.AreEqual(shown.Trim(), row.SupportLink);
            Assert.AreEqual(row.SupportLink, row.SupportLinkTip);
            Assert.AreEqual(row.SupportLink, row.ColumnText(ListColumn.SupportLink));
            Assert.AreEqual(text, row.Info.SupportLink.Trim(), "the full text stays in the data");
            Assert.IsFalse(row.DetailsText().Replace(Environment.NewLine, "").Contains('\n'));
        }

        [TestMethod]
        public void A_link_of_five_megabytes_is_cut_to_2048_characters_with_an_ellipsis()
        {
            var huge = "https://example.com/" + new string('a', 5 * 1024 * 1024);
            var shown = ApplicationLinks.Display(huge);

            Assert.IsTrue(shown.Length <= ApplicationLinks.MaximumDisplayLength + 1, shown.Length.ToString());
            Assert.IsTrue(shown.EndsWith("…", StringComparison.Ordinal));
            StringAssert.StartsWith(shown, "https://example.com/aaaa");

            var viewModel = WithLinks(new FakeApplicationTools(), out var row, huge, "  " + new string(' ', 1024 * 1024) + "https://example.com/u");
            Assert.AreEqual(shown, row.SupportLink);
            Assert.AreEqual(shown, row.SupportLinkTip);
            Assert.IsTrue(row.DetailsText().Length < 20000);
            // The link is far over the limit of a web address, so it is neither opened nor copied
            Assert.IsFalse(viewModel.CanOpenLink(ApplicationLink.Support));
            Assert.IsFalse(viewModel.CanCopyLink(ApplicationLink.Support));
            Assert.AreEqual(huge.Length, row.Info.SupportLink.Length, "the data keeps the whole text");
        }

        [TestMethod]
        [DataRow("", "")]
        [DataRow("   ", "")]
        [DataRow(null, "")]
        [DataRow("  https://a.example/  ", "https://a.example/")]
        public void The_display_text_of_a_short_link_is_the_trimmed_text(string? text, string expected)
        {
            Assert.AreEqual(expected, ApplicationLinks.Display(text));
        }

        [TestMethod]
        [DataRow("https://example.com/\u200Bpath")]
        [DataRow("https://example.com/\u202Epath")]
        [DataRow("https://exa\u200Bmple.com/")]
        public void A_link_with_an_invisible_character_is_neither_copied_nor_opened(string link)
        {
            var tools = new FakeApplicationTools();
            var viewModel = WithLinks(tools, out _, link, string.Empty);
            string? copied = null;
            viewModel.CopyText = text =>
            {
                copied = text;
                return Task.CompletedTask;
            };

            var canOpen = viewModel.CanOpenLink(ApplicationLink.Support);
            Assert.AreEqual(canOpen, viewModel.CanCopyLink(ApplicationLink.Support), "Copy and Open accept the same links");
            viewModel.CopyLinkAsync(ApplicationLink.Support).GetAwaiter().GetResult();

            // The characters U+200B (zero width space) and U+202E (right to left override) hide what an address says
            Assert.IsFalse(canOpen);
            Assert.IsNull(copied);
            viewModel.OpenSupportLinkCommand.Execute(null);
            Assert.AreEqual(0, tools.OpenedLinks.Count);
        }

        [TestMethod]
        public void The_copy_of_a_link_is_the_checked_form_that_Open_starts()
        {
            // A character outside ASCII in the path is escaped in the checked form, so the clipboard has plain ASCII
            var tools = new FakeApplicationTools();
            var viewModel = WithLinks(tools, out _, "https://example.com/caf\u00E9?q=1", string.Empty);
            string? copied = null;
            viewModel.CopyText = text =>
            {
                copied = text;
                return Task.CompletedTask;
            };

            viewModel.CopyLinkAsync(ApplicationLink.Support).GetAwaiter().GetResult();

            Assert.AreEqual("https://example.com/caf%C3%A9?q=1", copied);
            Assert.IsFalse(copied!.Any(x => x > 127));
        }
    }
}
