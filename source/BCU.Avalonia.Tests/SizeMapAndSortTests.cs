using System;
using System.Globalization;
using System.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    [TestClass]
    public class SizeMapAndSortTests
    {
        private const long Mb = 1024 * 1024;

        private static MainWindowViewModel Sample()
        {
            return TestData.Loaded(
                TestData.App("Beta", sizeBytes: 300 * Mb, publisher: "Zeta Works"),
                TestData.App("Alpha", sizeBytes: 100 * Mb, publisher: "Yard Tools"),
                TestData.App("Gamma", sizeBytes: 600 * Mb, publisher: "Acme"),
                TestData.App("Delta", sizeBytes: 0, publisher: "Acme"),
                TestData.App("Store thing", CertificateState.StoreApp, sizeBytes: 1000 * Mb, publisher: "Acme"));
        }

        private static void SortBy(MainWindowViewModel viewModel, SortOrder order)
        {
            viewModel.SelectedSort = viewModel.SortOptions.Single(x => x.Value == order);
        }

        // ---- Order of the list ----

        [TestMethod]
        public void The_list_is_sorted_by_name_at_first_and_every_order_has_a_label()
        {
            var viewModel = Sample();

            Assert.AreEqual(SortOrder.Name, viewModel.SelectedSort.Value);
            CollectionAssert.AreEqual(new[] { "Alpha", "Beta", "Delta", "Gamma", "Store thing" }, viewModel.Names());
            CollectionAssert.AreEquivalent(Enum.GetValues<SortOrder>(), viewModel.SortOptions.Select(x => x.Value).ToArray());
            Assert.IsTrue(viewModel.SortOptions.All(x => !string.IsNullOrWhiteSpace(x.Label) && x.ToString() == x.Label));
        }

        [TestMethod]
        public void Sort_by_size_puts_the_largest_first_and_no_size_last()
        {
            var viewModel = Sample();

            SortBy(viewModel, SortOrder.Size);

            CollectionAssert.AreEqual(new[] { "Store thing", "Gamma", "Beta", "Alpha", "Delta" }, viewModel.Names());
        }

        [TestMethod]
        public void Sort_by_publisher_uses_the_name_for_the_same_publisher()
        {
            var viewModel = Sample();

            SortBy(viewModel, SortOrder.Publisher);

            CollectionAssert.AreEqual(new[] { "Delta", "Gamma", "Store thing", "Alpha", "Beta" }, viewModel.Names());
        }

        [TestMethod]
        public void Sort_by_install_date_puts_the_newest_first_and_no_date_last()
        {
            var viewModel = TestData.Loaded(
                TestData.App("Old") with { InstallDate = new DateTime(2020, 1, 1) },
                TestData.App("No date"),
                TestData.App("New") with { InstallDate = new DateTime(2026, 6, 1) });

            SortBy(viewModel, SortOrder.InstallDate);

            CollectionAssert.AreEqual(new[] { "New", "Old", "No date" }, viewModel.Names());
        }

        [TestMethod]
        public void Group_headers_are_shown_only_with_the_order_by_name()
        {
            var viewModel = Sample();
            Assert.IsTrue(viewModel.Entries.OfType<GroupHeaderViewModel>().Any());

            SortBy(viewModel, SortOrder.Size);

            Assert.IsTrue(viewModel.ShowGroups, "the choice of the user stays");
            Assert.IsFalse(viewModel.Entries.OfType<GroupHeaderViewModel>().Any());
            Assert.AreEqual(viewModel.VisibleRows.Count, viewModel.Entries.Count);

            SortBy(viewModel, SortOrder.Name);

            Assert.IsTrue(viewModel.Entries.OfType<GroupHeaderViewModel>().Any());
        }

        [TestMethod]
        public void The_order_keeps_the_current_application_and_the_marks()
        {
            var viewModel = Sample();
            var gamma = viewModel.VisibleRows.Single(x => x.Name == "Gamma");
            gamma.IsChecked = true;
            viewModel.SelectedEntry = gamma;

            SortBy(viewModel, SortOrder.Size);

            Assert.AreSame(gamma, viewModel.Current);
            Assert.AreSame(gamma, viewModel.SelectedEntry);
            Assert.AreEqual(1, viewModel.CheckedCount);
        }

        // ---- Size map ----

        [TestMethod]
        public void The_size_map_is_off_at_first_and_builds_no_bars()
        {
            var viewModel = Sample();

            Assert.IsFalse(viewModel.ShowSizeMap);
            Assert.IsTrue(viewModel.ShowList);
            Assert.AreEqual(0, viewModel.SizeBars.Count);
            Assert.IsFalse(viewModel.IsSizeMapEmpty);
            Assert.AreEqual(string.Empty, viewModel.SizeMapSummary);
        }

        [TestMethod]
        public void The_size_map_has_one_bar_for_each_application_with_a_size_the_largest_first()
        {
            var viewModel = Sample();

            viewModel.ShowSizeMap = true;

            Assert.IsFalse(viewModel.ShowList);
            CollectionAssert.AreEqual(new[] { "Store thing", "Gamma", "Beta", "Alpha" }, viewModel.SizeBars.Select(x => x.Name).ToArray());
            Assert.IsFalse(viewModel.IsSizeMapEmpty);
        }

        [TestMethod]
        public void The_order_of_the_bars_does_not_follow_the_order_of_the_list()
        {
            var viewModel = Sample();
            viewModel.ShowSizeMap = true;

            SortBy(viewModel, SortOrder.Publisher);

            CollectionAssert.AreEqual(new[] { "Store thing", "Gamma", "Beta", "Alpha" }, viewModel.SizeBars.Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void A_bar_has_its_length_from_the_largest_and_its_share_from_the_total()
        {
            var viewModel = Sample();
            viewModel.ShowSizeMap = true;

            var bars = viewModel.SizeBars;

            Assert.AreEqual(1.0, bars[0].Fraction, 1e-9);
            Assert.AreEqual(0.6, bars[1].Fraction, 1e-9);
            Assert.AreEqual(0.3, bars[2].Fraction, 1e-9);
            Assert.AreEqual(0.1, bars[3].Fraction, 1e-9);
            Assert.AreEqual(0.5, bars[0].Share, 1e-9);
            Assert.AreEqual(0.05, bars[3].Share, 1e-9);
            Assert.AreEqual(1.0, bars.Sum(x => x.Share), 1e-9);
        }

        [TestMethod]
        public void A_bar_gives_its_name_size_and_share_as_text()
        {
            var viewModel = Sample();
            viewModel.ShowSizeMap = true;

            var bar = viewModel.SizeBars.Single(x => x.Name == "Gamma");

            Assert.AreEqual(DisplayFormat.Size(600 * Mb), bar.SizeText);
            Assert.AreEqual(string.Format(CultureInfo.CurrentCulture, Strings.SizeMap_Share, 0.3), bar.ShareText);
            StringAssert.Contains(bar.ShareText, 0.3.ToString("P1", CultureInfo.CurrentCulture));
            Assert.AreEqual(string.Join(", ", "Gamma", bar.SizeText, bar.ShareText), bar.AccessibleName);
        }

        [TestMethod]
        public void The_summary_counts_the_bars_the_size_and_the_applications_with_no_size()
        {
            var viewModel = Sample();

            viewModel.ShowSizeMap = true;

            Assert.AreEqual(string.Format(CultureInfo.CurrentCulture, Strings.SizeMap_Summary, 4, DisplayFormat.Size(2000 * Mb), 1),
                viewModel.SizeMapSummary);
        }

        [TestMethod]
        public void The_size_map_follows_the_filters_and_the_search()
        {
            var viewModel = Sample();
            viewModel.ShowSizeMap = true;

            viewModel.ShowStoreApps = false;
            CollectionAssert.AreEqual(new[] { "Gamma", "Beta", "Alpha" }, viewModel.SizeBars.Select(x => x.Name).ToArray());
            Assert.AreEqual(1.0, viewModel.SizeBars[0].Fraction, 1e-9, "the largest bar that is shown has the full length");
            Assert.AreEqual(0.6, viewModel.SizeBars[0].Share, 1e-9);

            viewModel.SearchText = "alpha beta";
            CollectionAssert.AreEqual(new[] { "Beta", "Alpha" }, viewModel.SizeBars.Select(x => x.Name).ToArray());

            viewModel.SearchText = "delta";
            Assert.AreEqual(0, viewModel.SizeBars.Count);
            Assert.IsTrue(viewModel.IsSizeMapEmpty);
            Assert.AreEqual(string.Format(CultureInfo.CurrentCulture, Strings.SizeMap_SummaryNone, 1),
                viewModel.SizeMapSummary);
        }

        [TestMethod]
        public void Selecting_a_bar_shows_its_application_in_the_details_pane()
        {
            var viewModel = Sample();
            viewModel.ShowSizeMap = true;
            var bar = viewModel.SizeBars.Single(x => x.Name == "Beta");

            viewModel.SelectedSizeBar = bar;

            Assert.AreSame(bar.Row, viewModel.Current);

            // A list control clears its selection while its items change. The details stay.
            viewModel.SelectedSizeBar = null;
            Assert.AreSame(bar.Row, viewModel.Current);
        }

        [TestMethod]
        public void The_bar_of_the_current_application_stays_selected_when_the_bars_are_built_again()
        {
            var viewModel = Sample();
            viewModel.SelectedEntry = viewModel.VisibleRows.Single(x => x.Name == "Beta");

            viewModel.ShowSizeMap = true;
            Assert.AreEqual("Beta", viewModel.SelectedSizeBar?.Name);

            viewModel.ShowStoreApps = false;
            Assert.AreEqual("Beta", viewModel.SelectedSizeBar?.Name);

            viewModel.ShowSizeMap = false;
            Assert.IsNull(viewModel.SelectedSizeBar);
            Assert.AreEqual("Beta", viewModel.Current?.Name);
            Assert.AreEqual("Beta", (viewModel.SelectedEntry as ApplicationRowViewModel)?.Name);
        }

        [TestMethod]
        public void A_mark_in_the_size_map_is_the_mark_of_the_list()
        {
            var viewModel = Sample();
            viewModel.ShowSizeMap = true;

            viewModel.SizeBars.Single(x => x.Name == "Gamma").Row.IsChecked = true;

            Assert.AreEqual(1, viewModel.CheckedCount);
            Assert.IsTrue(viewModel.VisibleRows.Single(x => x.Name == "Gamma").IsChecked);
        }

        [TestMethod]
        public void A_list_with_no_size_at_all_gives_an_empty_size_map()
        {
            var viewModel = TestData.Loaded(TestData.App("A", sizeBytes: 0), TestData.App("B", sizeBytes: -5));

            viewModel.ShowSizeMap = true;

            Assert.AreEqual(0, viewModel.SizeBars.Count);
            Assert.IsTrue(viewModel.IsSizeMapEmpty);
            Assert.IsFalse(viewModel.IsListEmpty, "the size map has its own text for an empty view");

            viewModel.ShowSizeMap = false;
            viewModel.SearchText = "no such name";

            Assert.IsTrue(viewModel.IsListEmpty);
            Assert.IsFalse(viewModel.IsSizeMapEmpty);
        }

        // ---- Length of a bar ----

        [TestMethod]
        public void The_bar_takes_its_fraction_of_the_width()
        {
            Assert.AreEqual(200, FractionPanel.ChildWidth(400, 0.5, 0), 1e-9);
            Assert.AreEqual(400, FractionPanel.ChildWidth(400, 1, 0), 1e-9);
            Assert.AreEqual(0, FractionPanel.ChildWidth(400, 0, 0), 1e-9);
        }

        [TestMethod]
        public void The_bar_of_a_small_application_keeps_a_width_that_can_be_seen()
        {
            Assert.AreEqual(10, FractionPanel.ChildWidth(400, 0.0001, 10), 1e-9);
            Assert.AreEqual(6, FractionPanel.ChildWidth(6, 0.5, 10), 1e-9, "the bar is never wider than the panel");
        }

        [TestMethod]
        public void A_value_that_is_not_a_fraction_gives_a_bar_inside_the_panel()
        {
            Assert.AreEqual(400, FractionPanel.ChildWidth(400, 7, 0), 1e-9);
            Assert.AreEqual(0, FractionPanel.ChildWidth(400, -1, 0), 1e-9);
            Assert.AreEqual(0, FractionPanel.ChildWidth(400, double.NaN, 0), 1e-9);
            Assert.AreEqual(0, FractionPanel.ChildWidth(double.PositiveInfinity, 0.5, 10), 1e-9);
            Assert.AreEqual(0, FractionPanel.ChildWidth(-5, 0.5, 10), 1e-9);
            Assert.AreEqual(200, FractionPanel.ChildWidth(400, 0.5, -3), 1e-9);
        }
    }
}
