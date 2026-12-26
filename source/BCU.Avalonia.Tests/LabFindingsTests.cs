using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The findings of the run on a real machine (lab lane 4): the published folder, the shutdown guard, the
    ///     events for a UI Automation client and the names of the controls.
    /// </summary>
    [TestClass]
    public class LabFindingsTests
    {
        private static string Source(string relative, [CallerFilePath] string thisFile = "")
        {
            var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", relative));
            Assert.IsTrue(File.Exists(path), "The file is missing: " + path);
            return path;
        }

        private static string Repository(string relative, [CallerFilePath] string thisFile = "") => Source(Path.Combine("..", relative), thisFile);

        // ---- D1: the published folder has the helper programs ----

        [TestMethod]
        public void The_project_references_exactly_the_helpers_that_the_window_looks_for()
        {
            var project = XDocument.Load(Source(Path.Combine("BCU.Avalonia", "BCU.Avalonia.csproj")));
            var referenced = project.Descendants("ProjectReference")
                .Where(x => (string?)x.Attribute("ReferenceOutputAssembly") == "false")
                .Select(x => Path.GetFileNameWithoutExtension((string)x.Attribute("Include")!))
                .OrderBy(x => x)
                .ToList();
            var required = HelperPrograms.RequiredFiles.Select(x => Path.GetFileNameWithoutExtension(x)).OrderBy(x => x).ToList();

            CollectionAssert.AreEqual(required, referenced);
            Assert.IsFalse(project.Descendants("IsPublishable").Any(x => x.Attribute("Condition") == null
                    && x.Value.Trim().Equals("false", StringComparison.OrdinalIgnoreCase)),
                "dotnet publish of the project with a runtime identifier must publish it");
            Assert.IsTrue(project.Descendants("Target").Any(x => (string?)x.Attribute("Name") == "PublishHelperPrograms"));
        }

        [TestMethod]
        public void The_engine_factories_look_for_the_helper_files_of_the_list()
        {
            // Each factory builds the path of its helper from the file name. A helper that a factory starts and that is
            // not in the list would be missing from a published folder without a word.
            var engine = Path.GetDirectoryName(Source(Path.Combine("UninstallTools", "UninstallTools.csproj")))!;
            var text = string.Join("\n", Directory.GetFiles(engine, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
            foreach (var file in HelperPrograms.RequiredFiles)
                StringAssert.Contains(text, Path.GetFileName(file), "no factory starts " + file);
        }

        [TestMethod]
        public void The_workflow_publishes_the_project_and_checks_every_helper_file()
        {
            var workflow = File.ReadAllText(Repository(Path.Combine(".github", "workflows", "avalonia.yml")));
            StringAssert.Contains(workflow, "dotnet publish source\\BCU.Avalonia");
            StringAssert.Contains(workflow, "--self-contained");
            foreach (var file in HelperPrograms.RequiredFiles)
                StringAssert.Contains(workflow, file, "the smoke step does not check " + file);
        }

        [TestMethod]
        public void The_readme_gives_the_publish_command_for_x64_and_arm64()
        {
            var readme = File.ReadAllText(Source(Path.Combine("BCU.Avalonia", "README.md")));
            StringAssert.Contains(readme, "dotnet publish source\\BCU.Avalonia -c Release -r win-x64 --self-contained");
            StringAssert.Contains(readme, "dotnet publish source\\BCU.Avalonia -c Release -r win-arm64 --self-contained");
        }

        [TestMethod]
        public void Missing_helpers_are_found_by_file_in_the_folder_and_its_subfolder()
        {
            var folder = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-lab4", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                CollectionAssert.AreEqual(HelperPrograms.RequiredFiles.ToList(), HelperPrograms.FindMissing(folder).ToList());

                foreach (var file in HelperPrograms.RequiredFiles.Where(x => x != @"WingetHelper\WingetHelper.exe" && x != "SteamHelper.exe"))
                    File.WriteAllText(Path.Combine(folder, file), string.Empty);
                CollectionAssert.AreEqual(new[] { "SteamHelper.exe", @"WingetHelper\WingetHelper.exe" }, HelperPrograms.FindMissing(folder).ToList());

                File.WriteAllText(Path.Combine(folder, "SteamHelper.exe"), string.Empty);
                // A WingetHelper.exe next to the program is not the one the engine starts
                File.WriteAllText(Path.Combine(folder, "WingetHelper.exe"), string.Empty);
                CollectionAssert.AreEqual(new[] { @"WingetHelper\WingetHelper.exe" }, HelperPrograms.FindMissing(folder).ToList());

                Directory.CreateDirectory(Path.Combine(folder, "WingetHelper"));
                File.WriteAllText(Path.Combine(folder, @"WingetHelper\WingetHelper.exe"), string.Empty);
                Assert.AreEqual(0, HelperPrograms.FindMissing(folder).Count);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
            Assert.AreEqual(0, HelperPrograms.FindMissing(null).Count);
        }

        [TestMethod]
        public async Task The_status_names_the_missing_helper_files_and_the_way_to_get_them()
        {
            var source = new MissingHelperSource(new[] { "ScriptHelper.exe", "SteamHelper.exe" }, new[] { "ScriptFactory", "SteamFactory" });
            var viewModel = new MainWindowViewModel(source);

            await viewModel.ReloadAsync();

            StringAssert.Contains(viewModel.StatusText, "ScriptFactory, SteamFactory");
            StringAssert.Contains(viewModel.StatusText, "ScriptHelper.exe, SteamHelper.exe");
            StringAssert.Contains(viewModel.StatusText, "README.md");
            Assert.AreEqual(viewModel.StatusText, MainWindowViewModel.DescribeScanProblem(source.Result));
        }

        [TestMethod]
        public async Task A_scan_with_every_helper_shows_Ready()
        {
            var viewModel = new MainWindowViewModel(new MissingHelperSource(Array.Empty<string>(), Array.Empty<string>()));

            await viewModel.ReloadAsync();

            Assert.AreEqual(Strings.Status_Ready, viewModel.StatusText);
        }

        private sealed class MissingHelperSource : IApplicationSource
        {
            public MissingHelperSource(IReadOnlyList<string> missing, IReadOnlyList<string> failed)
            {
                Result = new ApplicationScanResult(new[] { TestData.App("Git") }, failed, missing);
            }

            public ApplicationScanResult Result { get; }

            public Task<ApplicationScanResult> GetApplicationsAsync(IProgress<string>? progress, CancellationToken cancellationToken)
                => Task.FromResult(Result);
        }

        // ---- D5/D6: the shutdown guard ----

        private static readonly TimeSpan Grace = TimeSpan.FromMilliseconds(80);
        private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(10);
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

        [TestMethod]
        public void The_guard_of_the_first_close_request_has_a_longer_time_than_the_guard_of_the_closed_window()
        {
            Assert.IsTrue(ShutdownGuard.ClosingGrace > ShutdownGuard.DefaultGrace);
        }

        [TestMethod]
        public void The_guard_waits_while_work_runs_and_ends_the_process_after_the_work()
        {
            var busy = 1;
            var exits = 0;
            var kills = 0;
            using var exited = new ManualResetEventSlim();
            var guard = new ShutdownGuard(Grace, () => { Interlocked.Increment(ref exits); exited.Set(); },
                () => Interlocked.Increment(ref kills), () => Volatile.Read(ref busy) != 0, Poll);

            var thread = guard.Start();

            // Many times the grace time pass while an uninstall runs: nothing ends
            Assert.IsFalse(exited.Wait(Grace + Grace + Grace + Grace + Grace));
            Assert.AreEqual(0, Volatile.Read(ref exits));
            Assert.AreEqual(0, Volatile.Read(ref kills));

            Volatile.Write(ref busy, 0);
            Assert.IsTrue(exited.Wait(Limit), "the guard did not end the process after the work");
            Assert.IsTrue(thread!.Join(Limit));
            Assert.AreEqual(0, Volatile.Read(ref kills));
        }

        [TestMethod]
        public void The_guard_does_not_kill_while_work_that_started_during_the_exit_runs()
        {
            var busy = 0;
            var kills = 0;
            using var release = new ManualResetEventSlim();
            using var exitStarted = new ManualResetEventSlim();
            using var killed = new ManualResetEventSlim();
            var guard = new ShutdownGuard(Grace, () => { exitStarted.Set(); release.Wait(Limit); },
                () => { Interlocked.Increment(ref kills); killed.Set(); }, () => Volatile.Read(ref busy) != 0, Poll);

            var thread = guard.Start();
            Assert.IsTrue(exitStarted.Wait(Limit));
            Volatile.Write(ref busy, 1);

            Assert.IsFalse(killed.Wait(Grace + Grace + Grace + Grace), "the guard ended a process that runs work");
            Volatile.Write(ref busy, 0);
            Assert.IsTrue(killed.Wait(Limit), "the guard must still end a process whose exit does not return");
            release.Set();
            Assert.IsTrue(thread!.Join(Limit));
        }

        [TestMethod]
        public void The_guard_treats_a_failing_test_for_work_as_work()
        {
            var calls = 0;
            using var exited = new ManualResetEventSlim();
            var guard = new ShutdownGuard(Grace, exited.Set, () => { },
                () => { Interlocked.Increment(ref calls); throw new InvalidOperationException("state is not known"); }, Poll);

            guard.Start();

            Assert.IsFalse(exited.Wait(Grace + Grace + Grace + Grace));
            Assert.IsTrue(Volatile.Read(ref calls) > 1);
        }

        // ---- D5: events for a UI Automation client ----

        [TestMethod]
        public void A_scan_changes_the_status_at_most_once_in_the_progress_interval()
        {
            var throttle = new ProgressThrottle(TimeSpan.FromMilliseconds(250));

            var shown = Enumerable.Range(0, 1000).Count(i => throttle.ShouldShow(5000 + i));

            Assert.AreEqual(4, shown, "1000 reports in 1000 ms with an interval of 250 ms");
            Assert.IsTrue(new ProgressThrottle(TimeSpan.FromMilliseconds(250)).ShouldShow(0), "the first report shows");
            Assert.AreEqual(3, Enumerable.Range(0, 3).Count(i => new ProgressThrottle(TimeSpan.Zero).ShouldShow(7)),
                "an interval of zero shows each report");
        }

        [TestMethod]
        public void Every_glyph_of_an_icon_is_hidden_from_the_accessible_tree_or_named()
        {
            var automation = XNamespace.Get("clr-namespace:Avalonia.Automation;assembly=Avalonia.Controls");
            var problems = new List<string>();
            foreach (var view in new[] { "MainWindow.axaml", "AdvancedFilterView.axaml", "ColumnChooserView.axaml" })
            {
                var document = XDocument.Load(Source(Path.Combine("BCU.Avalonia", "Views", view)));
                foreach (var text in document.Descendants().Where(x => x.Name.LocalName == "TextBlock"))
                {
                    var classes = ((string?)text.Attribute("Classes") ?? string.Empty).Split(' ');
                    if (!classes.Contains("icon")) continue;

                    var view_ = (string?)text.Attributes().FirstOrDefault(x => x.Name.LocalName == "AutomationProperties.AccessibilityView");
                    var name = (string?)text.Attributes().FirstOrDefault(x => x.Name.LocalName == "AutomationProperties.Name");
                    if (view_ != "Raw" && string.IsNullOrEmpty(name))
                        problems.Add(view + ": " + text.Attribute("Text")?.Value);
                }
            }

            Assert.AreEqual(0, problems.Count, "a glyph with its own character as the name: " + string.Join("; ", problems));
        }

        [TestMethod]
        public void No_name_binds_to_a_text_that_changes_with_each_scan_report()
        {
            var text = File.ReadAllText(Source(Path.Combine("BCU.Avalonia", "Views", "MainWindow.axaml")));
            // The progress bar of the scan has a fixed name; its status is the live region
            StringAssert.Contains(text, "AutomationProperties.Name=\"{x:Static p:Strings.Status_Loading}\"");
            Assert.IsFalse(text.Contains("AutomationProperties.Name=\"{Binding StatusText}\""));
        }

        // ---- Minor: the name of the check box of a row ----

        [TestMethod]
        public void The_check_box_of_a_row_is_named_with_the_application_and_the_name_does_not_change()
        {
            var first = new ApplicationRowViewModel(TestData.App("7-Zip"));
            var second = new ApplicationRowViewModel(TestData.App("Git"));
            var changes = new List<string?>();
            first.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            Assert.AreEqual("Select 7-Zip", first.SelectName);
            Assert.AreEqual("Select Git", second.SelectName);
            first.IsChecked = true;
            first.IsChecked = false;

            CollectionAssert.DoesNotContain(changes, nameof(ApplicationRowViewModel.SelectName));
            Assert.AreEqual("Select 7-Zip", first.SelectName);
        }
    }
}
