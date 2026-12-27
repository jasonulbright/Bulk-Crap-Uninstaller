using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>The optional column "Last used (estimated)" in the open window: the header, the cell, the tooltip and the sort.</summary>
    public partial class MainWindowHeadlessTests
    {
        private static void ShowLastUsed(MainWindowViewModel viewModel)
        {
            viewModel.SetColumns(ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Name, true, 0),
                new ColumnState(ListColumn.Size, true, 72),
                new ColumnState(ListColumn.LastUsed, true, 176)
            }));
            Dispatcher.UIThread.RunJobs();
        }

        [TestMethod]
        public Task The_last_used_column_is_hidden_by_default_then_shows_a_date_a_tooltip_with_the_source_and_an_empty_cell_for_no_date()
        {
            return RunDemo(1920, 900, (window, viewModel, _) =>
            {
                Assert.IsFalse(window.ListLayout!.Shows("LastUsed"), "hidden by default");
                Assert.IsFalse(window.FindControl<Button>("LastUsedHeader")!.IsEffectivelyVisible);

                ShowLastUsed(viewModel);
                Assert.IsTrue(window.ListLayout!.Shows("LastUsed"));

                var header = window.FindControl<Button>("LastUsedHeader")!;
                Assert.IsTrue(header.IsEffectivelyVisible && header.Bounds.Height >= 24);
                var name = ControlAutomationPeer.CreatePeerForElement(header).GetName();
                StringAssert.Contains(name, Strings.Column_LastUsed);
                StringAssert.Contains(name.ToLowerInvariant(), "estimated", "the header says that the date is an estimate");

                var dated = 0;
                var empty = 0;
                foreach (var (item, row) in RealizedRows(window))
                {
                    var cell = item.GetVisualDescendants().OfType<TextBlock>().Single(x => ColumnGrid.GetKey(x) == "LastUsed");
                    Assert.IsTrue(cell.IsEffectivelyVisible && cell.Bounds.Width > 0, row.Name);
                    Assert.AreEqual(row.LastUsed, cell.Text, row.Name);
                    Assert.AreEqual(row.LastUsedTip, ToolTip.GetTip(cell), row.Name);
                    // The accessible name is the property of the cell. The automation peer of a text block is not asked here: a peer that is
                    // created before the binding is set keeps the text of the cell, so only the property is pinned.
                    Assert.AreEqual(row.LastUsedTip, Avalonia.Automation.AutomationProperties.GetName(cell), row.Name);
                    if (row.Info.LastUsedEstimate.HasValue)
                    {
                        Assert.IsTrue(row.LastUsed.Length > 0, row.Name);
                        StringAssert.Contains(row.LastUsedTip, ApplicationRowViewModel.LastUsedSourceText(row.Info.LastUsedSource), row.Name);
                        dated++;
                    }
                    else
                    {
                        Assert.AreEqual(string.Empty, cell.Text, row.Name + " has no estimate: an empty cell");
                        empty++;
                    }
                }
                Assert.IsTrue(dated >= 3 && empty >= 2, dated + " with a date, " + empty + " without");

                // A click on the name sorts, the most recent first, and the rows with no date come last
                header.Command!.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.AreEqual(SortOrder.LastUsed, viewModel.SelectedSort.Value);
                var dates = viewModel.Entries.OfType<ApplicationRowViewModel>().Select(x => x.Info.LastUsedEstimate).ToList();
                var firstEmpty = dates.FindIndex(x => !x.HasValue);
                Assert.IsTrue(firstEmpty > 0 && dates.Skip(firstEmpty).All(x => !x.HasValue), "applications with no date come last");
                CollectionAssert.AreEqual(dates.Take(firstEmpty).OrderByDescending(x => x).ToList(), dates.Take(firstEmpty).ToList());
            });
        }

        [TestMethod]
        public Task The_columns_grow_with_the_text_size_so_that_a_badge_and_a_column_name_are_not_cut()
        {
            return RunDemo(1920, 900, (window, viewModel, _) =>
            {
                try
                {
                    var standard = window.ListLayout!.Tracks.ToDictionary(x => x.Key, x => x.Width.Value);
                    viewModel.SelectedTextSize = viewModel.TextSizeOptions[2];
                    Dispatcher.UIThread.RunJobs();
                    var largest = window.ListLayout!.Tracks.ToDictionary(x => x.Key, x => x.Width.Value);

                    Assert.AreEqual(standard["Certificate"] * 1.3, largest["Certificate"], 4.01, "the certificate column grows with the text");
                    Assert.IsTrue(largest["Size"] > standard["Size"]);
                    Assert.IsTrue(largest["Certificate"] % 4 == 0 && largest["Size"] % 4 == 0, "on the 4 pixel grid");
                    Assert.AreEqual(standard["Name"], largest["Name"], "the name takes the free width as before");
                }
                finally
                {
                    Themes.AppTextSize.Apply(Application.Current!, TextSizeLevel.Standard);
                }
            });
        }
    }
}
