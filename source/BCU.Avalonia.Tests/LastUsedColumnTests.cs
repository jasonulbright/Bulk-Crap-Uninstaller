using System;
using System.Globalization;
using System.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using static BCU.AvaloniaUI.Tests.TestData;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The optional column "Last used (estimated)" (request 941) in the view model: hidden by default, in the column chooser,
    ///     sorted with no estimate last, an empty cell and the tooltip with the source when there is no date, and the saved sort.
    ///     The engine side (the sources, with a fake of the registry and the disk) is in <c>LastUsedEstimatorTests</c> of the
    ///     main test project. No test here reads the registry or the disk.
    /// </summary>
    [TestClass]
    public class LastUsedColumnTests
    {
        private static readonly DateTime Used = new DateTime(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc);

        private static ApplicationInfo WithUse(string name, DateTime? time, LastUsedSourceKind source)
        {
            return App(name) with { LastUsedEstimate = time, LastUsedSource = source };
        }

        [TestMethod]
        public void The_column_is_hidden_by_default_in_the_chooser_and_says_that_it_is_an_estimate()
        {
            var state = ListColumns.Defaults.Single(x => x.Column == ListColumn.LastUsed);
            Assert.IsFalse(state.IsVisible);
            Assert.IsFalse(Views.ListColumnRules.AlwaysShows(ListColumn.LastUsed));
            Assert.AreEqual(Strings.Column_LastUsed, ListColumnNames.Of(ListColumn.LastUsed));
            StringAssert.Contains(Strings.Column_LastUsed.ToLowerInvariant(), "estimated");

            var chooser = new ColumnChooserViewModel(ListColumns.Defaults, _ => { });
            var item = chooser.Items.Single(x => x.Column == ListColumn.LastUsed);
            Assert.IsFalse(item.IsVisible);
            Assert.AreEqual(Strings.Column_LastUsedTooltip, item.Description, "the chooser explains that it is an estimate");
            Assert.IsNull(chooser.Items.Single(x => x.Column == ListColumn.Size).Description);
        }

        [TestMethod]
        public void A_settings_file_of_an_older_version_keeps_the_column_hidden_and_a_chosen_column_comes_back()
        {
            var older = ListColumns.FromSettings(new ColumnSettings { Shown = new[] { new ColumnSetting(ListColumn.Name, 0), new ColumnSetting(ListColumn.Size, 72) } });
            Assert.IsFalse(older.Single(x => x.Column == ListColumn.LastUsed).IsVisible);

            var chosen = ListColumns.Normalize(new[] { new ColumnState(ListColumn.Name, true, 0), new ColumnState(ListColumn.LastUsed, true, 200) });
            Assert.IsTrue(chosen.Single(x => x.Column == ListColumn.LastUsed).IsVisible);
        }

        [TestMethod]
        public void The_cell_shows_the_date_and_a_tooltip_with_the_source_and_the_warning()
        {
            var row = new ApplicationRowViewModel(WithUse("Dated", Used, LastUsedSourceKind.UserAssistPath));

            Assert.AreEqual(Used.ToLocalTime().ToString("d", CultureInfo.CurrentCulture), row.LastUsed);
            Assert.AreEqual(row.LastUsed, row.ColumnText(ListColumn.LastUsed));
            StringAssert.Contains(row.LastUsedTip, Strings.LastUsed_SourceUserAssistPath);
            StringAssert.Contains(row.LastUsedTip, Used.ToLocalTime().ToString("f", CultureInfo.CurrentCulture));
            Assert.AreEqual(string.Format(CultureInfo.CurrentCulture, Strings.LastUsed_Tooltip,
                Used.ToLocalTime().ToString("f", CultureInfo.CurrentCulture), Strings.LastUsed_SourceUserAssistPath), row.LastUsedTip);
            StringAssert.Contains(row.DetailsText(), Strings.Column_LastUsed);
        }

        [TestMethod]
        [DataRow(LastUsedSourceKind.UserAssistPath)]
        [DataRow(LastUsedSourceKind.UserAssistName)]
        [DataRow(LastUsedSourceKind.Prefetch)]
        public void Each_source_has_its_own_text_in_the_tooltip(LastUsedSourceKind source)
        {
            var text = ApplicationRowViewModel.LastUsedSourceText(source);
            Assert.IsFalse(string.IsNullOrWhiteSpace(text));
            var row = new ApplicationRowViewModel(WithUse("Dated", Used, source));
            StringAssert.Contains(row.LastUsedTip, text);
        }

        [TestMethod]
        public void With_no_estimate_the_cell_is_empty_and_the_tooltip_says_that_no_source_has_a_date()
        {
            var row = new ApplicationRowViewModel(WithUse("None", null, LastUsedSourceKind.None));

            Assert.AreEqual(string.Empty, row.LastUsed, "an empty cell, not a dash and not a guess");
            Assert.AreEqual(string.Empty, row.ColumnText(ListColumn.LastUsed));
            Assert.AreEqual(Strings.LastUsed_Unknown, row.LastUsedTip);

            // A date with no source is never shown as a fact either: the tooltip does not name a source
            var odd = new ApplicationRowViewModel(WithUse("Odd", Used, LastUsedSourceKind.None));
            Assert.AreEqual(Strings.LastUsed_Unknown, odd.LastUsedTip);
        }

        [TestMethod]
        public void The_texts_say_that_the_date_is_an_estimate_that_can_be_wrong_or_missing()
        {
            StringAssert.Contains(Strings.LastUsed_Tooltip.ToLowerInvariant(), "estimate");
            StringAssert.Contains(Strings.LastUsed_Tooltip.ToLowerInvariant(), "wrong");
            StringAssert.Contains(Strings.LastUsed_Tooltip.ToLowerInvariant(), "missing");
            StringAssert.Contains(Strings.Column_LastUsedTooltip.ToLowerInvariant(), "estimate");
        }

        [TestMethod]
        public void Sorting_puts_the_most_recent_first_and_applications_with_no_estimate_last_in_both_orders()
        {
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[]
            {
                WithUse("A none", null, LastUsedSourceKind.None),
                WithUse("B old", Used.AddDays(-100), LastUsedSourceKind.Prefetch),
                WithUse("C new", Used, LastUsedSourceKind.UserAssistPath),
                WithUse("D none", null, LastUsedSourceKind.None)
            }), null, new InMemorySettingsStore(), new FakeApplicationTools());
            viewModel.ReloadAsync().GetAwaiter().GetResult();

            viewModel.LastUsedColumn.SortCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "C new", "B old", "A none", "D none" }, viewModel.Names(), "the first order has the highest date first");
            Assert.IsTrue(viewModel.LastUsedColumn.IsSorted);
            StringAssert.Contains(viewModel.LastUsedColumn.AccessibleName, Strings.Column_LastUsed);

            viewModel.LastUsedColumn.SortCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "B old", "C new", "A none", "D none" }, viewModel.Names(), "the second order has the lowest date first, no estimate still last");
        }

        [TestMethod]
        public void The_sort_order_is_saved_and_the_sort_box_offers_it()
        {
            var store = new InMemorySettingsStore();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(), null, store);
            CollectionAssert.Contains(viewModel.SortOptions.Select(x => x.Value).ToArray(), SortOrder.LastUsed);

            viewModel.LastUsedColumn.SortCommand.Execute(null);

            Assert.AreEqual(SortOrder.LastUsed, store.Load().Sort);
            Assert.AreEqual(SortOrder.LastUsed, new MainWindowViewModel(new FakeApplicationSource(), null, store).SelectedSort.Value);
            Assert.IsTrue(Enum.IsDefined(SortOrder.LastUsed));
        }

        [TestMethod]
        public void The_demo_data_has_rows_with_and_without_an_estimate_and_each_dated_row_has_a_source()
        {
            var rows = new FakeApplicationSource(FakeApplicationSource.CreateDemoData()).GetApplicationsAsync(null, default).GetAwaiter().GetResult().Applications;

            Assert.IsTrue(rows.Any(x => x.LastUsedEstimate.HasValue));
            Assert.IsTrue(rows.Any(x => !x.LastUsedEstimate.HasValue));
            Assert.IsTrue(rows.Where(x => x.LastUsedEstimate.HasValue).All(x => x.LastUsedSource != LastUsedSourceKind.None));
            Assert.IsTrue(rows.Where(x => !x.LastUsedEstimate.HasValue).All(x => x.LastUsedSource == LastUsedSourceKind.None));
        }

        [TestMethod]
        public void An_application_that_was_not_checked_says_so_and_is_not_shown_as_having_no_source()
        {
            var row = new ApplicationRowViewModel(WithUse("Late", null, LastUsedSourceKind.NotChecked));

            Assert.AreEqual(string.Empty, row.LastUsed, "an empty cell");
            Assert.AreEqual(Strings.LastUsed_NotChecked, row.LastUsedTip);
            Assert.AreNotEqual(Strings.LastUsed_Unknown, row.LastUsedTip, "no source was asked, so the text must not say that no source has a date");
            StringAssert.Contains(row.LastUsedTip.ToLowerInvariant(), "time limit");
        }

        [TestMethod]
        public void The_texts_name_the_scope_of_the_estimate_and_the_last_access_time_is_no_source()
        {
            foreach (var text in new[] { Strings.LastUsed_Tooltip, Strings.Column_LastUsedTooltip }.Select(x => x.ToLowerInvariant()))
            {
                StringAssert.Contains(text, "current user");
                StringAssert.Contains(text, "shell");
                StringAssert.Contains(text, "other users");
                StringAssert.Contains(text, "services");
                StringAssert.Contains(text, "command line");
                Assert.IsFalse(text.Contains("access time"), text);
            }
        }

        [TestMethod]
        public void A_scaled_column_width_never_passes_the_largest_width_that_a_user_can_save()
        {
            Assert.AreEqual(ListColumns.MaximumWidth, ListColumnRules.ScaledWidth(ListColumns.MaximumWidth, 1.3));
            Assert.AreEqual(ListColumns.MaximumWidth, ListColumnRules.ScaledWidth(700, 1.3));
            Assert.AreEqual(780, ListColumnRules.ScaledWidth(600, 1.3), "600 x 1.3 = 780 stays below the largest width");
            Assert.AreEqual(ListColumns.MaximumWidth, ListColumnRules.ScaledWidth(650, 1.3), "650 x 1.3 = 845 is cut to 800");
            Assert.AreEqual(176 * 1.3, ListColumnRules.ScaledWidth(176, 1.3), 4, "a normal width is scaled");
            Assert.AreEqual(176, ListColumnRules.ScaledWidth(176, 1));
        }

        /// <summary>A source that estimates on request, like the engine source: it records what each scan was asked.</summary>
        private sealed class OnRequestSource : IApplicationSource
        {
            private readonly System.Collections.Generic.List<ApplicationInfo> _apps;
            public readonly System.Collections.Generic.List<bool> Scans = new();
            public int NotChecked;

            public OnRequestSource(params ApplicationInfo[] apps) => _apps = apps.ToList();
            public bool EstimatesLastUsedOnRequest => true;
            public bool EstimateLastUsed { get; set; }

            public System.Threading.Tasks.Task<ApplicationScanResult> GetApplicationsAsync(IProgress<string>? progress, System.Threading.CancellationToken cancellationToken)
            {
                Scans.Add(EstimateLastUsed);
                return System.Threading.Tasks.Task.FromResult(new ApplicationScanResult(_apps) { LastUsedNotChecked = NotChecked });
            }
        }

        private static System.Collections.Generic.IReadOnlyList<ColumnState> WithLastUsed(bool visible)
        {
            return ListColumns.Defaults.Select(x => x.Column == ListColumn.LastUsed ? x with { IsVisible = visible } : x).ToList();
        }

        [TestMethod]
        public void A_scan_with_the_column_hidden_does_not_estimate_and_showing_the_column_scans_once_more_with_the_estimate()
        {
            var source = new OnRequestSource(App("A"), App("B"));
            var viewModel = new MainWindowViewModel(source, null, new InMemorySettingsStore(), new FakeApplicationTools());
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            CollectionAssert.AreEqual(new[] { false }, source.Scans, "hidden by default: the registry is not read for the column");

            viewModel.SetColumns(WithLastUsed(true));
            for (var i = 0; i < 200 && source.Scans.Count < 2; i++) System.Threading.Thread.Sleep(10);
            CollectionAssert.AreEqual(new[] { false, true }, source.Scans, "shown on demand: one more scan with the estimate");

            // The same choice again, and hiding the column, ask for nothing
            viewModel.SetColumns(WithLastUsed(true));
            viewModel.SetColumns(WithLastUsed(false));
            System.Threading.Thread.Sleep(100);
            Assert.AreEqual(2, source.Scans.Count);
        }

        [TestMethod]
        public void Sorting_by_the_last_use_asks_for_the_estimate_too_and_a_saved_visible_column_is_estimated_by_the_first_scan()
        {
            var source = new OnRequestSource(App("A"));
            var viewModel = new MainWindowViewModel(source, null, new InMemorySettingsStore(), new FakeApplicationTools());
            viewModel.ReloadAsync().GetAwaiter().GetResult();

            viewModel.SelectedSort = viewModel.SortOptions.First(x => x.Value == SortOrder.LastUsed);
            for (var i = 0; i < 200 && source.Scans.Count < 2; i++) System.Threading.Thread.Sleep(10);
            CollectionAssert.AreEqual(new[] { false, true }, source.Scans);

            var store = new InMemorySettingsStore();
            store.Save(new AppSettings { Columns = ListColumns.ToSettings(WithLastUsed(true)) });
            var second = new OnRequestSource(App("A"));
            var other = new MainWindowViewModel(second, null, store, new FakeApplicationTools());
            other.ReloadAsync().GetAwaiter().GetResult();
            CollectionAssert.AreEqual(new[] { true }, second.Scans, "one scan, with the estimate");
        }

        [TestMethod]
        public void A_source_that_has_the_dates_already_is_never_scanned_again_for_the_column()
        {
            var source = new FakeApplicationSource(new[] { WithUse("A", Used, LastUsedSourceKind.Prefetch) });
            var viewModel = new MainWindowViewModel(source, null, new InMemorySettingsStore(), new FakeApplicationTools());
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            var before = viewModel.Names().Count();

            viewModel.SetColumns(WithLastUsed(true));
            System.Threading.Thread.Sleep(100);

            Assert.IsFalse(viewModel.IsLoading);
            Assert.AreEqual(before, viewModel.Names().Count());
        }

        [TestMethod]
        public void The_status_text_says_how_many_applications_were_not_checked_because_of_the_time_limit()
        {
            var source = new OnRequestSource(App("A")) { NotChecked = 3 };
            var viewModel = new MainWindowViewModel(source, null, new InMemorySettingsStore(), new FakeApplicationTools());
            viewModel.ReloadAsync().GetAwaiter().GetResult();

            Assert.AreEqual(string.Format(CultureInfo.CurrentCulture, Strings.Status_LastUseTimeLimit, 3), viewModel.StatusText);
            Assert.AreNotEqual(Strings.Status_Ready, viewModel.StatusText);

            source.NotChecked = 0;
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            Assert.AreEqual(Strings.Status_Ready, viewModel.StatusText);
        }

        [TestMethod]
        public void The_source_kinds_have_the_values_of_the_engine_source()
        {
            foreach (var name in Enum.GetNames(typeof(LastUsedSource)))
                Assert.AreEqual((int)Enum.Parse(typeof(LastUsedSource), name), (int)Enum.Parse(typeof(LastUsedSourceKind), name), name);
            Assert.AreEqual(Enum.GetNames(typeof(LastUsedSource)).Length, Enum.GetNames(typeof(LastUsedSourceKind)).Length);
        }
    }
}
