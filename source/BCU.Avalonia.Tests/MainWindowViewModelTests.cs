using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    [TestClass]
    public class MainWindowViewModelTests
    {
        private CultureInfo _culture = CultureInfo.InvariantCulture;
        private CultureInfo _uiCulture = CultureInfo.InvariantCulture;

        [TestInitialize]
        public void SetCulture()
        {
            _culture = CultureInfo.CurrentCulture;
            _uiCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        }

        [TestCleanup]
        public void RestoreCulture()
        {
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.CurrentUICulture = _uiCulture;
        }

        [TestMethod]
        public void New_view_model_is_empty_and_does_not_scan()
        {
            var source = new FakeApplicationSource();
            var viewModel = new MainWindowViewModel(source);

            Assert.AreEqual(0, source.CallCount);
            Assert.AreEqual(0, viewModel.Entries.Count);
            Assert.IsTrue(viewModel.IsListEmpty);
            Assert.IsFalse(viewModel.HasCurrent);
            Assert.AreEqual(Strings.Status_Ready, viewModel.StatusText);
        }

        [TestMethod]
        public void Reload_fills_the_list_sorted_by_name_with_letter_headers()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("apple"), TestData.App("Zeta"), TestData.App("Avocado"));

            CollectionAssert.AreEqual(new[] { "[A]", "apple", "Avocado", "[G]", "Git", "[Z]", "Zeta" }, viewModel.Lines());
            Assert.IsFalse(viewModel.IsLoading);
            Assert.IsFalse(viewModel.IsListEmpty);
        }

        [TestMethod]
        public void Header_holds_the_letter_only()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("Gimp"), TestData.App("Go"));

            var header = viewModel.Entries.OfType<GroupHeaderViewModel>().Single();
            Assert.AreEqual("G", header.Title);
            Assert.IsFalse(header.IsSelectable);
        }

        [TestMethod]
        public void Digits_share_one_group_and_names_without_letters_come_first()
        {
            var viewModel = TestData.Loaded(TestData.App("7-Zip"), TestData.App("3D Viewer"), TestData.App("Beta"), TestData.App("***"));

            CollectionAssert.AreEqual(
                new[] { "[" + Strings.Group_Other + "]", "***", "[" + Strings.Group_Digits + "]", "3D Viewer", "7-Zip", "[B]", "Beta" },
                viewModel.Lines());
        }

        [TestMethod]
        public void Name_that_starts_with_a_symbol_goes_to_the_group_of_its_first_letter()
        {
            var viewModel = TestData.Loaded(TestData.App("Radio"), TestData.App("(R) Tool"), TestData.App("Alpha"));

            CollectionAssert.AreEqual(new[] { "[A]", "Alpha", "[R]", "(R) Tool", "Radio" }, viewModel.Lines());
        }

        [TestMethod]
        public void Each_group_has_one_header()
        {
            var names = new[] { "b2", "A1", "(a) x", "B1", "a2", "1", "2", "#", "C" };
            var viewModel = TestData.Loaded(names.Select(x => TestData.App(x)).ToArray());

            var headers = viewModel.Entries.OfType<GroupHeaderViewModel>().Select(x => x.Title).ToList();
            CollectionAssert.AllItemsAreUnique(headers);
            Assert.AreEqual(names.Length, viewModel.VisibleRows.Count);
        }

        [TestMethod]
        public void Groups_off_gives_rows_only_sorted_by_name()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("apple"), TestData.App("Zeta"));

            viewModel.ShowGroups = false;

            CollectionAssert.AreEqual(new[] { "apple", "Git", "Zeta" }, viewModel.Lines());
        }

        [TestMethod]
        public void Search_matches_name_publisher_or_version_without_case()
        {
            var viewModel = TestData.Loaded(
                TestData.App("Git", publisher: "The Git Community", version: "2.56"),
                TestData.App("Editor", publisher: "Contoso", version: "8.9.1"),
                TestData.App("Player", publisher: "Fabrikam", version: "3.0"));

            viewModel.SearchText = "git";
            CollectionAssert.AreEqual(new[] { "Git" }, viewModel.Names());

            viewModel.SearchText = "CONTOSO";
            CollectionAssert.AreEqual(new[] { "Editor" }, viewModel.Names());

            viewModel.SearchText = "3.0";
            CollectionAssert.AreEqual(new[] { "Player" }, viewModel.Names());
        }

        [TestMethod]
        public void Search_with_several_words_shows_an_application_that_has_one_of_them()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("Editor"), TestData.App("Player"));

            viewModel.SearchText = "  git   play ";

            CollectionAssert.AreEqual(new[] { "Git", "Player" }, viewModel.Names());
        }

        [TestMethod]
        public void Search_with_no_match_gives_an_empty_list_and_clearing_it_restores_the_list()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("Editor"));

            viewModel.SearchText = "nothing";
            Assert.AreEqual(0, viewModel.Entries.Count);
            Assert.IsTrue(viewModel.IsListEmpty);

            viewModel.SearchText = string.Empty;
            Assert.AreEqual(2, viewModel.VisibleRows.Count);
        }

        [TestMethod]
        public void Chip_shows_one_certificate_state()
        {
            var viewModel = TestData.Loaded(
                TestData.App("A", CertificateState.Verified),
                TestData.App("B", CertificateState.Unverified),
                TestData.App("C", CertificateState.Unregistered),
                TestData.App("D", CertificateState.StoreApp),
                TestData.App("E", CertificateState.NoCertificate));

            viewModel.Chip(CertificateState.Unverified).SelectCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "B" }, viewModel.Names());
            Assert.IsTrue(viewModel.Chip(CertificateState.Unverified).IsActive);
            Assert.IsFalse(viewModel.Chip(null).IsActive);

            viewModel.Chip(CertificateState.StoreApp).SelectCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "D" }, viewModel.Names());
            Assert.AreEqual(1, viewModel.Chips.Count(x => x.IsActive));

            viewModel.Chip(CertificateState.NoCertificate).SelectCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "E" }, viewModel.Names());

            viewModel.Chip(null).SelectCommand.Execute(null);
            Assert.AreEqual(5, viewModel.VisibleRows.Count);
        }

        [TestMethod]
        public void Counts_of_the_state_chips_add_up_to_the_all_chip()
        {
            var states = System.Enum.GetValues<CertificateState>();
            var applications = states.SelectMany((state, index) =>
                Enumerable.Range(0, index + 1).Select(n => TestData.App(state + " " + n, state))).ToArray();
            var viewModel = TestData.Loaded(applications);

            Assert.AreEqual(applications.Length, viewModel.Chip(null).Count);
            Assert.AreEqual(viewModel.Chip(null).Count, viewModel.Chips.Where(x => x.State != null).Sum(x => x.Count));
            foreach (var state in states)
                Assert.AreEqual(applications.Count(x => x.Certificate == state), viewModel.Chip(state).Count, state.ToString());
        }

        [TestMethod]
        public void Chip_for_a_failed_check_shows_only_while_it_has_applications()
        {
            var viewModel = TestData.Loaded(TestData.App("A", CertificateState.Verified), TestData.App("B", CertificateState.CheckFailed));
            var chip = viewModel.Chip(CertificateState.CheckFailed);

            Assert.IsTrue(chip.IsVisible);
            chip.SelectCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "B" }, viewModel.Names());

            var empty = TestData.Loaded(TestData.App("A", CertificateState.Verified));
            Assert.IsFalse(empty.Chip(CertificateState.CheckFailed).IsVisible);
            Assert.IsTrue(empty.Chip(CertificateState.NoCertificate).IsVisible);
        }

        [TestMethod]
        public async Task Cancel_load_stops_the_scan_and_frees_the_window_at_once()
        {
            var source = new PendingSource();
            var viewModel = new MainWindowViewModel(source);
            var reload = viewModel.ReloadAsync();
            Assert.IsTrue(viewModel.IsLoading);
            Assert.IsFalse(viewModel.ReloadCommand.CanExecute(null));
            Assert.IsFalse(source.Token.IsCancellationRequested);

            viewModel.CancelLoad();

            Assert.IsTrue(source.Token.IsCancellationRequested);
            Assert.IsFalse(viewModel.IsLoading);
            Assert.AreEqual(Strings.Status_Ready, viewModel.StatusText);
            Assert.IsTrue(viewModel.ReloadCommand.CanExecute(null));

            // The stopped scan returns late. Its result and its progress are ignored.
            source.Complete(TestData.App("Late"));
            await reload;
            Assert.AreEqual(0, viewModel.VisibleRows.Count);
            Assert.IsFalse(viewModel.IsLoading);
            Assert.AreEqual(Strings.Status_Ready, viewModel.StatusText);
        }

        [TestMethod]
        public void Cancel_load_without_a_scan_does_nothing()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"));

            viewModel.CancelLoad();

            Assert.AreEqual(1, viewModel.VisibleRows.Count);
            Assert.AreEqual(Strings.Status_Ready, viewModel.StatusText);
        }

        [TestMethod]
        public async Task Second_reload_cancels_the_first_and_its_late_result_is_ignored()
        {
            var first = new PendingSource();
            var viewModel = new MainWindowViewModel(first);
            var firstReload = viewModel.ReloadAsync();
            var firstToken = first.Token;

            var secondReload = viewModel.ReloadAsync();
            Assert.IsTrue(firstToken.IsCancellationRequested);
            Assert.IsTrue(viewModel.IsLoading);

            first.Complete(TestData.App("Git"));
            await Task.WhenAll(firstReload, secondReload);

            Assert.IsFalse(viewModel.IsLoading);
        }

        [TestMethod]
        public void Chip_counts_ignore_search_and_follow_show_options()
        {
            var viewModel = TestData.Loaded(
                TestData.App("A", CertificateState.Verified),
                TestData.App("B", CertificateState.Verified),
                TestData.App("C", CertificateState.StoreApp),
                TestData.App("D", CertificateState.Unregistered));

            Assert.AreEqual(4, viewModel.Chip(null).Count);
            Assert.AreEqual(2, viewModel.Chip(CertificateState.Verified).Count);
            Assert.AreEqual(0, viewModel.Chip(CertificateState.Unverified).Count);

            viewModel.SearchText = "A";
            Assert.AreEqual(2, viewModel.Chip(CertificateState.Verified).Count);

            viewModel.ShowStoreApps = false;
            Assert.AreEqual(3, viewModel.Chip(null).Count);
            Assert.AreEqual(0, viewModel.Chip(CertificateState.StoreApp).Count);
        }

        [TestMethod]
        public void Chip_and_search_work_together()
        {
            var viewModel = TestData.Loaded(
                TestData.App("Git", CertificateState.Verified),
                TestData.App("Git Extras", CertificateState.Unverified),
                TestData.App("Editor", CertificateState.Verified));

            viewModel.SearchText = "git";
            viewModel.Chip(CertificateState.Verified).SelectCommand.Execute(null);

            CollectionAssert.AreEqual(new[] { "Git" }, viewModel.Names());
        }

        [TestMethod]
        public void System_components_and_protected_items_are_hidden_by_default()
        {
            var viewModel = TestData.Loaded(
                TestData.App("Normal"),
                TestData.App("System", isSystemComponent: true),
                TestData.App("Protected", isProtected: true));

            CollectionAssert.AreEqual(new[] { "Normal" }, viewModel.Names());

            viewModel.ShowSystemComponents = true;
            CollectionAssert.AreEqual(new[] { "Normal", "System" }, viewModel.Names());

            viewModel.ShowProtected = true;
            CollectionAssert.AreEqual(new[] { "Normal", "Protected", "System" }, viewModel.Names());
        }

        [TestMethod]
        public void Show_options_hide_their_kind_of_application()
        {
            var viewModel = TestData.Loaded(
                TestData.App("Normal", publisher: "Contoso"),
                TestData.App("Office", publisher: "Microsoft Corporation"),
                TestData.App("Orphan", CertificateState.Unregistered, publisher: "Contoso"),
                TestData.App("Store", CertificateState.StoreApp, publisher: "Contoso"),
                TestData.App("Tweak", publisher: "Contoso", isTweak: true));

            Assert.AreEqual(5, viewModel.VisibleRows.Count);

            viewModel.HideMicrosoft = true;
            CollectionAssert.DoesNotContain(viewModel.Names(), "Office");
            viewModel.ShowUnregistered = false;
            CollectionAssert.DoesNotContain(viewModel.Names(), "Orphan");
            viewModel.ShowStoreApps = false;
            CollectionAssert.DoesNotContain(viewModel.Names(), "Store");
            viewModel.ShowTweaks = false;

            CollectionAssert.AreEqual(new[] { "Normal" }, viewModel.Names());
        }

        [TestMethod]
        public void Selecting_a_row_sets_the_details_and_a_header_does_not_change_them()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("Editor"));
            var git = viewModel.VisibleRows.Single(x => x.Name == "Git");

            viewModel.SelectedEntry = git;
            Assert.AreSame(git, viewModel.Current);
            Assert.IsTrue(viewModel.HasCurrent);

            viewModel.SelectedEntry = viewModel.Entries.OfType<GroupHeaderViewModel>().First();
            Assert.AreSame(git, viewModel.Current);

            viewModel.SelectedEntry = null;
            Assert.AreSame(git, viewModel.Current);
        }

        [TestMethod]
        public void Current_row_stays_selected_after_a_filter_change_while_it_is_shown()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("Editor"));
            var git = viewModel.VisibleRows.Single(x => x.Name == "Git");
            viewModel.SelectedEntry = git;

            viewModel.SearchText = "g";
            Assert.AreSame(git, viewModel.SelectedEntry);

            viewModel.SearchText = "editor";
            Assert.IsNull(viewModel.SelectedEntry);
            Assert.AreSame(git, viewModel.Current);
        }

        [TestMethod]
        public void Select_all_none_and_invert_change_the_shown_rows_only()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"), TestData.App("Gimp"), TestData.App("Editor"));

            viewModel.SearchText = "g";
            viewModel.SelectAllCommand.Execute(null);
            viewModel.SearchText = string.Empty;

            CollectionAssert.AreEquivalent(new[] { "Git", "Gimp" },
                viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());
            Assert.AreEqual(2, viewModel.CheckedCount);

            viewModel.InvertSelectionCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "Editor" },
                viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());

            viewModel.SelectNoneCommand.Execute(null);
            Assert.AreEqual(0, viewModel.CheckedCount);
        }

        [TestMethod]
        public void Status_texts_follow_the_checked_rows()
        {
            var viewModel = TestData.Loaded(
                TestData.App("Git", sizeBytes: 2 * 1024 * 1024),
                TestData.App("Editor", sizeBytes: 3 * 1024 * 1024));

            Assert.AreEqual(Strings.Status_NoneSelected, viewModel.SelectionText);
            Assert.AreEqual(string.Format(Strings.Status_Total, 2, "5.0 MB"), viewModel.TotalText);
            Assert.AreEqual(Strings.Details_UninstallSelected, viewModel.UninstallButtonText);

            viewModel.VisibleRows.Single(x => x.Name == "Git").IsChecked = true;

            Assert.AreEqual(string.Format(Strings.Status_Selected, 1, "2.0 MB"), viewModel.SelectionText);
            Assert.AreEqual(string.Format(Strings.Details_UninstallCount, 1), viewModel.UninstallButtonText);
        }

        [TestMethod]
        public void Uninstall_commands_are_disabled_without_an_uninstall_service()
        {
            var viewModel = TestData.Loaded(TestData.App("Git"));
            viewModel.SelectAllCommand.Execute(null);

            Assert.IsFalse(viewModel.UninstallCommand.CanExecute(null));
            Assert.IsFalse(viewModel.UninstallQuietlyCommand.CanExecute(null));
        }

        [TestMethod]
        public void Selection_commands_are_disabled_for_an_empty_list()
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource());

            Assert.IsFalse(viewModel.SelectAllCommand.CanExecute(null));
            Assert.IsFalse(viewModel.SelectNoneCommand.CanExecute(null));
            Assert.IsFalse(viewModel.InvertSelectionCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task Reload_replaces_the_list_and_clears_checks_and_details()
        {
            var source = new FakeApplicationSource(new[] { TestData.App("Git") });
            var viewModel = new MainWindowViewModel(source);
            await viewModel.ReloadAsync();
            viewModel.SelectedEntry = viewModel.VisibleRows[0];
            viewModel.SelectAllCommand.Execute(null);

            await viewModel.ReloadAsync();

            Assert.AreEqual(2, source.CallCount);
            Assert.AreEqual(1, viewModel.VisibleRows.Count);
            Assert.AreEqual(0, viewModel.CheckedCount);
            Assert.IsFalse(viewModel.HasCurrent);
        }

        [TestMethod]
        public async Task Failed_scan_shows_the_error_and_keeps_the_window_usable()
        {
            var viewModel = new MainWindowViewModel(new ThrowingSource());

            await viewModel.ReloadAsync();

            Assert.IsFalse(viewModel.IsLoading);
            Assert.AreEqual(string.Format(Strings.Status_LoadFailed, "scan failed"), viewModel.StatusText);
            Assert.IsTrue(viewModel.ReloadCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task Failed_sources_are_named_in_the_status()
        {
            var source = new FakeApplicationSource(new[] { TestData.App("Git") }, new List<string> { "Steam", "Store" });
            var viewModel = new MainWindowViewModel(source);

            await viewModel.ReloadAsync();

            Assert.AreEqual(string.Format(Strings.Status_SourcesFailed, "Steam, Store"), viewModel.StatusText);
            Assert.AreEqual(1, viewModel.VisibleRows.Count);
        }

        [TestMethod]
        public void Theme_defaults_to_the_system_setting_with_mica()
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource());

            Assert.AreEqual(ThemeChoice.System, viewModel.SelectedTheme.Value);
            Assert.IsTrue(viewModel.UseMica);
            CollectionAssert.AreEqual(new[] { ThemeChoice.System, ThemeChoice.Light, ThemeChoice.Dark },
                viewModel.ThemeOptions.Select(x => x.Value).ToArray());
        }

        [TestMethod]
        public void Theme_and_material_changes_raise_property_changed()
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource());
            var changed = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            viewModel.SelectedTheme = viewModel.ThemeOptions.Single(x => x.Value == ThemeChoice.Dark);
            viewModel.UseMica = false;
            viewModel.SelectedTheme = null!;

            CollectionAssert.AreEqual(new[] { nameof(MainWindowViewModel.SelectedTheme), nameof(MainWindowViewModel.UseMica) }, changed);
            Assert.AreEqual(ThemeChoice.Dark, viewModel.SelectedTheme.Value);
        }

        [TestMethod]
        public void Sample_data_has_every_certificate_state()
        {
            var states = FakeApplicationSource.CreateSampleData().Select(x => x.Certificate).Distinct().ToList();

            Assert.IsTrue(states.Count >= 5);
        }
    }
}
