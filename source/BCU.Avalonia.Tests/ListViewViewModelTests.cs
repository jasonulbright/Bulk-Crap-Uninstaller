using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
    ///     The view of the list (quick filters), the advanced filter with an uninstall list file, the columns, the
    ///     check boxes, the double click, the regions of the window and the new values of the details pane. Every
    ///     service is a fake or works on a file in a folder of the test. Nothing is uninstalled and no program starts.
    /// </summary>
    [TestClass]
    public class ListViewViewModelTests
    {
        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-list-view", Guid.NewGuid().ToString("N"));

        [ClassInitialize]
        public static void CreateFixtures(TestContext context)
        {
            Directory.CreateDirectory(FixtureRoot);
        }

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
        }

        private sealed class Rig
        {
            public FakeUninstallService Uninstall { get; } = new();
            public InMemorySettingsStore Settings { get; } = new();
            public FakeApplicationTools Tools { get; } = new();
            public UninstallListFilterService Filters { get; } = new();
            public FakeFilePicker Picker { get; } = new();
            public MainWindowViewModel ViewModel { get; }

            public Rig(params ApplicationInfo[] applications) : this(null, applications)
            {
            }

            public Rig(AppSettings? settings, params ApplicationInfo[] applications)
            {
                if (settings != null) Settings.Save(settings);
                ViewModel = new MainWindowViewModel(new FakeApplicationSource(applications), Uninstall, Settings, Tools, listFilters: Filters, filePicker: Picker);
                ViewModel.ReloadAsync().GetAwaiter().GetResult();
            }

            public AppSettings Saved => Settings.Load();

            public ApplicationRowViewModel Row(string name) => ViewModel.VisibleRows.Single(x => x.Name == name);
        }

        /// <summary>One application of each kind that a view or a filter tells apart.</summary>
        private static ApplicationInfo[] Mixed() => new[]
        {
            App("Alpha"),
            App("Browser") with { IsWebBrowser = true },
            App("Broken", validUninstaller: false),
            App("Component", isSystemComponent: true),
            App("Guarded", isProtected: true),
            App("Microsoft Tool", publisher: "Microsoft Corporation"),
            App("Orphan", CertificateState.Unregistered) with { IsRegistered = false },
            App("Starter") with { StartupEntryCount = 2 },
            App("Store", CertificateState.StoreApp),
            App("Tweak", isTweak: true)
        };

        private static void Finish(Task task)
        {
            // The test of an advanced filter and the read of a list file run on a background thread
            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(30)), "the step did not end");
            task.GetAwaiter().GetResult();
        }

        private static FilterListModel Filter(string text, FilterComparison comparison = FilterComparison.Contains,
            string property = "", bool exclude = false, bool invert = false)
        {
            return new FilterListModel
            {
                Rules = new[]
                {
                    new FilterRuleModel
                    {
                        Name = "Test",
                        Exclude = exclude,
                        Conditions = new[] { new FilterConditionModel { Text = text, Comparison = comparison, Property = property, Invert = invert } }
                    }
                }
            };
        }

        // ---- Invert selection ----

        [TestMethod]
        public void Invert_selection_turns_the_check_of_each_shown_row_around()
        {
            var rig = new Rig(App("Alpha"), App("Beta"), App("Gamma"), App("Hidden", isSystemComponent: true));
            var viewModel = rig.ViewModel;
            Assert.IsTrue(viewModel.InvertSelectionCommand.CanExecute(null));
            rig.Row("Beta").IsChecked = true;

            viewModel.InvertSelectionCommand.Execute(null);

            CollectionAssert.AreEqual(new[] { "Alpha", "Gamma" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());
            Assert.AreEqual(2, viewModel.CheckedCount);

            viewModel.InvertSelectionCommand.Execute(null);
            CollectionAssert.AreEqual(new[] { "Beta" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void Invert_selection_leaves_a_row_that_a_filter_hides()
        {
            var rig = new Rig(App("Alpha"), App("Beta"));
            rig.Row("Beta").IsChecked = true;
            rig.ViewModel.SearchText = "Alpha";

            rig.ViewModel.InvertSelectionCommand.Execute(null);
            rig.ViewModel.SearchText = string.Empty;

            Assert.IsTrue(rig.Row("Alpha").IsChecked);
            Assert.IsTrue(rig.Row("Beta").IsChecked, "the hidden row keeps its check");
        }

        [TestMethod]
        public void Invert_selection_is_disabled_for_an_empty_list()
        {
            var rig = new Rig();
            Assert.IsFalse(rig.ViewModel.InvertSelectionCommand.CanExecute(null));
        }

        // ---- View (quick filters) ----

        [TestMethod]
        public void The_view_box_has_the_views_of_the_quick_filter_menu_and_view_invalid()
        {
            var rig = new Rig(Mixed());

            CollectionAssert.AreEqual(
                new[]
                {
                    Strings.View_Default, Strings.View_BasicApplications, Strings.View_SystemComponents, Strings.View_Everything,
                    Strings.View_StartedAutomatically, Strings.View_WebBrowsers, Strings.View_Invalid, Strings.View_Custom
                },
                rig.ViewModel.QuickFilterOptions.Select(x => x.Label).ToArray());
            Assert.IsFalse(rig.ViewModel.QuickFilterOptions.Last().IsSelectable, "Custom is not a choice");
            Assert.AreEqual(QuickFilter.Default, rig.ViewModel.SelectedQuickFilter.Value, "new settings are the default view");
        }

        [DataTestMethod]
        [DataRow(QuickFilter.Default, "Alpha,Broken,Browser,Microsoft Tool,Orphan,Starter,Store,Tweak")]
        [DataRow(QuickFilter.BasicApplications, "Alpha,Broken,Browser,Starter,Store")]
        [DataRow(QuickFilter.SystemComponents, "Component")]
        [DataRow(QuickFilter.Everything, "Alpha,Broken,Browser,Component,Guarded,Microsoft Tool,Orphan,Starter,Store,Tweak")]
        [DataRow(QuickFilter.StartedAutomatically, "Starter")]
        [DataRow(QuickFilter.WebBrowsers, "Browser")]
        [DataRow(QuickFilter.Invalid, "Broken")]
        public void A_view_shows_its_applications(QuickFilter filter, string expected)
        {
            var rig = new Rig(Mixed());
            var viewModel = rig.ViewModel;

            viewModel.SelectedQuickFilter = viewModel.QuickFilterOptions.Single(x => x.Value == filter);

            Assert.AreEqual(expected, string.Join(",", viewModel.Names()));
            Assert.AreEqual(filter, viewModel.SelectedQuickFilter.Value);
        }

        [TestMethod]
        public void A_view_sets_the_switches_of_the_pane_as_the_windows_forms_window_does()
        {
            var rig = new Rig(Mixed());
            var viewModel = rig.ViewModel;

            viewModel.ApplyQuickFilter(QuickFilter.BasicApplications);
            Assert.IsTrue(viewModel.HideMicrosoft);
            Assert.IsFalse(viewModel.ShowUnregistered);
            Assert.IsFalse(viewModel.ShowSystemComponents);
            Assert.IsFalse(viewModel.ShowProtected);
            Assert.IsTrue(viewModel.ShowStoreApps);
            Assert.IsFalse(viewModel.ShowTweaks);
            Assert.AreEqual(ListCondition.None, viewModel.Only);

            viewModel.ApplyQuickFilter(QuickFilter.SystemComponents);
            Assert.IsFalse(viewModel.HideMicrosoft);
            Assert.IsFalse(viewModel.ShowUnregistered);
            Assert.IsTrue(viewModel.ShowSystemComponents);
            Assert.IsFalse(viewModel.ShowProtected);
            Assert.IsTrue(viewModel.ShowStoreApps);
            Assert.IsTrue(viewModel.ShowTweaks);
            Assert.AreEqual(ListCondition.SystemComponents, viewModel.Only);

            viewModel.ApplyQuickFilter(QuickFilter.Invalid);
            Assert.IsTrue(viewModel.ShowUnregistered && viewModel.ShowSystemComponents && viewModel.ShowProtected &&
                          viewModel.ShowStoreApps && viewModel.ShowTweaks && !viewModel.HideMicrosoft);
            Assert.AreEqual(ListCondition.Invalid, viewModel.Only);
        }

        [TestMethod]
        public void A_switch_that_the_user_changes_gives_the_custom_view()
        {
            var rig = new Rig(Mixed());
            var viewModel = rig.ViewModel;
            var raised = new List<string?>();
            viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            viewModel.ShowProtected = true;

            Assert.IsNull(viewModel.SelectedQuickFilter.Value);
            Assert.AreEqual(Strings.View_Custom, viewModel.SelectedQuickFilter.Label);
            CollectionAssert.Contains(raised, nameof(MainWindowViewModel.SelectedQuickFilter));

            // The entry "Custom" changes nothing when a control sets it
            viewModel.SelectedQuickFilter = viewModel.QuickFilterOptions.Last();
            Assert.IsTrue(viewModel.ShowProtected);

            viewModel.ShowProtected = false;
            Assert.AreEqual(QuickFilter.Default, viewModel.SelectedQuickFilter.Value);
        }

        [TestMethod]
        public void A_view_with_a_condition_keeps_its_condition_when_a_switch_changes()
        {
            var rig = new Rig(App("Edge", publisher: "Microsoft Corporation") with { IsWebBrowser = true },
                App("Willow") with { IsWebBrowser = true }, App("Alpha"));
            var viewModel = rig.ViewModel;
            viewModel.ApplyQuickFilter(QuickFilter.WebBrowsers);
            CollectionAssert.AreEqual(new[] { "Edge", "Willow" }, viewModel.Names());

            viewModel.HideMicrosoft = true;

            CollectionAssert.AreEqual(new[] { "Willow" }, viewModel.Names());
            Assert.AreEqual(QuickFilter.WebBrowsers, viewModel.SelectedQuickFilter.Value);
        }

        [TestMethod]
        public void The_view_is_saved_and_read_again()
        {
            var rig = new Rig(Mixed());
            rig.ViewModel.ApplyQuickFilter(QuickFilter.StartedAutomatically);

            Assert.AreEqual(ListCondition.StartedAutomatically, rig.Saved.Only);
            Assert.IsTrue(rig.Saved.ShowProtected);

            var again = new Rig(rig.Saved, Mixed());
            Assert.AreEqual(QuickFilter.StartedAutomatically, again.ViewModel.SelectedQuickFilter.Value);
            CollectionAssert.AreEqual(new[] { "Starter" }, again.ViewModel.Names());
        }

        [TestMethod]
        public void The_chips_count_the_applications_of_the_view()
        {
            var rig = new Rig(Mixed());
            rig.ViewModel.ApplyQuickFilter(QuickFilter.Invalid);

            Assert.AreEqual(1, rig.ViewModel.Chip(null).Count);
            Assert.AreEqual(1, rig.ViewModel.Chip(CertificateState.Verified).Count);
            Assert.AreEqual(0, rig.ViewModel.Chip(CertificateState.StoreApp).Count);
        }

        // ---- Advanced filter ----

        [TestMethod]
        public void The_filter_service_lists_the_properties_of_the_engine()
        {
            var properties = new UninstallListFilterService().Properties;

            Assert.AreEqual(string.Empty, properties[0].Id, "the first entry stands for all properties");
            Assert.AreEqual(Strings.Filter_AllProperties, properties[0].Label);
            foreach (var id in new[]
                     {
                         nameof(ApplicationUninstallerEntry.DisplayName), nameof(ApplicationUninstallerEntry.Publisher),
                         nameof(ApplicationUninstallerEntry.SystemComponent), nameof(ApplicationUninstallerEntry.IsValid),
                         nameof(ApplicationUninstallerEntry.IsWebBrowser), nameof(ApplicationUninstallerEntry.HasStartups),
                         nameof(ApplicationUninstallerEntry.UninstallerKind)
                     })
                Assert.IsTrue(properties.Any(x => x.Id == id), id);

            CollectionAssert.AreEqual(new[] { bool.TrueString, bool.FalseString },
                properties.Single(x => x.Id == nameof(ApplicationUninstallerEntry.IsValid)).Values!.ToArray());
            Assert.IsNull(properties.Single(x => x.Id == nameof(ApplicationUninstallerEntry.Publisher)).Values);
            Assert.IsTrue(properties.All(x => !string.IsNullOrWhiteSpace(x.Label)));
        }

        [TestMethod]
        public void A_filter_matches_with_the_rules_of_the_uninstall_list_of_the_engine()
        {
            var service = new UninstallListFilterService();
            var applications = Mixed();
            string[] Match(FilterListModel list) => service.Match(list, applications).Ids.OrderBy(x => x, StringComparer.Ordinal).ToArray();

            CollectionAssert.AreEqual(new[] { "Alpha" }, Match(Filter("alp")));
            CollectionAssert.AreEqual(new[] { "Microsoft Tool" }, Match(Filter("Microsoft", FilterComparison.StartsWith, nameof(ApplicationUninstallerEntry.Publisher))));
            CollectionAssert.AreEqual(new[] { "Component" }, Match(Filter("True", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.SystemComponent))));
            CollectionAssert.AreEqual(new[] { "Broken" }, Match(Filter("False", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.IsValid))));
            CollectionAssert.AreEqual(new[] { "Browser" }, Match(Filter("True", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.IsWebBrowser))));
            CollectionAssert.AreEqual(new[] { "Starter" }, Match(Filter("True", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.HasStartups))));
            CollectionAssert.AreEqual(new[] { "Alpha", "Broken" }, Match(Filter("^(Alpha|Broken)$", FilterComparison.Regex, nameof(ApplicationUninstallerEntry.DisplayName))));

            // Only an exclude filter: every application that it does not match
            var withoutB = Match(Filter("B", FilterComparison.StartsWith, nameof(ApplicationUninstallerEntry.DisplayName), exclude: true));
            Assert.AreEqual(applications.Length - 2, withoutB.Length);
            CollectionAssert.DoesNotContain(withoutB, "Broken");
            CollectionAssert.DoesNotContain(withoutB, "Browser");

            Assert.AreEqual(0, Match(new FilterListModel()).Length, "a list with no filter matches nothing");
        }

        [TestMethod]
        public void An_engine_scan_is_tested_through_the_session()
        {
            var session = new EngineSession();
            var entries = new[]
            {
                new ApplicationUninstallerEntry { DisplayName = "Seven", Publisher = "Igor" },
                new ApplicationUninstallerEntry { DisplayName = "Eight", Publisher = "Other", SystemComponent = true }
            };
            session.SetScan(new[] { "scan-0", "scan-1" }, entries, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            var service = new UninstallListFilterService(session);
            var applications = new[]
            {
                new ApplicationInfo { Id = "scan-0", Name = "Seven" },
                new ApplicationInfo { Id = "scan-1", Name = "Eight" },
                new ApplicationInfo { Id = "old-scan", Name = "Gone" }
            };

            var matches = service.Match(Filter("True", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.SystemComponent)), applications);

            CollectionAssert.AreEqual(new[] { "scan-1" }, matches.Ids.ToArray());
        }

        [TestMethod]
        public void An_advanced_filter_takes_the_place_of_the_view_and_of_the_switches()
        {
            var rig = new Rig(Mixed());
            var viewModel = rig.ViewModel;
            Assert.IsFalse(viewModel.Names().Contains("Component"), "the default view hides a system component");
            Assert.IsFalse(viewModel.IsAdvancedFilterActive);
            Assert.IsTrue(viewModel.CanUseSimpleFilters);
            Assert.IsFalse(viewModel.ClearAdvancedFilterCommand.CanExecute(null));

            Finish(viewModel.SetAdvancedFilterAsync(Filter("o", FilterComparison.Contains, nameof(ApplicationUninstallerEntry.DisplayName))));

            CollectionAssert.AreEqual(new[] { "Broken", "Browser", "Component", "Microsoft Tool", "Orphan", "Store" }, viewModel.Names());
            Assert.IsTrue(viewModel.IsAdvancedFilterActive);
            Assert.IsFalse(viewModel.CanUseSimpleFilters);
            Assert.AreEqual(string.Format(Strings.Filter_ActiveText, 1), viewModel.AdvancedFilterText);
            Assert.AreEqual(6, viewModel.Chip(null).Count, "the chips count the applications of the filter");

            // The search box and the chips still apply
            viewModel.SearchText = "Bro";
            CollectionAssert.AreEqual(new[] { "Broken", "Browser" }, viewModel.Names());
            viewModel.SearchText = string.Empty;

            Assert.IsTrue(viewModel.ClearAdvancedFilterCommand.CanExecute(null));
            viewModel.ClearAdvancedFilterCommand.Execute(null);

            Assert.IsFalse(viewModel.IsAdvancedFilterActive);
            Assert.AreEqual(Strings.Filter_Cleared, viewModel.StatusText);
            Assert.IsFalse(viewModel.Names().Contains("Component"));
            Assert.AreEqual(QuickFilter.Default, viewModel.SelectedQuickFilter.Value, "the view is as before");
        }

        [TestMethod]
        public void An_advanced_filter_is_tested_again_after_a_reload_and_is_not_saved()
        {
            var rig = new Rig(Mixed());
            Finish(rig.ViewModel.SetAdvancedFilterAsync(Filter("Alpha")));
            var before = rig.Saved;

            rig.ViewModel.ReloadAsync().GetAwaiter().GetResult();

            CollectionAssert.AreEqual(new[] { "Alpha" }, rig.ViewModel.Names());
            Assert.AreEqual(before, rig.Saved);
            Assert.IsFalse(new Rig(rig.Saved, Mixed()).ViewModel.IsAdvancedFilterActive, "a new window has no advanced filter");
        }

        [TestMethod]
        public void The_filter_dialog_builds_a_filter_and_applies_it()
        {
            var rig = new Rig(Mixed());
            var viewModel = rig.ViewModel;
            Assert.IsTrue(viewModel.OpenAdvancedFilterCommand.CanExecute(null));

            viewModel.OpenAdvancedFilterCommand.Execute(null);

            var dialog = (AdvancedFilterViewModel)viewModel.ActiveDialog!;
            Assert.IsTrue(viewModel.IsDialogOpen);
            Assert.IsFalse(viewModel.IsMainEnabled);
            Assert.IsTrue(dialog.HasNoRules);
            Assert.IsFalse(dialog.ClearCommand.CanExecute(null), "the list has no advanced filter yet");
            Assert.IsFalse(viewModel.OpenColumnsCommand.CanExecute(null), "one dialog at a time");

            dialog.AddRuleCommand.Execute(null);
            var rule = dialog.Rules.Single();
            Assert.AreEqual(string.Format(Strings.Filter_NewName, 1), rule.Name);
            Assert.IsFalse(rule.Kind.Exclude);
            var condition = rule.Conditions.Single();
            condition.Property = condition.Properties.Single(x => x.Id == nameof(ApplicationUninstallerEntry.SystemComponent));
            Assert.AreEqual("True, False", condition.ValueHint);
            condition.Comparison = condition.Comparisons.Single(x => x.Value == FilterComparison.Equals);
            condition.Text = "True";

            dialog.ApplyCommand.Execute(null);

            // The dialog closes at once. The list changes when the test of the filter ends.
            Assert.IsNull(viewModel.ActiveDialog);
            Finish(viewModel.FilterTask);
            Assert.IsTrue(viewModel.IsMainEnabled);
            CollectionAssert.AreEqual(new[] { "Component" }, viewModel.Names());
            Assert.AreEqual(string.Format(Strings.Filter_Applied, 1), viewModel.StatusText);

            // The dialog opens again with the filter of the list, and can take it off
            viewModel.OpenAdvancedFilterCommand.Execute(null);
            dialog = (AdvancedFilterViewModel)viewModel.ActiveDialog!;
            Assert.AreEqual("True", dialog.Rules.Single().Conditions.Single().Text);
            Assert.IsTrue(dialog.ClearCommand.CanExecute(null));
            dialog.ClearCommand.Execute(null);
            Assert.IsFalse(viewModel.IsAdvancedFilterActive);
            Assert.IsNull(viewModel.ActiveDialog);
        }

        [TestMethod]
        public void The_filter_dialog_changes_nothing_on_cancel_and_removes_filters_and_conditions()
        {
            var rig = new Rig(Mixed());
            var viewModel = rig.ViewModel;
            var names = viewModel.Names();
            viewModel.OpenAdvancedFilterCommand.Execute(null);
            var dialog = (AdvancedFilterViewModel)viewModel.ActiveDialog!;
            var first = dialog.AddRule();
            var second = dialog.AddRule();
            Assert.AreEqual(string.Format(Strings.Filter_NewName, 2), second.Name);
            first.AddConditionCommand.Execute(null);
            Assert.AreEqual(2, first.Conditions.Count);
            first.Conditions[0].RemoveCommand.Execute(null);
            Assert.AreEqual(1, first.Conditions.Count);
            second.RemoveCommand.Execute(null);
            Assert.AreSame(first, dialog.Rules.Single());

            dialog.CancelCommand.Execute(null);

            Assert.IsNull(viewModel.ActiveDialog);
            Assert.IsFalse(viewModel.IsAdvancedFilterActive);
            CollectionAssert.AreEqual(names, viewModel.Names());
        }

        [TestMethod]
        public void The_filter_dialog_applied_with_no_filter_takes_the_filter_off()
        {
            var rig = new Rig(Mixed());
            Finish(rig.ViewModel.SetAdvancedFilterAsync(Filter("Alpha")));
            rig.ViewModel.OpenAdvancedFilterCommand.Execute(null);
            var dialog = (AdvancedFilterViewModel)rig.ViewModel.ActiveDialog!;
            dialog.Rules.Single().RemoveCommand.Execute(null);

            dialog.ApplyCommand.Execute(null);

            Assert.IsFalse(rig.ViewModel.IsAdvancedFilterActive);
            Assert.AreEqual(Strings.Filter_Cleared, rig.ViewModel.StatusText);
        }

        // ---- Uninstall list file (.bcul) ----

        [TestMethod]
        public void An_uninstall_list_is_saved_and_read_again_in_the_format_of_the_engine()
        {
            var service = new UninstallListFilterService();
            var path = Path.Combine(FixtureRoot, "round-trip.bcul");
            var list = new FilterListModel
            {
                Rules = new[]
                {
                    new FilterRuleModel
                    {
                        Name = "Runtimes",
                        Conditions = new[]
                        {
                            new FilterConditionModel { Text = "Runtime", Comparison = FilterComparison.Contains, Property = nameof(ApplicationUninstallerEntry.DisplayName) },
                            new FilterConditionModel { Text = "Contoso", Comparison = FilterComparison.Equals, Property = nameof(ApplicationUninstallerEntry.Publisher), Invert = true }
                        }
                    },
                    new FilterRuleModel
                    {
                        Name = "No previews",
                        Exclude = true,
                        Enabled = false,
                        Conditions = new[] { new FilterConditionModel { Text = "preview", Comparison = FilterComparison.Any } }
                    }
                }
            };

            Assert.IsNull(service.Save(path, list));
            var loaded = service.Load(path, out var problem);

            Assert.AreEqual(string.Empty, problem);
            Assert.AreEqual(list, loaded);

            // The file is the XML of the engine, so BCU-console and the Windows Forms window read it
            var engine = UninstallTools.Lists.UninstallList.ReadFromFile(path);
            Assert.AreEqual(2, engine.Filters.Count);
            Assert.AreEqual("Runtimes", engine.Filters[0].Name);
            Assert.IsTrue(engine.Filters[1].Exclude);
            Assert.AreEqual(nameof(ApplicationUninstallerEntry.Publisher), engine.Filters[0].ComparisonEntries[1].TargetPropertyId);
            Assert.IsTrue(engine.Filters[0].ComparisonEntries[1].InvertResults);
        }

        [TestMethod]
        public void A_file_that_is_no_uninstall_list_gives_the_reason()
        {
            var service = new UninstallListFilterService();
            var notXml = Path.Combine(FixtureRoot, "not-xml.bcul");
            File.WriteAllText(notXml, "this is not a list");
            var otherRoot = Path.Combine(FixtureRoot, "other-root.bcul");
            File.WriteAllText(otherRoot, "<Settings><Value>1</Value></Settings>");

            Assert.IsNull(service.Load(notXml, out var first));
            Assert.IsFalse(string.IsNullOrWhiteSpace(first));
            Assert.IsNull(service.Load(otherRoot, out var second));
            Assert.IsFalse(string.IsNullOrWhiteSpace(second));
            Assert.IsNull(service.Load(Path.Combine(FixtureRoot, "missing.bcul"), out var third));
            Assert.IsFalse(string.IsNullOrWhiteSpace(third));
            Assert.IsNotNull(service.Save(Path.Combine(FixtureRoot, "no-such-folder", "list.bcul"), Filter("a")));
        }

        [TestMethod]
        public void Open_uninstall_list_asks_for_a_file_and_makes_its_filters_the_advanced_filter()
        {
            var rig = new Rig(Mixed());
            var path = Path.Combine(FixtureRoot, "open.bcul");
            Assert.IsNull(rig.Filters.Save(path, Filter("Store", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.DisplayName))));
            rig.Picker.OpenPath = path;
            Assert.IsTrue(rig.ViewModel.OpenUninstallListCommand.CanExecute(null));

            Finish(rig.ViewModel.OpenUninstallListAsync());

            CollectionAssert.AreEqual(new[] { Strings.Filter_OpenTitle }, rig.Picker.OpenRequests);
            Assert.IsTrue(rig.ViewModel.IsAdvancedFilterActive);
            CollectionAssert.AreEqual(new[] { "Store" }, rig.ViewModel.Names());
            Assert.AreEqual(string.Format(Strings.Filter_Opened, "open.bcul", 1), rig.ViewModel.StatusText);
        }

        [TestMethod]
        public void Open_uninstall_list_changes_nothing_when_the_user_picks_no_file_or_a_bad_file()
        {
            var rig = new Rig(Mixed());
            var names = rig.ViewModel.Names();

            rig.Picker.OpenPath = null;
            Finish(rig.ViewModel.OpenUninstallListAsync());
            Assert.IsFalse(rig.ViewModel.IsAdvancedFilterActive);
            Assert.AreEqual(Strings.Status_Ready, rig.ViewModel.StatusText);

            var bad = Path.Combine(FixtureRoot, "bad.bcul");
            File.WriteAllText(bad, "<UninstallList><Filters><Filter>");
            rig.Picker.OpenPath = bad;
            Finish(rig.ViewModel.OpenUninstallListAsync());
            Assert.IsFalse(rig.ViewModel.IsAdvancedFilterActive);
            StringAssert.StartsWith(rig.ViewModel.StatusText, Strings.Filter_OpenFailed.Replace("{0}", string.Empty));

            var empty = Path.Combine(FixtureRoot, "empty.bcul");
            Assert.IsNull(rig.Filters.Save(empty, new FilterListModel()));
            rig.Picker.OpenPath = empty;
            Finish(rig.ViewModel.OpenUninstallListAsync());
            Assert.IsFalse(rig.ViewModel.IsAdvancedFilterActive);
            Assert.AreEqual(string.Format(Strings.Filter_OpenedEmpty, "empty.bcul"), rig.ViewModel.StatusText);
            CollectionAssert.AreEqual(names, rig.ViewModel.Names());
        }

        [TestMethod]
        public void The_window_without_a_file_picker_or_a_filter_service_has_the_commands_disabled()
        {
            var viewModel = Loaded(App("Alpha"));

            Assert.IsFalse(viewModel.OpenAdvancedFilterCommand.CanExecute(null));
            Assert.IsFalse(viewModel.OpenUninstallListCommand.CanExecute(null));
            Finish(viewModel.SetAdvancedFilterAsync(Filter("zzz")));
            Assert.IsFalse(viewModel.IsAdvancedFilterActive, "no service can test the filter");
            CollectionAssert.AreEqual(new[] { "Alpha" }, viewModel.Names());
        }

        [TestMethod]
        public void The_filter_dialog_opens_and_saves_a_list_with_the_file_picker()
        {
            var rig = new Rig(Mixed());
            var source = Path.Combine(FixtureRoot, "dialog-open.bcul");
            Assert.IsNull(rig.Filters.Save(source, Filter("Tweak")));
            rig.ViewModel.OpenAdvancedFilterCommand.Execute(null);
            var dialog = (AdvancedFilterViewModel)rig.ViewModel.ActiveDialog!;

            rig.Picker.OpenPath = source;
            Finish(dialog.OpenListAsync());

            Assert.AreEqual("Tweak", dialog.Rules.Single().Conditions.Single().Text);
            Assert.AreEqual(string.Format(Strings.Filter_Opened, "dialog-open.bcul", 1), dialog.Message);
            Assert.IsFalse(dialog.HasProblem);
            Assert.IsFalse(rig.ViewModel.IsAdvancedFilterActive, "the list changes only on Apply");

            var target = Path.Combine(FixtureRoot, "dialog-save.bcul");
            rig.Picker.SavePath = target;
            dialog.Rules.Single().Name = "Renamed";
            Finish(dialog.SaveListAsync());

            Assert.AreEqual(string.Format(Strings.Filter_Saved, "dialog-save.bcul"), dialog.Message);
            Assert.AreEqual("Renamed", rig.Filters.Load(target, out _)!.Rules.Single().Name);

            rig.Picker.OpenPath = Path.Combine(FixtureRoot, "does-not-exist.bcul");
            Finish(dialog.OpenListAsync());
            Assert.IsTrue(dialog.HasProblem);
            Assert.IsTrue(dialog.HasMessage);
            Assert.AreEqual("Renamed", dialog.Rules.Single().Name, "a file that cannot be read leaves the filters");

            rig.Picker.SavePath = null;
            var message = dialog.Message;
            Finish(dialog.SaveListAsync());
            Assert.AreEqual(message, dialog.Message, "no file was picked");
        }

        // ---- Details ----

        [TestMethod]
        public void The_row_has_the_values_of_the_entry_that_the_details_pane_did_not_show()
        {
            var row = new ApplicationRowViewModel(App("Alpha", isSystemComponent: true, isProtected: true) with
            {
                ProductCode = "{11111111-2222-3333-4444-555555555555}",
                QuietUninstallCommand = "\"C:\\Program Files\\Alpha\\uninstall.exe\" /S",
                CustomNote = "Keep this one"
            });
            var plain = new ApplicationRowViewModel(App("Beta"));

            Assert.AreEqual(Strings.Value_Yes, row.SystemComponent);
            Assert.AreEqual(Strings.Value_Yes, row.Protected);
            Assert.AreEqual("{11111111-2222-3333-4444-555555555555}", row.ProductCode);
            Assert.AreEqual("Keep this one", row.CustomNote);
            StringAssert.EndsWith(row.QuietUninstallCommand, "/S");

            Assert.AreEqual(Strings.Value_No, plain.SystemComponent);
            Assert.AreEqual(Strings.Value_No, plain.Protected);
            Assert.AreEqual(Strings.Value_Empty, plain.ProductCode);
            Assert.AreEqual(Strings.Value_Empty, plain.CustomNote);
            Assert.AreEqual(Strings.Value_Empty, plain.QuietUninstallCommand);

            var text = row.DetailsText();
            StringAssert.Contains(text, string.Format(Strings.Details_CopyLine, Strings.Details_ProductCode, row.ProductCode));
            StringAssert.Contains(text, string.Format(Strings.Details_CopyLine, Strings.Details_CustomNote, "Keep this one"));
            StringAssert.Contains(text, string.Format(Strings.Details_CopyLine, Strings.Details_Integrity, Strings.Integrity_Good));
        }

        [TestMethod]
        public void The_integrity_text_is_that_of_the_windows_forms_window()
        {
            string Integrity(bool valid, bool registered) =>
                new ApplicationRowViewModel(App("A", validUninstaller: valid) with { IsRegistered = registered }).Integrity;

            Assert.AreEqual(Strings.Integrity_Good, Integrity(true, true));
            Assert.AreEqual(Strings.Integrity_Invalid, Integrity(false, true));
            Assert.AreEqual(Strings.Integrity_Unregistered, Integrity(true, false));
            Assert.AreEqual(Strings.Integrity_InvalidUnregistered, Integrity(false, false));
        }

        [TestMethod]
        public void Each_column_has_a_name_and_a_text_for_a_row()
        {
            var row = new ApplicationRowViewModel(App("Alpha") with
            {
                SupportLink = "https://support.example/a", UpdateLink = "https://update.example/a",
                LastUsedEstimate = new DateTime(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc), LastUsedSource = LastUsedSourceKind.UserAssistPath
            });
            var bare = new ApplicationRowViewModel(App("Beta"));

            foreach (ListColumn column in Enum.GetValues(typeof(ListColumn)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(ListColumnNames.Of(column)), column.ToString());
                Assert.AreNotEqual(column.ToString(), ListColumnNames.Of(column) == "Name" ? null : string.Empty);
                Assert.IsFalse(string.IsNullOrWhiteSpace(row.ColumnText(column)), column.ToString());

                // An application with no link has an empty cell in the two link columns, and one with no estimate has an empty cell
                // in the column of the last use: a missing value is never shown as a guess. Each other column has a text.
                if (column is ListColumn.SupportLink or ListColumn.UpdateLink or ListColumn.LastUsed)
                    Assert.AreEqual(string.Empty, bare.ColumnText(column), column.ToString());
            }
            Assert.AreEqual("Alpha", row.ColumnText(ListColumn.Name));
            Assert.AreEqual(row.Integrity, row.ColumnText(ListColumn.Integrity));
        }

        // ---- Web page ----

        [DataTestMethod]
        [DataRow("https://example.com/", true)]
        [DataRow("http://example.com/a?b=c", true)]
        [DataRow("  https://example.com/app  ", true)]
        [DataRow("", false)]
        [DataRow("example.com", false)]
        [DataRow("ftp://example.com/file", false)]
        [DataRow("file:///C:/Windows/System32/calc.exe", false)]
        [DataRow(@"C:\Windows\System32\calc.exe", false)]
        [DataRow(@"\\server\share\tool.exe", false)]
        [DataRow("javascript:alert(1)", false)]
        [DataRow("ms-settings:privacy", false)]
        [DataRow("https://user:secret@example.com/", false)]
        [DataRow("https://example.com/\" & calc.exe", false)]
        [DataRow("https://example.com/a b", false)]
        [DataRow("https://exa\tmple.com/", false)]
        [DataRow("https://", false)]
        public void Only_an_http_or_https_address_is_a_web_address(string url, bool accepted)
        {
            var result = SafeLauncher.CheckUrl(url, out var problem);

            Assert.AreEqual(accepted, result != null, problem);
            Assert.AreEqual(accepted, string.IsNullOrEmpty(problem));
            if (accepted) Assert.IsTrue(result!.StartsWith("http://", StringComparison.Ordinal) || result.StartsWith("https://", StringComparison.Ordinal));
        }

        [TestMethod]
        public void An_address_that_is_too_long_is_refused()
        {
            Assert.IsNull(SafeLauncher.CheckUrl("https://example.com/" + new string('a', SafeLauncher.MaximumUrlLength), out _));
            Assert.ThrowsExactly<IOException>(() => SafeLauncher.BrowserStartInfo("calc.exe"));
        }

        [TestMethod]
        public void The_engine_tools_give_the_shell_the_checked_address_only()
        {
            var started = new List<ProcessStartInfo>();
            var session = new EngineSession();
            var entries = new[]
            {
                new ApplicationUninstallerEntry { DisplayName = "Good", AboutUrl = "https://example.com/good" },
                new ApplicationUninstallerEntry { DisplayName = "Program", AboutUrl = @"C:\Windows\System32\calc.exe" },
                new ApplicationUninstallerEntry { DisplayName = "None" }
            };
            session.SetScan(new[] { "scan-0", "scan-1", "scan-2" }, entries, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            var tools = new EngineApplicationTools(session, new ToolSeams { StartProcess = started.Add });
            // The address comes from the entry of the scan, not from the record of the user interface
            ApplicationInfo Info(int index) => new() { Id = "scan-" + index, Name = entries[index].DisplayName, AboutUrl = "https://changed.example/" };

            Assert.IsTrue(tools.CanOpenWebsite(Info(0)));
            Assert.IsNull(tools.OpenWebsite(Info(0)));
            Assert.AreEqual("https://example.com/good", started.Single().FileName);
            Assert.IsTrue(started.Single().UseShellExecute);
            Assert.AreEqual(string.Empty, started.Single().Arguments);

            Assert.IsFalse(tools.CanOpenWebsite(Info(1)));
            Assert.AreEqual(Strings.Open_WebsiteRefused, tools.OpenWebsite(Info(1)));
            Assert.IsFalse(tools.CanOpenWebsite(Info(2)));
            Assert.AreEqual(Strings.Open_NoWebsite, tools.OpenWebsite(Info(2)));
            Assert.IsFalse(tools.CanOpenWebsite(new ApplicationInfo { Id = "old-scan", AboutUrl = "https://example.com/" }));
            Assert.AreEqual(1, started.Count);
        }

        [TestMethod]
        public void A_start_of_the_browser_that_fails_gives_the_reason()
        {
            var session = new EngineSession();
            session.SetScan(new[] { "scan-0" }, new[] { new ApplicationUninstallerEntry { DisplayName = "Good", AboutUrl = "https://example.com/" } },
                Array.Empty<UninstallTools.Factory.FactoryFailure>());
            var tools = new EngineApplicationTools(session, new ToolSeams
            {
                StartProcess = _ => throw new System.ComponentModel.Win32Exception(1155)
            });

            Assert.IsFalse(string.IsNullOrWhiteSpace(tools.OpenWebsite(new ApplicationInfo { Id = "scan-0", Name = "Good" })));
        }

        [TestMethod]
        public void Open_web_page_uses_the_tools_and_reports_the_result()
        {
            var rig = new Rig(App("Alpha") with { AboutUrl = "https://example.com/alpha" }, App("Beta"),
                App("Gamma") with { AboutUrl = "file:///C:/tool.exe" });
            var viewModel = rig.ViewModel;
            Assert.IsFalse(viewModel.OpenWebsiteCommand.CanExecute(null), "no application is selected");

            viewModel.SelectedEntry = rig.Row("Beta");
            Assert.IsFalse(viewModel.CanOpenWebsite);
            viewModel.SelectedEntry = rig.Row("Gamma");
            Assert.IsFalse(viewModel.CanOpenWebsite, "an address that is no web address");

            viewModel.SelectedEntry = rig.Row("Alpha");
            Assert.IsTrue(viewModel.CanOpenWebsite);
            Assert.IsTrue(viewModel.OpenWebsiteCommand.CanExecute(null));
            viewModel.OpenWebsiteCommand.Execute(null);

            Assert.AreEqual("Alpha", rig.Tools.OpenedWebsites.Single().Name);
            Assert.AreEqual(string.Format(Strings.Open_WebsiteDone, "Alpha"), viewModel.StatusText);

            rig.Tools.OpenProblem = "no browser";
            viewModel.OpenWebsiteCommand.Execute(null);
            Assert.AreEqual(string.Format(Strings.Open_Failed, "Alpha", "no browser"), viewModel.StatusText);
        }

        // ---- Columns ----

        [TestMethod]
        public void The_default_columns_are_the_six_columns_of_the_list()
        {
            var shown = ListColumns.Defaults.Where(x => x.IsVisible).Select(x => x.Column).ToArray();

            CollectionAssert.AreEqual(
                new[] { ListColumn.Name, ListColumn.Publisher, ListColumn.Certificate, ListColumn.Version, ListColumn.Installed, ListColumn.Size },
                shown);
            Assert.AreEqual(Enum.GetValues(typeof(ListColumn)).Length, ListColumns.Defaults.Count);
            Assert.AreEqual(160, ListColumns.DefaultWidth(ListColumn.Publisher));
            Assert.AreEqual(112, ListColumns.DefaultWidth(ListColumn.Certificate));
            Assert.AreEqual(96, ListColumns.DefaultWidth(ListColumn.Version));
            Assert.AreEqual(96, ListColumns.DefaultWidth(ListColumn.Installed));
            Assert.AreEqual(72, ListColumns.DefaultWidth(ListColumn.Size));
            Assert.IsTrue(ListColumns.Defaults.All(x => x.Width % 4 == 0), "each width is on the grid of 4");
            Assert.IsNull(ListColumns.ToSettings(ListColumns.Defaults), "the default columns are not written");
            Assert.IsNull(new AppSettings().Columns);
        }

        [TestMethod]
        public void A_choice_of_columns_is_made_complete_and_valid()
        {
            var columns = ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Size, true, 10),
                new ColumnState(ListColumn.Name, false, 300),
                new ColumnState(ListColumn.Size, true, 200),
                new ColumnState(ListColumn.Integrity, true, 5000),
                new ColumnState(ListColumn.Version, true, 101),
                new ColumnState((ListColumn)999, true, 100)
            });

            Assert.AreEqual(ListColumns.Defaults.Count, columns.Count);
            Assert.AreEqual(columns.Count, columns.Select(x => x.Column).Distinct().Count());
            CollectionAssert.AreEqual(new[] { ListColumn.Size, ListColumn.Name, ListColumn.Integrity, ListColumn.Version },
                columns.Take(4).Select(x => x.Column).ToArray());
            Assert.AreEqual(ListColumns.MinimumWidth, columns[0].Width, "a width below the range");
            Assert.IsTrue(columns[1].IsVisible, "the name always shows");
            Assert.AreEqual(0, columns[1].Width, "the name has no width of its own");
            Assert.AreEqual(ListColumns.MaximumWidth, columns[2].Width);
            Assert.AreEqual(100, columns[3].Width, "a width goes to the step of 4");
            Assert.IsTrue(columns.Skip(4).All(x => !x.IsVisible), "a column that was not named does not show");
        }

        [TestMethod]
        public void The_settings_keep_the_shown_columns_in_their_order_with_their_widths()
        {
            var columns = ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Name, true, 0),
                new ColumnState(ListColumn.Size, true, 80),
                new ColumnState(ListColumn.ProductCode, true, 296),
                new ColumnState(ListColumn.Publisher, false, 160)
            });

            var settings = ListColumns.ToSettings(columns)!;

            CollectionAssert.AreEqual(
                new[] { new ColumnSetting(ListColumn.Name, 0), new ColumnSetting(ListColumn.Size, 80), new ColumnSetting(ListColumn.ProductCode, 296) },
                settings.Shown.ToArray());
            var again = ListColumns.FromSettings(settings);
            CollectionAssert.AreEqual(columns.Where(x => x.IsVisible).ToArray(), again.Where(x => x.IsVisible).ToArray());
            Assert.AreEqual(settings, ListColumns.ToSettings(again));

            // A value with nothing usable gives the default columns
            Assert.AreSame(ListColumns.Defaults, ListColumns.FromSettings(null));
            Assert.AreSame(ListColumns.Defaults, ListColumns.FromSettings(new ColumnSettings()));
            Assert.AreSame(ListColumns.Defaults,
                ListColumns.FromSettings(new ColumnSettings { Shown = new[] { new ColumnSetting((ListColumn)77, 100) } }));
        }

        [TestMethod]
        public void The_settings_file_keeps_the_columns_and_the_list_options()
        {
            var path = Path.Combine(FixtureRoot, "settings", JsonSettingsStore.FileName);
            var settings = new AppSettings
            {
                Only = ListCondition.WebBrowsers,
                Columns = new ColumnSettings
                {
                    Shown = new[] { new ColumnSetting(ListColumn.Name, 0), new ColumnSetting(ListColumn.Integrity, 144), new ColumnSetting(ListColumn.Size, 72) }
                },
                DoubleClick = ListDoubleClickAction.Uninstall,
                ShowCheckBoxes = false,
                ShowToolbar = false,
                ShowSettingsPane = false,
                ShowStatusBar = false
            };

            Assert.IsTrue(new JsonSettingsStore(path).Save(settings));
            var loaded = new JsonSettingsStore(path).Load();

            Assert.AreEqual(settings, loaded);
            var text = File.ReadAllText(path);
            StringAssert.Contains(text, "\"Integrity\"");
            StringAssert.Contains(text, "\"WebBrowsers\"");
        }

        [TestMethod]
        public void A_settings_file_with_values_out_of_range_gets_the_defaults_for_them()
        {
            var dirty = new AppSettings
            {
                Only = (ListCondition)42,
                DoubleClick = (ListDoubleClickAction)42,
                Columns = new ColumnSettings
                {
                    Shown = new[]
                    {
                        new ColumnSetting(ListColumn.Publisher, 100000), new ColumnSetting(ListColumn.Publisher, 50),
                        new ColumnSetting((ListColumn)55, 100)
                    }
                }
            }.Sanitized();

            Assert.AreEqual(ListCondition.None, dirty.Only);
            Assert.AreEqual(ListDoubleClickAction.ShowDetails, dirty.DoubleClick);
            CollectionAssert.AreEqual(
                new[] { new ColumnSetting(ListColumn.Publisher, ListColumns.MaximumWidth), new ColumnSetting(ListColumn.Name, 0) },
                dirty.Columns!.Shown.ToArray());

            var defaults = new AppSettings();
            Assert.IsTrue(defaults.ShowCheckBoxes && defaults.ShowToolbar && defaults.ShowSettingsPane && defaults.ShowStatusBar);
            Assert.AreEqual(ListDoubleClickAction.ShowDetails, defaults.DoubleClick);
            Assert.AreEqual(defaults, defaults.Sanitized());
        }

        [DataTestMethod]
        [DataRow(400d)]
        [DataRow(432d)]
        [DataRow(607d)]
        [DataRow(608d)]
        [DataRow(703d)]
        [DataRow(704d)]
        [DataRow(799d)]
        [DataRow(800d)]
        [DataRow(832d)]
        [DataRow(2832d)]
        [DataRow(0d)]
        [DataRow(double.NaN)]
        public void The_default_columns_follow_the_width_rules_of_the_design(double width)
        {
            var rules = ListColumnRules.ForWidth(width);

            var layout = ListColumnRules.Layout(width, ListColumns.Defaults, true);

            CollectionAssert.AreEqual(
                new[] { "Check", "Name", "Publisher", "Certificate", "Version", "Installed", "Size", "Fill" },
                layout.Tracks.Select(x => x.Key).ToArray());
            Assert.AreEqual(rules.ShowPublisher, layout.Shows("Publisher"));
            Assert.AreEqual(rules.ShowVersion, layout.Shows("Version"));
            Assert.AreEqual(rules.ShowInstalled, layout.Shows("Installed"));
            Assert.IsTrue(layout.Shows("Check") && layout.Shows("Name") && layout.Shows("Certificate") && layout.Shows("Size"));
            Assert.AreEqual(32, layout.Tracks[0].Width.Value);
            Assert.IsTrue(layout.Tracks[1].Width.IsStar);
            Assert.AreEqual(160, layout.Tracks[1].MinWidth);
            Assert.AreEqual(560, layout.Tracks[1].MaxWidth);
            Assert.AreEqual(rules.ShowPublisher ? 160 : 0, layout.Tracks[2].Width.Value);
            Assert.AreEqual(112, layout.Tracks[3].Width.Value);
            Assert.AreEqual(72, layout.Tracks[6].Width.Value);
            Assert.IsTrue(layout.Tracks[7].Width.IsStar);
        }

        [TestMethod]
        public void The_columns_of_the_user_show_in_their_order_while_the_name_keeps_its_width()
        {
            var columns = ListColumns.Normalize(new[]
            {
                new ColumnState(ListColumn.Size, true, 72),
                new ColumnState(ListColumn.Name, true, 0),
                new ColumnState(ListColumn.Integrity, true, 144),
                new ColumnState(ListColumn.ProductCode, true, 296),
                new ColumnState(ListColumn.Startup, true, 96)
            });
            // Fixed parts: 48 + 32 (check boxes) + 184 (name) + 72 (size) = 336
            var wide = ListColumnRules.Layout(336 + 144 + 296 + 96, columns, true);
            CollectionAssert.AreEqual(new[] { "Check", "Size", "Name", "Integrity", "ProductCode", "Startup", "Fill" },
                wide.Tracks.Select(x => x.Key).ToArray());
            Assert.IsTrue(wide.Tracks.All(x => x.IsVisible));

            var narrower = ListColumnRules.Layout(336 + 144 + 296 + 95, columns, true);
            Assert.IsTrue(narrower.Shows("Integrity") && narrower.Shows("ProductCode"));
            Assert.IsFalse(narrower.Shows("Startup"), "the last column goes first");
            Assert.AreEqual(0, narrower.Tracks[5].Width.Value);

            // The first column that does not fit hides every column after it, so the order of the user decides
            var narrow = ListColumnRules.Layout(336 + 144 + 200, columns, true);
            Assert.IsTrue(narrow.Shows("Integrity"));
            Assert.IsFalse(narrow.Shows("ProductCode"));
            Assert.IsFalse(narrow.Shows("Startup"), "a column after one that does not fit does not show");
            Assert.IsTrue(narrow.Shows("Size") && narrow.Shows("Name"));

            // Without check boxes their column has no width and its room goes to the other columns
            var noChecks = ListColumnRules.Layout(336 + 144 + 296 + 95 - 32, columns, false);
            Assert.IsFalse(noChecks.Shows("Check"));
            Assert.AreEqual(0, noChecks.Tracks[0].Width.Value);
            Assert.IsTrue(noChecks.Shows("ProductCode") && !noChecks.Shows("Startup"));

            Assert.AreEqual(wide, ListColumnRules.Layout(336 + 144 + 296 + 96, columns, true), "the same input gives an equal layout");
            Assert.AreNotEqual(wide, narrower);
        }

        [TestMethod]
        public void The_columns_dialog_chooses_moves_and_sizes_columns()
        {
            var rig = new Rig(App("Alpha"));
            var viewModel = rig.ViewModel;
            var raised = new List<string?>();
            viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            viewModel.OpenColumnsCommand.Execute(null);

            var dialog = (ColumnChooserViewModel)viewModel.ActiveDialog!;
            Assert.IsFalse(viewModel.IsMainEnabled);
            Assert.AreEqual(ListColumns.Defaults.Count, dialog.Items.Count);
            var name = dialog.Items[0];
            Assert.AreEqual(ListColumn.Name, name.Column);
            Assert.IsFalse(name.CanHide);
            Assert.IsFalse(name.HasWidth);
            Assert.IsFalse(name.CanMoveUp);
            Assert.IsTrue(name.CanMoveDown);
            Assert.IsFalse(dialog.Items.Last().CanMoveDown);
            name.IsVisible = false;
            Assert.IsTrue(name.IsVisible, "the name cannot be hidden");

            var integrity = dialog.Items.Single(x => x.Column == ListColumn.Integrity);
            Assert.IsFalse(integrity.IsVisible);
            Assert.AreEqual(string.Format(Strings.Columns_ShowName, Strings.Details_Integrity), integrity.ShowName);
            Assert.AreEqual(string.Format(Strings.Columns_MoveUpName, Strings.Details_Integrity), integrity.MoveUpName);
            Assert.AreEqual(string.Format(Strings.Columns_WidthName, Strings.Details_Integrity), integrity.WidthName);
            integrity.IsVisible = true;
            integrity.WidthText = "200";
            var moves = new List<(ListColumn Column, int Direction)>();
            dialog.Moved += (item, direction) => moves.Add((item.Column, direction));
            while (dialog.Items.IndexOf(integrity) > 1)
                integrity.MoveUpCommand.Execute(null);
            Assert.AreEqual(1, dialog.Items.IndexOf(integrity));
            Assert.IsTrue(moves.Count > 0 && moves.All(x => x.Column == ListColumn.Integrity && x.Direction == -1));
            dialog.Items.Single(x => x.Column == ListColumn.Publisher).IsVisible = false;

            Assert.IsTrue(dialog.ApplyCommand.CanExecute(null));
            dialog.ApplyCommand.Execute(null);

            Assert.IsNull(viewModel.ActiveDialog);
            CollectionAssert.Contains(raised, nameof(MainWindowViewModel.ColumnStates));
            var shown = viewModel.ColumnStates.Where(x => x.IsVisible).ToArray();
            CollectionAssert.AreEqual(
                new[] { ListColumn.Name, ListColumn.Integrity, ListColumn.Certificate, ListColumn.Version, ListColumn.Installed, ListColumn.Size },
                shown.Select(x => x.Column).ToArray());
            Assert.AreEqual(200, shown[1].Width);
            CollectionAssert.AreEqual(shown.Select(x => new ColumnSetting(x.Column, x.Width)).ToArray(), rig.Saved.Columns!.Shown.ToArray());

            // A new window reads the columns from the settings
            var again = new Rig(rig.Saved, App("Alpha"));
            CollectionAssert.AreEqual(shown, again.ViewModel.ColumnStates.Where(x => x.IsVisible).ToArray());
        }

        [TestMethod]
        public void The_columns_dialog_refuses_a_width_that_is_not_valid_and_resets_to_the_default()
        {
            var rig = new Rig(App("Alpha"));
            rig.ViewModel.OpenColumnsCommand.Execute(null);
            var dialog = (ColumnChooserViewModel)rig.ViewModel.ActiveDialog!;
            var size = dialog.Items.Single(x => x.Column == ListColumn.Size);
            Assert.AreEqual(string.Format(Strings.Columns_WidthHint, ListColumns.MinimumWidth, ListColumns.MaximumWidth), dialog.WidthHint);

            foreach (var bad in new[] { "", "wide", "12", "5000", "-80", "1e2" })
            {
                size.WidthText = bad;
                Assert.IsFalse(size.IsWidthValid, bad);
                Assert.IsFalse(dialog.IsValid);
                Assert.IsFalse(dialog.ApplyCommand.CanExecute(null), bad);
            }
            Assert.AreEqual(string.Format(Strings.Columns_WidthInvalid, ListColumns.MinimumWidth, ListColumns.MaximumWidth), dialog.WidthHint);
            dialog.ApplyCommand.Execute(null);
            Assert.IsNotNull(rig.ViewModel.ActiveDialog, "the dialog stays open");

            size.WidthText = "90";
            Assert.IsTrue(dialog.ApplyCommand.CanExecute(null));
            Assert.AreEqual(92, dialog.Result().Single(x => x.Column == ListColumn.Size).Width, "the width goes to the step of 4");

            dialog.Items.Single(x => x.Column == ListColumn.Kind).IsVisible = true;
            size.MoveUpCommand.Execute(null);
            dialog.ResetCommand.Execute(null);
            CollectionAssert.AreEqual(ListColumns.Defaults.ToArray(), dialog.Result().ToArray());
            Assert.IsFalse(dialog.Items[0].CanMoveUp);
            Assert.AreEqual(ListColumn.Name, dialog.Items[0].Column);

            // Cancel changes nothing, also after a reset
            size.IsVisible = false;
            dialog.CancelCommand.Execute(null);
            Assert.IsNull(rig.ViewModel.ActiveDialog);
            CollectionAssert.AreEqual(ListColumns.Defaults.ToArray(), rig.ViewModel.ColumnStates.ToArray());
            Assert.IsNull(rig.Saved.Columns);
        }

        // ---- Slow filters and large files ----

        private static readonly string LongRun = new string('a', 5000) + "!";

        private static FilterListModel RegexFilter(string name, string pattern, string property = nameof(ApplicationUninstallerEntry.DisplayName))
        {
            return new FilterListModel
            {
                Rules = new[]
                {
                    new FilterRuleModel
                    {
                        Name = name,
                        Conditions = new[] { new FilterConditionModel { Text = pattern, Comparison = FilterComparison.Regex, Property = property } }
                    }
                }
            };
        }

        [TestMethod]
        public void A_nested_quantifier_ends_fast_and_gives_the_right_result()
        {
            var service = new UninstallListFilterService();
            var applications = new[] { App("aaaa"), App(LongRun), App("Other") };
            var watch = Stopwatch.StartNew();

            // In all properties and in the name: the pattern runs without backtracking, so no test reaches the time limit
            var all = service.Match(RegexFilter("Nested", "^(a+)+$", string.Empty), applications);
            var name = service.Match(RegexFilter("Nested", "^(a+)+$"), applications);
            watch.Stop();

            CollectionAssert.AreEqual(new[] { "aaaa" }, all.Ids.ToArray());
            CollectionAssert.AreEqual(new[] { "aaaa" }, name.Ids.ToArray());
            Assert.AreEqual(0, all.TimedOutRules.Count + name.TimedOutRules.Count);
            Assert.IsTrue(watch.Elapsed < TimeSpan.FromSeconds(5), watch.Elapsed.ToString());
        }

        [TestMethod]
        public void A_pattern_that_needs_backtracking_has_a_time_limit_and_its_filter_is_named()
        {
            var service = new UninstallListFilterService();
            // The lookahead makes the engine use backtracking, and the nested quantifier then needs a time that
            // doubles with each character
            var applications = new[] { App("aaaa"), App(LongRun), App(LongRun + "!"), App(LongRun + "!!"), App("aa") };
            var watch = Stopwatch.StartNew();

            var result = service.Match(RegexFilter("Slow rule", "^(?=a)(a+)+$"), applications);
            watch.Stop();

            // The values before the limit give their result. After two tests that took too long the condition is not tested again.
            CollectionAssert.AreEqual(new[] { "aaaa" }, result.Ids.ToArray());
            CollectionAssert.AreEqual(new[] { "Slow rule" }, result.TimedOutRules.ToArray());
            var limit = UninstallTools.Lists.FilterCondition.RegexMatchTimeout.TotalSeconds * UninstallListFilterService.MaximumTimeoutsPerCondition;
            Assert.IsTrue(watch.Elapsed.TotalSeconds < limit + 5, watch.Elapsed.ToString());
        }

        [TestMethod]
        public void A_canceled_test_of_the_filters_stops()
        {
            var service = new UninstallListFilterService();
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            Assert.ThrowsExactly<OperationCanceledException>(() => service.Match(Filter("Alpha"), Mixed(), cancellation.Token));
        }

        /// <summary>A filter service whose test waits until the test code lets it end.</summary>
        private sealed class GatedFilterService : IListFilterService
        {
            public ManualResetEventSlim Gate { get; } = new(false);
            public List<string> Started { get; } = new();
            public List<string> Canceled { get; } = new();
            public int MatchThread { get; private set; }

            public IReadOnlyList<FilterProperty> Properties { get; } = new[] { new FilterProperty(string.Empty, "All", null) };

            public FilterListModel? Load(string path, out string problem)
            {
                problem = "not used";
                return null;
            }

            public string? Save(string path, FilterListModel list) => "not used";

            public FilterMatchResult Match(FilterListModel list, IReadOnlyList<ApplicationInfo> applications, CancellationToken cancellation = default)
            {
                var name = list.Rules[0].Name;
                lock (Started) Started.Add(name);
                MatchThread = Environment.CurrentManagedThreadId;
                try
                {
                    Gate.Wait(cancellation);
                }
                catch (OperationCanceledException)
                {
                    lock (Canceled) Canceled.Add(name);
                    throw;
                }
                // The name of the filter is the name of the one application that it shows
                return new FilterMatchResult(new HashSet<string>(applications.Where(x => x.Name == name).Select(x => x.Id)), Array.Empty<string>());
            }
        }

        [TestMethod]
        public void The_test_of_a_filter_does_not_block_the_caller_and_a_newer_filter_stops_the_older_test()
        {
            var service = new GatedFilterService();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[] { App("Alpha"), App("Beta"), App("Gamma") }),
                new FakeUninstallService(), new InMemorySettingsStore(), new FakeApplicationTools(), listFilters: service, filePicker: new FakeFilePicker());
            viewModel.ReloadAsync().GetAwaiter().GetResult();

            // The call returns while the test of the filter still runs on another thread
            var first = viewModel.SetAdvancedFilterAsync(RegexFilter("Alpha", "a"), "first");
            Assert.IsFalse(first.IsCompleted);
            Assert.IsTrue(viewModel.IsFilterRunning);
            Assert.AreEqual(Strings.Filter_Testing, viewModel.StatusText);
            Assert.IsFalse(viewModel.IsAdvancedFilterActive, "the list keeps its content until the result is there");
            CollectionAssert.AreEqual(new[] { "Alpha", "Beta", "Gamma" }, viewModel.Names());
            Assert.IsTrue(SpinWait.SpinUntil(() => { lock (service.Started) return service.Started.Count == 1; }, TimeSpan.FromSeconds(30)));
            Assert.AreNotEqual(Environment.CurrentManagedThreadId, service.MatchThread);

            // A newer filter stops the test of the older filter
            var second = viewModel.SetAdvancedFilterAsync(RegexFilter("Beta", "b"), "second");
            Finish(first);
            CollectionAssert.AreEqual(new[] { "Alpha" }, service.Canceled);
            Assert.IsFalse(second.IsCompleted);
            Assert.IsFalse(viewModel.IsAdvancedFilterActive);

            service.Gate.Set();
            Finish(second);

            Assert.IsFalse(viewModel.IsFilterRunning);
            Assert.IsTrue(viewModel.IsAdvancedFilterActive);
            Assert.AreEqual("Beta", viewModel.AdvancedFilter!.Rules.Single().Name);
            CollectionAssert.AreEqual(new[] { "Beta" }, viewModel.Names());
            Assert.AreEqual("second", viewModel.StatusText);
            Assert.AreSame(second, viewModel.FilterTask);
        }

        [TestMethod]
        public void A_filter_that_is_taken_off_stops_its_test()
        {
            var service = new GatedFilterService();
            var viewModel = new MainWindowViewModel(new FakeApplicationSource(new[] { App("Alpha"), App("Beta") }),
                new FakeUninstallService(), new InMemorySettingsStore(), new FakeApplicationTools(), listFilters: service, filePicker: new FakeFilePicker());
            viewModel.ReloadAsync().GetAwaiter().GetResult();
            var run = viewModel.SetAdvancedFilterAsync(RegexFilter("Alpha", "a"));

            Finish(viewModel.SetAdvancedFilterAsync(null, "off"));
            Finish(run);

            Assert.IsFalse(viewModel.IsFilterRunning);
            Assert.IsFalse(viewModel.IsAdvancedFilterActive);
            Assert.AreEqual("off", viewModel.StatusText);
            CollectionAssert.AreEqual(new[] { "Alpha", "Beta" }, viewModel.Names());
        }

        [TestMethod]
        public void A_filter_that_took_too_long_is_named_in_the_status_the_bar_and_the_dialog()
        {
            var rig = new Rig(App("aaaa"), App(LongRun), App("Other"));
            var viewModel = rig.ViewModel;

            Finish(viewModel.SetAdvancedFilterAsync(RegexFilter("Slow rule", "^(?=a)(a+)+$"), "applied"));

            var text = string.Format(Strings.Filter_TimedOut, "Slow rule");
            CollectionAssert.AreEqual(new[] { "aaaa" }, viewModel.Names());
            CollectionAssert.AreEqual(new[] { "Slow rule" }, viewModel.AdvancedFilterTimedOut.ToArray());
            Assert.IsTrue(viewModel.HasAdvancedFilterProblem);
            Assert.AreEqual(text, viewModel.StatusText);
            StringAssert.Contains(viewModel.AdvancedFilterText, text);

            viewModel.OpenAdvancedFilterCommand.Execute(null);
            var dialog = (AdvancedFilterViewModel)viewModel.ActiveDialog!;
            Assert.AreEqual(text, dialog.Message);
            Assert.IsTrue(dialog.HasProblem);
            dialog.CancelCommand.Execute(null);

            // A filter with no slow pattern has no such text
            Finish(viewModel.SetAdvancedFilterAsync(Filter("Other"), "applied"));
            Assert.IsFalse(viewModel.HasAdvancedFilterProblem);
            Assert.AreEqual("applied", viewModel.StatusText);
            Assert.AreEqual(string.Format(Strings.Filter_ActiveText, 1), viewModel.AdvancedFilterText);
        }

        [TestMethod]
        public void A_list_file_above_the_size_limit_is_not_read()
        {
            var rig = new Rig(Mixed());
            var path = Path.Combine(FixtureRoot, "large.bcul");
            Assert.IsNull(rig.Filters.Save(path, Filter("Alpha")));
            var valid = File.ReadAllText(path);
            // A valid list with a comment that makes the file larger than the limit
            File.WriteAllText(path, valid + "<!--" + new string('x', (int)UninstallListFilterService.MaximumFileLength) + "-->");

            Assert.IsNull(rig.Filters.Load(path, out var problem));
            var expected = string.Format(Strings.Filter_FileTooLarge, UninstallListFilterService.MaximumFileLength / 1024);
            Assert.AreEqual(expected, problem);

            rig.Picker.OpenPath = path;
            Finish(rig.ViewModel.OpenUninstallListAsync());
            Assert.IsFalse(rig.ViewModel.IsAdvancedFilterActive);
            Assert.AreEqual(string.Format(Strings.Filter_OpenFailed, expected), rig.ViewModel.StatusText);

            // The same list below the limit is read
            File.WriteAllText(path, valid + "<!--" + new string('x', 1000) + "-->");
            Assert.IsNotNull(rig.Filters.Load(path, out _));
        }

        // ---- A failure while the status bar does not show ----

        [TestMethod]
        public void A_failure_shows_as_a_message_while_the_status_bar_does_not_show()
        {
            var rig = new Rig(Mixed());
            var viewModel = rig.ViewModel;
            rig.Picker.OpenPath = Path.Combine(FixtureRoot, "missing.bcul");

            // With the status bar the text is there, so there is no message
            Finish(viewModel.OpenUninstallListAsync());
            StringAssert.StartsWith(viewModel.StatusText, Strings.Filter_OpenFailed.Replace("{0}", string.Empty));
            Assert.IsFalse(viewModel.HasNotice);
            Assert.AreEqual(string.Empty, viewModel.NoticeText);
            Assert.IsFalse(viewModel.DismissNoticeCommand.CanExecute(null));

            // The failure that is in the status text shows when the status bar goes away
            Assert.AreEqual(viewModel.StatusText, viewModel.AnnouncedStatus);
            viewModel.ShowStatusBar = false;
            Assert.IsTrue(viewModel.HasNotice);
            Assert.AreEqual(viewModel.StatusText, viewModel.NoticeText);
            // Two live regions with the same text are two announcements: only the message has the text
            Assert.AreEqual(string.Empty, viewModel.AnnouncedStatus);

            viewModel.DismissNoticeCommand.Execute(null);
            Assert.IsFalse(viewModel.HasNotice);
            Assert.AreEqual(string.Empty, viewModel.NoticeText);
            Assert.AreEqual(viewModel.StatusText, viewModel.AnnouncedStatus);

            // A new failure shows again
            var changes = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
            Finish(viewModel.OpenUninstallListAsync());
            Assert.IsTrue(viewModel.HasNotice);
            CollectionAssert.Contains(changes, nameof(MainWindowViewModel.AnnouncedStatus));
            CollectionAssert.Contains(changes, nameof(MainWindowViewModel.HasNotice));
            CollectionAssert.Contains(changes, nameof(MainWindowViewModel.NoticeText));

            // A status text that is not a failure takes the message away
            Finish(viewModel.SetAdvancedFilterAsync(Filter("Alpha"), "applied"));
            Assert.AreEqual("applied", viewModel.StatusText);
            Assert.IsFalse(viewModel.HasNotice);
        }

        [TestMethod]
        public void Each_kind_of_failure_shows_as_a_message_while_the_status_bar_does_not_show()
        {
            var rig = new Rig(new AppSettings { ShowStatusBar = false }, App("Alpha") with { AboutUrl = "https://example.com/" });
            var viewModel = rig.ViewModel;
            Assert.IsFalse(viewModel.HasNotice, "the first scan has no failure");

            // A web page that the tools refuse
            viewModel.SelectedEntry = viewModel.Entries.OfType<ApplicationRowViewModel>().First();
            rig.Tools.OpenProblem = "refused";
            viewModel.OpenWebsiteCommand.Execute(null);
            Assert.IsTrue(viewModel.HasNotice);
            Assert.AreEqual(string.Format(Strings.Open_Failed, "Alpha", "refused"), viewModel.NoticeText);

            // The same command with no problem is not a failure
            rig.Tools.OpenProblem = null;
            viewModel.OpenWebsiteCommand.Execute(null);
            Assert.IsFalse(viewModel.HasNotice);

            // A scan with a source that failed
            var failed = new MainWindowViewModel(new FakeApplicationSource(new[] { App("Alpha") }, new[] { "Steam" }),
                new FakeUninstallService(), new InMemorySettingsStore(new AppSettings { ShowStatusBar = false }), new FakeApplicationTools());
            failed.ReloadAsync().GetAwaiter().GetResult();
            Assert.IsTrue(failed.HasNotice);
            Assert.AreEqual(string.Format(Strings.Status_SourcesFailed, "Steam"), failed.NoticeText);
        }

        // ---- Double click ----

        [TestMethod]
        public void A_double_click_shows_the_details_by_default()
        {
            var rig = new Rig(App("Alpha"), App("Beta"), App("Gamma"));
            var viewModel = rig.ViewModel;
            var requests = 0;
            viewModel.DetailsRequested += () => requests++;
            Assert.AreEqual(ListDoubleClickAction.ShowDetails, viewModel.SelectedDoubleClick.Value);
            CollectionAssert.AreEqual(
                new[] { Strings.DoubleClick_ShowDetails, Strings.DoubleClick_Uninstall, Strings.DoubleClick_DoNothing },
                viewModel.DoubleClickOptions.Select(x => x.Label).ToArray());
            rig.Row("Alpha").IsChecked = true;
            rig.Row("Gamma").IsChecked = true;

            viewModel.ActivateRow(rig.Row("Beta"));

            Assert.AreEqual(1, requests);
            Assert.AreSame(rig.Row("Beta"), viewModel.Current);
            // The details are not a change of the marks: the marks of the user stay
            CollectionAssert.AreEqual(new[] { "Alpha", "Gamma" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());
            Assert.IsFalse(viewModel.Flow.IsOpen);
        }

        [TestMethod]
        public void A_double_click_on_a_checked_row_keeps_the_other_checks()
        {
            var rig = new Rig(App("Alpha"), App("Beta"));
            rig.Row("Alpha").IsChecked = true;
            rig.Row("Beta").IsChecked = true;

            rig.ViewModel.ActivateRow(rig.Row("Beta"));

            Assert.AreEqual(2, rig.ViewModel.CheckedCount);
        }

        [TestMethod]
        public void A_double_click_can_open_the_confirmation_of_an_uninstall_and_starts_nothing()
        {
            var rig = new Rig(App("Alpha"), App("Beta"));
            var viewModel = rig.ViewModel;
            viewModel.SelectedDoubleClick = viewModel.DoubleClickOptions.Single(x => x.Value == ListDoubleClickAction.Uninstall);
            Assert.AreEqual(ListDoubleClickAction.Uninstall, rig.Saved.DoubleClick);
            var requests = 0;
            viewModel.DetailsRequested += () => requests++;

            viewModel.ActivateRow(rig.Row("Beta"));

            Assert.IsTrue(viewModel.Flow.IsOpen);
            Assert.IsTrue(viewModel.Flow.IsConfirm, "the user must confirm before anything is uninstalled");
            CollectionAssert.AreEqual(new[] { "Beta" }, viewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
            Assert.AreEqual(0, rig.Uninstall.Runs.Count, "nothing was uninstalled");
            Assert.AreEqual(0, requests);

            // A second double click while the confirmation is open does nothing
            viewModel.ActivateRow(rig.Row("Alpha"));
            Assert.IsFalse(rig.Row("Alpha").IsChecked);
        }

        [TestMethod]
        public void A_double_click_for_an_uninstall_on_a_row_with_no_mark_makes_it_the_only_marked_row()
        {
            var rig = new Rig(App("Alpha"), App("Beta"), App("Gamma"));
            var viewModel = rig.ViewModel;
            viewModel.SelectedDoubleClick = viewModel.DoubleClickOptions.Single(x => x.Value == ListDoubleClickAction.Uninstall);
            rig.Row("Alpha").IsChecked = true;
            rig.Row("Gamma").IsChecked = true;
            var replaced = 0;
            viewModel.ChecksReplaced += () => replaced++;

            viewModel.ActivateRow(rig.Row("Beta"));

            // The confirmation is for the row of the double click, not for the rows that were marked before
            Assert.IsTrue(viewModel.Flow.IsConfirm);
            CollectionAssert.AreEqual(new[] { "Beta" }, viewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
            CollectionAssert.AreEqual(new[] { "Beta" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());
            Assert.AreEqual(1, replaced);
            Assert.AreEqual(0, rig.Uninstall.Runs.Count, "nothing was uninstalled");
        }

        [TestMethod]
        public void A_double_click_for_an_uninstall_on_a_marked_row_keeps_the_other_marks()
        {
            var rig = new Rig(App("Alpha"), App("Beta"));
            var viewModel = rig.ViewModel;
            viewModel.SelectedDoubleClick = viewModel.DoubleClickOptions.Single(x => x.Value == ListDoubleClickAction.Uninstall);
            rig.Row("Alpha").IsChecked = true;
            rig.Row("Beta").IsChecked = true;

            viewModel.ActivateRow(rig.Row("Beta"));

            Assert.IsTrue(viewModel.Flow.IsConfirm);
            CollectionAssert.AreEquivalent(new[] { "Alpha", "Beta" }, viewModel.Flow.PlanRows.Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void A_double_click_can_do_nothing_and_keeps_the_marks()
        {
            var rig = new Rig(App("Alpha"), App("Beta"));
            var viewModel = rig.ViewModel;
            viewModel.SelectedDoubleClick = viewModel.DoubleClickOptions.Single(x => x.Value == ListDoubleClickAction.DoNothing);
            var requests = 0;
            viewModel.DetailsRequested += () => requests++;
            rig.Row("Alpha").IsChecked = true;

            viewModel.ActivateRow(rig.Row("Beta"));
            viewModel.ActivateRow(null);

            Assert.AreEqual(0, requests);
            Assert.IsFalse(viewModel.Flow.IsOpen);
            Assert.AreSame(rig.Row("Beta"), viewModel.Current);
            CollectionAssert.AreEqual(new[] { "Alpha" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());

            var again = new Rig(rig.Saved, App("Alpha"));
            Assert.AreEqual(ListDoubleClickAction.DoNothing, again.ViewModel.SelectedDoubleClick.Value);
        }

        // ---- Check boxes ----

        [TestMethod]
        public void Without_check_boxes_the_selected_rows_are_the_marked_applications()
        {
            var rig = new Rig(App("Alpha"), App("Beta"), App("Gamma"));
            var viewModel = rig.ViewModel;
            Assert.IsTrue(viewModel.ShowCheckBoxes);
            viewModel.SetSelectedRows(new[] { rig.Row("Alpha") });
            Assert.AreEqual(0, viewModel.CheckedCount, "with check boxes the selection marks nothing");

            viewModel.ShowCheckBoxes = false;
            Assert.IsFalse(rig.Saved.ShowCheckBoxes);
            viewModel.SetSelectedRows(new[] { rig.Row("Alpha"), rig.Row("Gamma") });

            CollectionAssert.AreEqual(new[] { "Alpha", "Gamma" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());
            Assert.IsTrue(viewModel.UninstallCommand.CanExecute(null));
            Assert.AreEqual(string.Format(Strings.Details_UninstallCount, 2), viewModel.UninstallButtonText);

            viewModel.SetSelectedRows(new[] { rig.Row("Beta") });
            CollectionAssert.AreEqual(new[] { "Beta" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());

            viewModel.SetSelectedRows(Array.Empty<ApplicationRowViewModel>());
            Assert.AreEqual(0, viewModel.CheckedCount);
            Assert.IsFalse(viewModel.UninstallCommand.CanExecute(null));
        }

        [TestMethod]
        public void Without_check_boxes_the_commands_of_the_selection_tell_the_window_to_select_the_rows()
        {
            var rig = new Rig(new AppSettings { ShowCheckBoxes = false }, App("Alpha"), App("Beta"), App("Hidden", isSystemComponent: true));
            var viewModel = rig.ViewModel;
            Assert.IsFalse(viewModel.ShowCheckBoxes);
            var replaced = 0;
            viewModel.ChecksReplaced += () => replaced++;

            viewModel.SelectAllCommand.Execute(null);
            Assert.AreEqual(1, replaced);
            Assert.AreEqual(2, viewModel.CheckedCount);

            viewModel.InvertSelectionCommand.Execute(null);
            Assert.AreEqual(2, replaced);
            Assert.AreEqual(0, viewModel.CheckedCount);
        }

        [TestMethod]
        public void Without_check_boxes_a_row_that_a_filter_hides_loses_its_mark()
        {
            var rig = new Rig(new AppSettings { ShowCheckBoxes = false }, App("Alpha"), App("Beta"));
            var viewModel = rig.ViewModel;
            viewModel.SetSelectedRows(new[] { rig.Row("Alpha"), rig.Row("Beta") });

            viewModel.SearchText = "Alpha";

            Assert.AreEqual(1, viewModel.CheckedCount, "a selection holds only rows that show");
            viewModel.SearchText = string.Empty;
            CollectionAssert.AreEqual(new[] { "Alpha" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());
        }

        [TestMethod]
        public void With_check_boxes_a_row_that_a_filter_hides_keeps_its_check()
        {
            var rig = new Rig(App("Alpha"), App("Beta"));
            rig.Row("Alpha").IsChecked = true;
            rig.Row("Beta").IsChecked = true;

            rig.ViewModel.SearchText = "Alpha";

            Assert.AreEqual(2, rig.ViewModel.CheckedCount);
        }

        [TestMethod]
        public void Turning_the_check_boxes_off_keeps_the_marks_of_the_shown_rows()
        {
            var rig = new Rig(App("Alpha"), App("Beta"), App("Gamma"));
            var viewModel = rig.ViewModel;
            rig.Row("Alpha").IsChecked = true;
            rig.Row("Gamma").IsChecked = true;
            viewModel.SearchText = "a";
            var replaced = 0;
            viewModel.ChecksReplaced += () => replaced++;

            viewModel.ShowCheckBoxes = false;

            Assert.IsTrue(replaced > 0, "the window selects the marked rows");
            CollectionAssert.AreEqual(new[] { "Alpha", "Gamma" }, viewModel.VisibleRows.Where(x => x.IsChecked).Select(x => x.Name).ToArray());

            viewModel.ShowCheckBoxes = true;
            Assert.AreEqual(2, viewModel.CheckedCount);
            Assert.IsTrue(rig.Saved.ShowCheckBoxes);
        }

        // ---- Regions of the window ----

        [TestMethod]
        public void The_command_bar_the_settings_pane_and_the_status_bar_can_be_hidden_and_the_choice_is_saved()
        {
            var rig = new Rig(App("Alpha"));
            var viewModel = rig.ViewModel;
            Assert.IsTrue(viewModel.ShowToolbar && viewModel.ShowSettingsPane && viewModel.ShowStatusBar);
            var raised = new List<string?>();
            viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            viewModel.ShowToolbar = false;
            Assert.IsFalse(rig.Saved.ShowToolbar);
            Assert.IsTrue(rig.Saved.ShowSettingsPane && rig.Saved.ShowStatusBar);
            viewModel.ShowSettingsPane = false;
            viewModel.ShowStatusBar = false;

            Assert.IsFalse(rig.Saved.ShowSettingsPane || rig.Saved.ShowStatusBar);
            CollectionAssert.IsSubsetOf(
                new[] { nameof(MainWindowViewModel.ShowToolbar), nameof(MainWindowViewModel.ShowSettingsPane), nameof(MainWindowViewModel.ShowStatusBar) },
                raised);

            var again = new Rig(rig.Saved, App("Alpha"));
            Assert.IsFalse(again.ViewModel.ShowToolbar || again.ViewModel.ShowSettingsPane || again.ViewModel.ShowStatusBar);
            // The commands still work without their bar
            again.ViewModel.SelectAllCommand.Execute(null);
            Assert.IsTrue(again.ViewModel.UninstallCommand.CanExecute(null));
        }

        // ---- Built-in data ----

        [TestMethod]
        public void The_demo_data_has_values_for_each_new_view_and_column()
        {
            var demo = FakeApplicationSource.CreateDemoData();

            Assert.IsTrue(demo.Count(x => x.IsWebBrowser) >= 2);
            Assert.IsTrue(demo.Any(x => !x.IsRegistered) && demo.Any(x => x.IsRegistered));
            Assert.IsTrue(demo.Any(x => x.ProductCode.Length > 0) && demo.Any(x => x.ProductCode.Length == 0));
            Assert.IsTrue(demo.Where(x => x.ProductCode.Length > 0).All(x => Guid.TryParse(x.ProductCode, out _)));
            Assert.IsTrue(demo.Any(x => x.QuietUninstallCommand.Length > 0));
            Assert.IsTrue(demo.Any(x => x.CustomNote.Length > 0));
            Assert.IsTrue(demo.All(x => x.IsRegistered == (x.Certificate != CertificateState.Unregistered) || x.IsTweak));

            // A filter of the engine tests the built-in data: nothing comes from the computer
            var matches = new UninstallListFilterService().Match(
                Filter("True", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.IsWebBrowser)), demo);
            CollectionAssert.AreEquivalent(demo.Where(x => x.IsWebBrowser).Select(x => x.Id).ToArray(), matches.Ids.ToArray());
            var started = new UninstallListFilterService().Match(
                Filter("True", FilterComparison.Equals, nameof(ApplicationUninstallerEntry.HasStartups)), demo);
            CollectionAssert.AreEquivalent(demo.Where(x => x.StartupEntryCount > 0).Select(x => x.Id).ToArray(), started.Ids.ToArray());
        }
    }
}
