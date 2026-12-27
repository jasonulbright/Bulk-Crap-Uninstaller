using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The read-only commands of the main window with the sample tools: export, copy of the details, open
    ///     of the install folder and of the registry key, and the sort by a column.
    /// </summary>
    [TestClass]
    public class ListToolsViewModelTests
    {
        private const string Key = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Git";

        private static ApplicationInfo App(string name, string publisher = "Example Software", string version = "1.0", long size = 1024,
            DateTime? installed = null, CertificateState certificate = CertificateState.Verified, string folder = "", string key = "")
        {
            return new ApplicationInfo
            {
                Id = name, Name = name, Publisher = publisher, Version = version, SizeBytes = size, InstallDate = installed,
                Certificate = certificate, UninstallerKind = "NSIS", InstallLocation = folder, RegistryPath = key
            };
        }

        private static MainWindowViewModel Loaded(FakeApplicationTools? tools, ISettingsStore? store, params ApplicationInfo[] applications)
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(applications), null, store, tools);
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            viewModel.ShowGroups = false;
            return viewModel;
        }

        private static void Finish(Task task)
        {
            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(10)), "the command did not end");
        }

        // ---- Export ----

        [TestMethod]
        public void The_export_writes_the_shown_applications_when_none_is_checked()
        {
            var tools = new FakeApplicationTools();
            var viewModel = Loaded(tools, null, App("Git"), App("Edge"), App("Zip"));
            viewModel.SearchText = "i";
            viewModel.PickExportFile = () => Task.FromResult<string?>(@"C:\out\list.json");

            Finish(viewModel.ExportAsync());

            var export = tools.Exports.Single();
            CollectionAssert.AreEqual(new[] { "Git", "Zip" }, export.Applications.Select(x => x.Name).ToArray());
            Assert.AreEqual(@"C:\out\list.json", export.File);
            Assert.AreEqual(ExportFormat.Json, export.Format);
            Assert.AreEqual(string.Format(Strings.Export_Done, 2, @"C:\out\list.json") + " " + Strings.Export_SampleNote, viewModel.StatusText);
            Assert.AreEqual(string.Format(Strings.Export_TooltipShown, 2), viewModel.ExportTooltip);
        }

        [TestMethod]
        public void The_export_writes_the_checked_applications_also_when_a_filter_hides_them()
        {
            var tools = new FakeApplicationTools();
            var viewModel = Loaded(tools, null, App("Git"), App("Edge"), App("Zip"));
            viewModel.VisibleRows.Single(x => x.Name == "Zip").IsChecked = true;
            viewModel.VisibleRows.Single(x => x.Name == "Edge").IsChecked = true;
            viewModel.SearchText = "Git";
            viewModel.PickExportFile = () => Task.FromResult<string?>(@"C:\out\list.CSV");
            Assert.AreEqual(string.Format(Strings.Export_TooltipChecked, 2), viewModel.ExportTooltip);

            Finish(viewModel.ExportAsync());

            var export = tools.Exports.Single();
            CollectionAssert.AreEqual(new[] { "Edge", "Zip" }, export.Applications.Select(x => x.Name).ToArray());
            Assert.AreEqual(ExportFormat.Csv, export.Format);
        }

        [TestMethod]
        public void The_file_name_gives_the_format()
        {
            Assert.AreEqual(ExportFormat.Csv, MainWindowViewModel.FormatOfFile(@"C:\out\a.csv"));
            Assert.AreEqual(ExportFormat.Csv, MainWindowViewModel.FormatOfFile(@"C:\out\a.CSV"));
            Assert.AreEqual(ExportFormat.Json, MainWindowViewModel.FormatOfFile(@"C:\out\a.json"));
            Assert.AreEqual(ExportFormat.Json, MainWindowViewModel.FormatOfFile(@"C:\out\a.txt"));
            Assert.AreEqual(ExportFormat.Json, MainWindowViewModel.FormatOfFile(@"C:\out\csv"));
        }

        [TestMethod]
        public void A_cancelled_file_dialog_exports_nothing_and_keeps_the_status()
        {
            var tools = new FakeApplicationTools();
            var viewModel = Loaded(tools, null, App("Git"));
            viewModel.PickExportFile = () => Task.FromResult<string?>(null);
            var status = viewModel.StatusText;

            Finish(viewModel.ExportAsync());

            Assert.AreEqual(0, tools.Exports.Count);
            Assert.AreEqual(status, viewModel.StatusText);
        }

        [TestMethod]
        public void An_export_that_fails_gives_the_reason()
        {
            var tools = new FakeApplicationTools { ExportProblem = "disk full" };
            var viewModel = Loaded(tools, null, App("Git"));
            viewModel.PickExportFile = () => Task.FromResult<string?>(@"C:\out\list.json");

            Finish(viewModel.ExportAsync());
            Assert.AreEqual(string.Format(Strings.Export_Failed, "disk full"), viewModel.StatusText);

            viewModel.PickExportFile = () => throw new InvalidOperationException("no dialog");
            Finish(viewModel.ExportAsync());
            Assert.AreEqual(string.Format(Strings.Export_Failed, "no dialog"), viewModel.StatusText);
        }

        [TestMethod]
        public void The_export_is_not_available_without_tools_or_with_an_empty_list_or_in_the_flow()
        {
            var none = Loaded(null, null, App("Git"));
            Assert.IsFalse(none.ExportCommand.CanExecute(null));
            Assert.AreEqual(Strings.Command_NotAvailableTooltip, none.ExportTooltip);

            var tools = new FakeApplicationTools();
            var viewModel = Loaded(tools, null, App("Git"));
            Assert.IsTrue(viewModel.ExportCommand.CanExecute(null));
            viewModel.SearchText = "no such application";
            Assert.IsFalse(viewModel.ExportCommand.CanExecute(null));
            viewModel.PickExportFile = () => Task.FromResult<string?>(@"C:\out\list.json");
            Finish(viewModel.ExportAsync());
            Assert.AreEqual(0, tools.Exports.Count);

            var withFlow = new MainWindowViewModel(new FakeApplicationSource(new[] { App("Git") }), new FakeUninstallService(), null, tools);
            withFlow.ReloadAsync().GetAwaiter().GetResult();
            withFlow.VisibleRows.Single().IsChecked = true;
            withFlow.UninstallCommand.Execute(null);
            Assert.IsTrue(withFlow.Flow.IsOpen);
            Assert.IsFalse(withFlow.ExportCommand.CanExecute(null));
        }

        // ---- Copy details ----

        [TestMethod]
        public void The_details_are_copied_as_one_line_for_each_value()
        {
            var viewModel = Loaded(new FakeApplicationTools(), null, App("Git", "The Git Team", "2.45", folder: @"C:\Program Files\Git", key: Key));
            string? copied = null;
            viewModel.CopyText = text =>
            {
                copied = text;
                return Task.CompletedTask;
            };
            Assert.IsFalse(viewModel.CopyDetailsCommand.CanExecute(null), "no application is selected");
            viewModel.SelectedEntry = viewModel.VisibleRows.Single();
            Assert.IsTrue(viewModel.CopyDetailsCommand.CanExecute(null));

            Finish(viewModel.CopyDetailsAsync());

            Assert.IsNotNull(copied);
            var lines = copied!.Split(Environment.NewLine);
            Assert.AreEqual(24, lines.Length);
            Assert.AreEqual(string.Format(Strings.Details_CopyLine, Strings.Column_Name, "Git"), lines[0]);
            CollectionAssert.Contains(lines, string.Format(Strings.Details_CopyLine, Strings.Column_Publisher, "The Git Team"));
            CollectionAssert.Contains(lines, string.Format(Strings.Details_CopyLine, Strings.Details_InstallLocation, @"C:\Program Files\Git"));
            CollectionAssert.Contains(lines, string.Format(Strings.Details_CopyLine, Strings.Details_RegistryKey, Key));
            Assert.AreEqual(viewModel.Current!.DetailsText(), copied);
            Assert.AreEqual(string.Format(Strings.Copy_Done, "Git"), viewModel.StatusText);
        }

        [TestMethod]
        public void A_copy_that_fails_gives_the_reason()
        {
            var viewModel = Loaded(new FakeApplicationTools(), null, App("Git"));
            viewModel.SelectedEntry = viewModel.VisibleRows.Single();
            viewModel.CopyText = _ => throw new InvalidOperationException("clipboard is busy");

            Finish(viewModel.CopyDetailsAsync());

            Assert.AreEqual(string.Format(Strings.Copy_Failed, "clipboard is busy"), viewModel.StatusText);
        }

        // ---- Open ----

        [TestMethod]
        public void The_open_commands_follow_the_selected_application()
        {
            var tools = new FakeApplicationTools();
            var viewModel = Loaded(tools, null, App("Bare"), App("Git", folder: @"C:\Program Files\Git", key: Key));
            Assert.IsFalse(viewModel.OpenInstallFolderCommand.CanExecute(null));
            Assert.IsFalse(viewModel.OpenRegistryKeyCommand.CanExecute(null));

            viewModel.SelectedEntry = viewModel.VisibleRows.Single(x => x.Name == "Bare");
            Assert.IsFalse(viewModel.CanOpenInstallFolder);
            Assert.IsFalse(viewModel.CanOpenRegistryKey);
            viewModel.OpenInstallFolderCommand.Execute(null);
            Assert.AreEqual(0, tools.OpenedFolders.Count);

            var changed = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            viewModel.SelectedEntry = viewModel.VisibleRows.Single(x => x.Name == "Git");
            Assert.IsTrue(viewModel.CanOpenInstallFolder);
            Assert.IsTrue(viewModel.CanOpenRegistryKey);
            CollectionAssert.Contains(changed, nameof(MainWindowViewModel.CanOpenInstallFolder));
            CollectionAssert.Contains(changed, nameof(MainWindowViewModel.CanOpenRegistryKey));

            viewModel.OpenInstallFolderCommand.Execute(null);
            Assert.AreEqual("Git", tools.OpenedFolders.Single().Name);
            Assert.AreEqual(string.Format(Strings.Open_FolderDone, "Git"), viewModel.StatusText);

            viewModel.OpenRegistryKeyCommand.Execute(null);
            Assert.AreEqual("Git", tools.OpenedRegistryKeys.Single().Name);
            Assert.AreEqual(string.Format(Strings.Open_RegistryKeyDone, "Git"), viewModel.StatusText);
        }

        [TestMethod]
        public void An_open_that_fails_gives_the_application_and_the_reason()
        {
            var tools = new FakeApplicationTools { OpenProblem = "needs elevation" };
            var viewModel = Loaded(tools, null, App("Git", folder: @"C:\Program Files\Git", key: Key));
            viewModel.SelectedEntry = viewModel.VisibleRows.Single();

            viewModel.OpenRegistryKeyCommand.Execute(null);

            Assert.AreEqual(string.Format(Strings.Open_Failed, "Git", "needs elevation"), viewModel.StatusText);
        }

        [TestMethod]
        public void Without_tools_nothing_can_be_opened()
        {
            var viewModel = Loaded(null, null, App("Git", folder: @"C:\Program Files\Git", key: Key));
            viewModel.SelectedEntry = viewModel.VisibleRows.Single();

            Assert.IsFalse(viewModel.CanOpenInstallFolder);
            Assert.IsFalse(viewModel.OpenInstallFolderCommand.CanExecute(null));
            Assert.IsFalse(viewModel.OpenRegistryKeyCommand.CanExecute(null));
        }

        [TestMethod]
        public void The_sample_applications_have_a_registry_key_when_they_have_an_uninstall_command()
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, null, new FakeApplicationTools());
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            viewModel.ShowProtected = true;

            var withKey = viewModel.VisibleRows.Where(x => !string.IsNullOrEmpty(x.Info.RegistryPath)).ToList();

            Assert.IsTrue(withKey.Count > 0);
            Assert.IsTrue(withKey.All(x => x.Info.RegistryPath.StartsWith(@"HKEY_LOCAL_MACHINE\", StringComparison.Ordinal)));
        }

        // ---- Sort and columns ----

        private static MainWindowViewModel Sample(ISettingsStore? store = null)
        {
            return Loaded(null, store,
                App("Beta", "Zeta Corp", "10.0", 300, new DateTime(2026, 3, 1), CertificateState.Unverified),
                App("alpha", "Acme", "2.5", 0, null, CertificateState.Verified),
                App("Gamma", "Mid Soft", "", 900, new DateTime(2026, 1, 1), CertificateState.Verified),
                App("Delta", "Acme", "2.10", 100, new DateTime(2026, 2, 1), CertificateState.NoCertificate));
        }

        private static void SortBy(MainWindowViewModel viewModel, SortOrder order)
        {
            viewModel.SelectedSort = viewModel.SortOptions.Single(x => x.Value == order);
        }

        [TestMethod]
        public void There_is_a_sort_option_for_each_order()
        {
            var viewModel = Sample();

            CollectionAssert.AreEquivalent(Enum.GetValues<SortOrder>(), viewModel.SortOptions.Select(x => x.Value).ToArray());
            Assert.IsTrue(viewModel.SortOptions.All(x => !string.IsNullOrWhiteSpace(x.Label)));
            // The six default columns, the two link columns (request 323) and the estimated last use (request 941)
            Assert.AreEqual(9, viewModel.Columns.Count);
            CollectionAssert.AreEquivalent(Enum.GetValues<SortOrder>(), viewModel.Columns.Select(x => x.Order).ToArray());
        }

        [TestMethod]
        public void Name_and_publisher_sort_from_the_lowest_and_reverse_to_the_highest()
        {
            var viewModel = Sample();
            CollectionAssert.AreEqual(new[] { "alpha", "Beta", "Delta", "Gamma" }, viewModel.Names());

            viewModel.ReverseSort = true;
            CollectionAssert.AreEqual(new[] { "Gamma", "Delta", "Beta", "alpha" }, viewModel.Names());

            viewModel.ReverseSort = false;
            SortBy(viewModel, SortOrder.Publisher);
            CollectionAssert.AreEqual(new[] { "alpha", "Delta", "Gamma", "Beta" }, viewModel.Names());
            viewModel.ReverseSort = true;
            CollectionAssert.AreEqual(new[] { "Beta", "Gamma", "alpha", "Delta" }, viewModel.Names(), "the name stays the second key, lowest first");
        }

        [TestMethod]
        public void Size_and_install_date_start_with_the_highest_and_keep_the_empty_values_last()
        {
            var viewModel = Sample();

            SortBy(viewModel, SortOrder.Size);
            CollectionAssert.AreEqual(new[] { "Gamma", "Beta", "Delta", "alpha" }, viewModel.Names());
            viewModel.ReverseSort = true;
            CollectionAssert.AreEqual(new[] { "Delta", "Beta", "Gamma", "alpha" }, viewModel.Names());

            SortBy(viewModel, SortOrder.InstallDate);
            CollectionAssert.AreEqual(new[] { "Gamma", "Delta", "Beta", "alpha" }, viewModel.Names());
            viewModel.ReverseSort = false;
            CollectionAssert.AreEqual(new[] { "Beta", "Delta", "Gamma", "alpha" }, viewModel.Names());
        }

        [TestMethod]
        public void Version_sorts_by_the_numbers_of_its_parts_and_keeps_the_empty_values_last()
        {
            var viewModel = Sample();

            SortBy(viewModel, SortOrder.Version);
            CollectionAssert.AreEqual(new[] { "alpha", "Delta", "Beta", "Gamma" }, viewModel.Names(), "2.5, 2.10, 10.0, none");

            viewModel.ReverseSort = true;
            CollectionAssert.AreEqual(new[] { "Beta", "Delta", "alpha", "Gamma" }, viewModel.Names());
        }

        [TestMethod]
        public void Certificate_sorts_by_the_text_of_the_state()
        {
            var viewModel = Sample();

            SortBy(viewModel, SortOrder.Certificate);

            var texts = viewModel.VisibleRows.Select(x => x.CertificateText).ToList();
            CollectionAssert.AreEqual(texts.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList(), texts);
            var verified = viewModel.VisibleRows.Where(x => x.Info.Certificate == CertificateState.Verified).Select(x => x.Name).ToArray();
            CollectionAssert.AreEqual(new[] { "alpha", "Gamma" }, verified);
        }

        [TestMethod]
        public void The_version_comparer_reads_numbers_as_numbers()
        {
            var comparer = VersionTextComparer.Instance;

            Assert.IsTrue(comparer.Compare("2.5", "2.10") < 0);
            Assert.IsTrue(comparer.Compare("10", "9.9.9") > 0);
            Assert.AreEqual(0, comparer.Compare("1.0", "1.0"));
            Assert.IsTrue(comparer.Compare("1.0", "1.0.1") < 0);
            Assert.IsTrue(comparer.Compare("1.0-beta", "1.0-rc") < 0);
            Assert.AreEqual(0, comparer.Compare("1.0-BETA", "1.0-beta"));
            Assert.IsTrue(comparer.Compare(null, "1") < 0);
            Assert.IsTrue(comparer.Compare("99999999999999999999999", "1") != 0, "a number that is too long is compared as text");
        }

        [TestMethod]
        public void A_column_name_sorts_by_the_column_and_a_second_use_turns_the_order_around()
        {
            var viewModel = Sample();
            Assert.IsTrue(viewModel.NameColumn.IsSorted);
            Assert.IsTrue(viewModel.NameColumn.IsAscending);
            Assert.AreEqual(Strings.Column_MarkAscending, viewModel.NameColumn.DirectionMark);
            Assert.AreEqual(string.Format(Strings.Column_SortedAscending, Strings.Column_Name), viewModel.NameColumn.AccessibleName);
            Assert.AreEqual(string.Empty, viewModel.SizeColumn.DirectionMark);
            Assert.AreEqual(string.Format(Strings.Column_NotSorted, Strings.Column_Size), viewModel.SizeColumn.AccessibleName);

            viewModel.SizeColumn.SortCommand.Execute(null);

            Assert.AreEqual(SortOrder.Size, viewModel.SelectedSort.Value);
            Assert.IsFalse(viewModel.ReverseSort);
            Assert.IsFalse(viewModel.NameColumn.IsSorted);
            Assert.IsTrue(viewModel.SizeColumn.IsSorted);
            Assert.IsFalse(viewModel.SizeColumn.IsAscending, "size starts with the largest");
            Assert.AreEqual(Strings.Column_MarkDescending, viewModel.SizeColumn.DirectionMark);
            Assert.AreEqual(string.Format(Strings.Column_SortedDescending, Strings.Column_Size), viewModel.SizeColumn.AccessibleName);
            CollectionAssert.AreEqual(new[] { "Gamma", "Beta", "Delta", "alpha" }, viewModel.Names());

            viewModel.SizeColumn.SortCommand.Execute(null);

            Assert.IsTrue(viewModel.ReverseSort);
            Assert.IsTrue(viewModel.SizeColumn.IsAscending);
            CollectionAssert.AreEqual(new[] { "Delta", "Beta", "Gamma", "alpha" }, viewModel.Names());

            viewModel.PublisherColumn.SortCommand.Execute(null);

            Assert.IsFalse(viewModel.ReverseSort, "a new column starts in its own first order");
            Assert.IsTrue(viewModel.PublisherColumn.IsAscending);
            Assert.IsFalse(viewModel.SizeColumn.IsSorted);
        }

        [TestMethod]
        public void A_column_tells_the_bindings_when_its_state_changes()
        {
            var viewModel = Sample();
            var changes = 0;
            viewModel.VersionColumn.PropertyChanged += (_, _) => changes++;

            viewModel.VersionColumn.SortCommand.Execute(null);
            Assert.AreEqual(1, changes);

            SortBy(viewModel, SortOrder.Version);
            Assert.AreEqual(1, changes, "the same state raises nothing");
        }

        [TestMethod]
        public void The_order_and_its_direction_are_saved_and_read_back()
        {
            var store = new InMemorySettingsStore();
            var viewModel = Sample(store);

            viewModel.VersionColumn.SortCommand.Execute(null);
            viewModel.VersionColumn.SortCommand.Execute(null);

            Assert.AreEqual(SortOrder.Version, store.Settings.Sort);
            Assert.IsTrue(store.Settings.ReverseSort);

            var next = Sample(new InMemorySettingsStore(store.Settings));
            Assert.AreEqual(SortOrder.Version, next.SelectedSort.Value);
            Assert.IsTrue(next.ReverseSort);
            Assert.IsTrue(next.VersionColumn.IsSorted);
            Assert.IsFalse(next.VersionColumn.IsAscending);
        }

        [TestMethod]
        public void A_column_sort_is_one_save()
        {
            var store = new InMemorySettingsStore(new AppSettings { Sort = SortOrder.Size, ReverseSort = true });
            var viewModel = Sample(store);
            var saves = store.SaveCount;

            viewModel.NameColumn.SortCommand.Execute(null);

            Assert.AreEqual(SortOrder.Name, store.Settings.Sort);
            Assert.IsFalse(store.Settings.ReverseSort);
            Assert.AreEqual(saves + 1, store.SaveCount);
        }

        [TestMethod]
        public void Groups_are_shown_only_for_the_order_by_name_and_follow_the_direction()
        {
            var viewModel = Sample();
            viewModel.ShowGroups = true;
            var forward = viewModel.Lines();
            Assert.IsTrue(forward[0].StartsWith("[", StringComparison.Ordinal));

            viewModel.ReverseSort = true;
            var backward = viewModel.Lines();
            CollectionAssert.AreEqual(forward.Where(x => x.StartsWith("[", StringComparison.Ordinal)).Reverse().ToArray(),
                backward.Where(x => x.StartsWith("[", StringComparison.Ordinal)).ToArray());

            SortBy(viewModel, SortOrder.Size);
            Assert.IsFalse(viewModel.Lines().Any(x => x.StartsWith("[", StringComparison.Ordinal)));
        }
    }
}
