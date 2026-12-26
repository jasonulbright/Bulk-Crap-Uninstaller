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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     Modify, MsiExec, properties, scripts and the lookup by path with the code of the engine. No test
    ///     starts a program: the start is replaced, and the tests check what would start. Files and folders are
    ///     made only below the fixture folder of the tests, which is removed at the end.
    /// </summary>
    [TestClass]
    public class EngineApplicationActionsTests
    {
        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-actions", Guid.NewGuid().ToString("N"));

        private const string ProductCode = "{11111111-2222-3333-4444-555555555555}";

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
        }

        private static string Folder(string relative)
        {
            var path = Path.Combine(FixtureRoot, relative);
            Directory.CreateDirectory(path);
            return path;
        }

        private sealed class Rig
        {
            public bool Elevated { get; set; } = true;
            public List<ApplicationUninstallerEntry> Modified { get; } = new();
            public List<(ApplicationUninstallerEntry Entry, MsiUninstallModes Mode)> MsiRuns { get; } = new();
            public List<(string File, string[] Lines)> Written { get; } = new();
            public List<ProcessStartInfo> Started { get; } = new();
            public HashSet<string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Func<int> Run { get; set; } = () => 0;
            public Exception? WriteThrows { get; set; }
            public EngineSession Session { get; } = new();
            public EngineApplicationActions Actions { get; }
            public ApplicationUninstallerEntry[] Entries { get; }

            public Rig(params ApplicationUninstallerEntry[] entries)
            {
                Entries = entries;
                Session.SetScan(entries.Select((_, i) => "scan-" + i).ToList(), entries, Array.Empty<UninstallTools.Factory.FactoryFailure>());
                Actions = new EngineApplicationActions(Session, new ActionSeams
                {
                    IsElevated = () => Elevated,
                    Modify = entry =>
                    {
                        Modified.Add(entry);
                        return Run();
                    },
                    RunMsi = (entry, mode) =>
                    {
                        MsiRuns.Add((entry, mode));
                        return Run();
                    },
                    WriteLines = (file, lines) =>
                    {
                        if (WriteThrows != null) throw WriteThrows;
                        Written.Add((file, lines));
                    },
                    FileExists = path => Files.Contains(path) || File.Exists(path),
                    ProgramFolder = @"C:\Program Files\BCU",
                    StartProcess = Started.Add
                });
            }

            public ApplicationInfo Info(int index) => new() { Id = "scan-" + index, Name = Entries[index].DisplayName };
        }

        private static ApplicationUninstallerEntry Entry(string name, string? modify = null, bool msi = false, bool isProtected = false)
        {
            return new ApplicationUninstallerEntry
            {
                DisplayName = name,
                ModifyPath = modify,
                BundleProviderKey = msi ? Guid.Parse(ProductCode) : Guid.Empty,
                IsProtected = isProtected
            };
        }

        // ---- Modify ----

        [TestMethod]
        public void CheckModify_gives_the_command_line_and_starts_nothing()
        {
            var rig = new Rig(Entry("App", @"C:\App\setup.exe /modify"));

            var check = rig.Actions.CheckModify(rig.Info(0));

            Assert.IsTrue(check.Allowed);
            Assert.AreEqual(@"C:\App\setup.exe /modify", check.CommandLine);
            Assert.AreEqual(string.Empty, check.Problem);
            Assert.AreEqual(0, rig.Modified.Count);
        }

        [TestMethod]
        public async Task Modify_is_refused_for_a_protected_application_and_for_one_with_no_command()
        {
            var rig = new Rig(Entry("Protected", @"C:\P\setup.exe", isProtected: true), Entry("No command"));

            Assert.AreEqual(Strings.Action_Protected, rig.Actions.CheckModify(rig.Info(0)).Problem);
            Assert.AreEqual(Strings.Modify_NoCommand, rig.Actions.CheckModify(rig.Info(1)).Problem);

            // The service refuses too, also when the user interface did not ask first
            var result = await rig.Actions.ModifyAsync(rig.Info(0), CancellationToken.None);
            Assert.IsFalse(result.Started);
            Assert.AreEqual(Strings.Action_Protected, result.Message);
            Assert.IsFalse((await rig.Actions.ModifyAsync(rig.Info(1), CancellationToken.None)).Started);
            Assert.AreEqual(0, rig.Modified.Count);
        }

        [TestMethod]
        public async Task Modify_needs_administrator_rights_and_shows_the_command_line_with_the_reason()
        {
            var rig = new Rig(Entry("App", @"C:\App\setup.exe")) { Elevated = false };

            var check = rig.Actions.CheckModify(rig.Info(0));
            Assert.IsFalse(check.Allowed);
            Assert.AreEqual(@"C:\App\setup.exe", check.CommandLine);
            Assert.AreEqual(Strings.Action_NeedsAdministrator, check.Problem);

            Assert.IsFalse((await rig.Actions.ModifyAsync(rig.Info(0), CancellationToken.None)).Started);
            Assert.AreEqual(0, rig.Modified.Count);
        }

        [TestMethod]
        public async Task Modify_of_an_application_of_an_earlier_scan_is_refused()
        {
            var rig = new Rig(Entry("App", @"C:\App\setup.exe"));
            var old = new ApplicationInfo { Id = "old-0", Name = "App" };

            Assert.AreEqual(Strings.Action_NotInScan, rig.Actions.CheckModify(old).Problem);
            Assert.IsFalse((await rig.Actions.ModifyAsync(old, CancellationToken.None)).Started);
            Assert.AreEqual(0, rig.Modified.Count);
        }

        [TestMethod]
        public async Task Modify_reports_the_exit_code_a_command_that_did_not_start_and_an_error()
        {
            var rig = new Rig(Entry("App", @"C:\App\setup.exe"));

            rig.Run = () => 3010;
            var ended = await rig.Actions.ModifyAsync(rig.Info(0), CancellationToken.None);
            Assert.IsTrue(ended.Started);
            Assert.AreEqual(string.Format(Strings.Action_Ended, 3010), ended.Message);
            CollectionAssert.AreEqual(new[] { rig.Entries[0] }, rig.Modified);

            rig.Run = () => -1;
            Assert.IsFalse((await rig.Actions.ModifyAsync(rig.Info(0), CancellationToken.None)).Started);

            rig.Run = () => throw new IOException("the file is gone");
            var failed = await rig.Actions.ModifyAsync(rig.Info(0), CancellationToken.None);
            Assert.IsFalse(failed.Started);
            StringAssert.Contains(failed.Message, "the file is gone");
        }

        [TestMethod]
        public async Task A_cancel_ends_the_wait_and_says_that_the_program_still_runs()
        {
            var rig = new Rig(Entry("App", @"C:\App\setup.exe"));
            using var release = new ManualResetEventSlim();
            using var started = new ManualResetEventSlim();
            rig.Run = () =>
            {
                started.Set();
                release.Wait(TimeSpan.FromSeconds(30));
                return 0;
            };
            using var cancellation = new CancellationTokenSource();

            var task = rig.Actions.ModifyAsync(rig.Info(0), cancellation.Token);
            Assert.IsTrue(started.Wait(TimeSpan.FromSeconds(30)));
            cancellation.Cancel();
            var result = await task;
            release.Set();

            Assert.IsTrue(result.Started);
            Assert.AreEqual(Strings.Action_StillRuns, result.Message);
        }

        // ---- MsiExec ----

        [TestMethod]
        public void CheckMsi_gives_the_command_line_of_each_mode()
        {
            var rig = new Rig(Entry("Msi", msi: true));

            Assert.AreEqual("MsiExec.exe /I" + ProductCode, rig.Actions.CheckMsi(rig.Info(0), MsiMode.InstallOrConfigure).CommandLine);
            Assert.AreEqual("MsiExec.exe /X" + ProductCode, rig.Actions.CheckMsi(rig.Info(0), MsiMode.Uninstall).CommandLine);
            Assert.AreEqual("MsiExec.exe /qb /X" + ProductCode + " REBOOT=ReallySuppress /norestart",
                rig.Actions.CheckMsi(rig.Info(0), MsiMode.QuietUninstall).CommandLine);
            Assert.AreEqual(0, rig.MsiRuns.Count);
        }

        [TestMethod]
        public async Task RunMsi_starts_the_mode_that_was_asked_for()
        {
            var rig = new Rig(Entry("Msi", msi: true));

            await rig.Actions.RunMsiAsync(rig.Info(0), MsiMode.InstallOrConfigure, CancellationToken.None);
            await rig.Actions.RunMsiAsync(rig.Info(0), MsiMode.Uninstall, CancellationToken.None);
            await rig.Actions.RunMsiAsync(rig.Info(0), MsiMode.QuietUninstall, CancellationToken.None);

            CollectionAssert.AreEqual(
                new[] { MsiUninstallModes.InstallModify, MsiUninstallModes.Uninstall, MsiUninstallModes.QuietUninstall },
                rig.MsiRuns.Select(x => x.Mode).ToArray());
        }

        [TestMethod]
        public async Task MsiExec_is_refused_without_a_product_code_for_a_protected_application_and_without_rights()
        {
            var rig = new Rig(Entry("No code"), Entry("Protected", msi: true, isProtected: true), Entry("Msi", msi: true));

            Assert.AreEqual(Strings.Msi_NoProductCode, rig.Actions.CheckMsi(rig.Info(0), MsiMode.Uninstall).Problem);
            Assert.AreEqual(Strings.Action_Protected, rig.Actions.CheckMsi(rig.Info(1), MsiMode.Uninstall).Problem);
            rig.Elevated = false;
            Assert.AreEqual(Strings.Action_NeedsAdministrator, rig.Actions.CheckMsi(rig.Info(2), MsiMode.Uninstall).Problem);

            foreach (var index in new[] { 0, 1, 2 })
                Assert.IsFalse((await rig.Actions.RunMsiAsync(rig.Info(index), MsiMode.QuietUninstall, CancellationToken.None)).Started);
            Assert.AreEqual(0, rig.MsiRuns.Count);
        }

        // ---- Properties ----

        [TestMethod]
        public async Task Properties_overview_lists_the_values_of_the_engine_entry()
        {
            var entry = Entry("Overview app", @"C:\App\setup.exe");
            entry.Publisher = "Publisher X";
            var rig = new Rig(entry);

            var rows = await rig.Actions.GetPropertiesAsync(rig.Info(0), PropertyPage.Overview, CancellationToken.None);

            CollectionAssert.Contains(rows.Select(x => x.Value).ToList(), "Overview app");
            CollectionAssert.Contains(rows.Select(x => x.Value).ToList(), "Publisher X");
            CollectionAssert.Contains(rows.Select(x => x.Value).ToList(), @"C:\App\setup.exe");
            Assert.IsFalse(rows.Any(x => string.IsNullOrEmpty(x.Name) || string.IsNullOrEmpty(x.Value)));
        }

        [TestMethod]
        public async Task Properties_pages_with_no_data_say_why_in_the_texts_of_this_window()
        {
            var rig = new Rig(Entry("No data"));

            async Task<string> Only(PropertyPage page)
            {
                var rows = await rig.Actions.GetPropertiesAsync(rig.Info(0), page, CancellationToken.None);
                Assert.AreEqual(1, rows.Count, page.ToString());
                Assert.AreEqual(Strings.Properties_Error, rows[0].Name);
                return rows[0].Value;
            }

            Assert.AreEqual(Strings.Properties_NoRegistry, await Only(PropertyPage.Registry));
            Assert.AreEqual(Strings.Properties_NoUninstaller, await Only(PropertyPage.UninstallerFile));
            Assert.AreEqual(Strings.Properties_NoCertificate, await Only(PropertyPage.Certificate));

            var old = await rig.Actions.GetPropertiesAsync(new ApplicationInfo { Id = "old" }, PropertyPage.Overview, CancellationToken.None);
            Assert.AreEqual(Strings.Action_NotInScan, old.Single().Value);
        }

        [TestMethod]
        public void Each_certificate_property_has_a_text_in_the_resources()
        {
            foreach (var property in typeof(CertificateProperties).GetProperties())
            {
                var text = Strings.ResourceManager.GetString("Certificate_" + property.Name, Strings.Culture);
                Assert.IsFalse(string.IsNullOrEmpty(text), property.Name);
                Assert.AreEqual(text, EngineApplicationActions.CertificatePropertyName(property.Name));
            }

            Assert.AreEqual("Other", EngineApplicationActions.CertificatePropertyName("Other"));
        }

        // ---- Scripts ----

        [TestMethod]
        public void Batch_script_has_the_lines_of_the_old_window()
        {
            var quiet = Entry("Quiet");
            quiet.UninstallString = @"""C:\A\unins.exe""";
            quiet.QuietUninstallString = @"""C:\A\unins.exe"" /S";
            var loud = Entry("Loud");
            loud.UninstallString = @"""C:\B\unins.exe""";
            var rig = new Rig(quiet, loud, Entry("None"));
            var file = Path.Combine(FixtureRoot, "uninstall.bat");

            var result = rig.Actions.ExportScript(new[] { rig.Info(0), rig.Info(1), rig.Info(2) }, file, ScriptKind.BatchUninstall);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(string.Format(Strings.Script_Skipped, 1), result.Message);
            Assert.AreEqual(file, rig.Written.Single().File);
            CollectionAssert.AreEqual(
                new[]
                {
                    "@echo off", "echo BCU Generated batch uninstall script",
                    @"""C:\A\unins.exe"" /S", @"""C:\B\unins.exe""",
                    "pause", "exit"
                },
                rig.Written.Single().Lines);
        }

        [TestMethod]
        public void Store_script_has_one_remove_command_for_each_store_app_with_a_valid_package_name()
        {
            static ApplicationUninstallerEntry Store(string name, string package)
            {
                return new ApplicationUninstallerEntry { DisplayName = name, UninstallerKind = UninstallerType.StoreApp, Comment = package };
            }

            var rig = new Rig(
                Store("Calculator", "Microsoft.WindowsCalculator_11.2607.0.0_x64__8wekyb3d8bbwe"),
                Store("Neutral", "Microsoft.WindowsStore_22210.1401.6.0_neutral_~_8wekyb3d8bbwe"),
                Store("Bad", "Name_1.0; Remove-Item C:\\ -Recurse"),
                Store("Quote", "Name'\"$(calc)"),
                Entry("Desktop app"));
            var file = Path.Combine(FixtureRoot, "remove.ps1");

            var result = rig.Actions.ExportScript(Enumerable.Range(0, 5).Select(rig.Info).ToList(), file, ScriptKind.StoreAppRemove);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(string.Format(Strings.Script_Skipped, 3), result.Message);
            CollectionAssert.AreEqual(
                new[]
                {
                    "Remove-AppxPackage -package Microsoft.WindowsCalculator_11.2607.0.0_x64__8wekyb3d8bbwe -confirm:$false",
                    "Remove-AppxPackage -package Microsoft.WindowsStore_22210.1401.6.0_neutral_~_8wekyb3d8bbwe -confirm:$false"
                },
                rig.Written.Single().Lines);
        }

        [TestMethod]
        public void A_script_with_no_command_a_bad_file_name_or_a_write_error_fails_with_the_reason()
        {
            var app = Entry("App");
            app.UninstallString = @"""C:\A\unins.exe""";
            var rig = new Rig(app, Entry("None"));
            var file = Path.Combine(FixtureRoot, "x.bat");

            Assert.AreEqual(Strings.Script_NoCommands, rig.Actions.ExportScript(new[] { rig.Info(1) }, file, ScriptKind.BatchUninstall).Message);
            Assert.AreEqual(Strings.Script_NoStoreApps, rig.Actions.ExportScript(new[] { rig.Info(0) }, file, ScriptKind.StoreAppRemove).Message);
            Assert.AreEqual(Strings.Export_NoFile, rig.Actions.ExportScript(new[] { rig.Info(0) }, "relative.bat", ScriptKind.BatchUninstall).Message);
            Assert.AreEqual(0, rig.Written.Count);

            rig.WriteThrows = new UnauthorizedAccessException("no access");
            var failed = rig.Actions.ExportScript(new[] { rig.Info(0) }, file, ScriptKind.BatchUninstall);
            Assert.IsFalse(failed.Success);
            Assert.AreEqual("no access", failed.Message);
        }

        // ---- Lookup ----

        [TestMethod]
        public async Task Lookup_finds_a_listed_application_by_its_folder_by_a_folder_in_it_and_by_a_file()
        {
            var appFolder = Folder(@"lookup1\App");
            var bin = Folder(@"lookup1\App\bin");
            var file = Path.Combine(bin, "app.exe");
            File.WriteAllText(file, string.Empty);
            var app = Entry("App");
            app.InstallLocation = appFolder;
            var other = Entry("Other");
            other.InstallLocation = Folder(@"lookup1\Other");
            var rig = new Rig(app, other);

            foreach (var path in new[] { appFolder, bin, file })
            {
                var result = await rig.Actions.FindApplicationsAsync(new[] { path }, CancellationToken.None);

                Assert.AreEqual(1, result.Applications.Count, path);
                // The application keeps the key of the scan, so the window finds its row
                Assert.AreEqual("scan-0", result.Applications[0].Id);
                Assert.AreEqual("App", result.Applications[0].Name);
                Assert.AreEqual(0, result.Notes.Count, path);
            }
        }

        [TestMethod]
        public async Task Lookup_says_which_path_gave_nothing_and_does_not_search_a_system_folder_or_a_drive()
        {
            var rig = new Rig(Entry("App"));
            var empty = Folder(@"lookup2\Empty");
            var missing = Path.Combine(FixtureRoot, "lookup2", "Missing");
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var system32 = Path.Combine(windows, "System32");
            var drive = Path.GetPathRoot(windows)!;

            var result = await rig.Actions.FindApplicationsAsync(new[] { empty, missing, system32, drive, "relative" }, CancellationToken.None);

            Assert.AreEqual(0, result.Applications.Count);
            CollectionAssert.AreEquivalent(
                new[]
                {
                    string.Format(Strings.Lookup_NothingIn, empty),
                    string.Format(Strings.Lookup_NotFound, missing),
                    string.Format(Strings.Lookup_SystemFolder, system32),
                    string.Format(Strings.Lookup_SystemFolder, drive)
                },
                result.Notes.ToArray());
        }

        [TestMethod]
        public async Task An_application_that_only_the_lookup_found_gets_a_key_that_the_session_knows_until_the_next_scan()
        {
            var folder = Folder(@"lookup3\Portable");
            var found = new ApplicationUninstallerEntry { DisplayName = "Portable", InstallLocation = folder };
            var listed = Entry("Listed");
            var session = new EngineSession();
            session.SetScan(new[] { "scan-0" }, new[] { listed }, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            var actions = new EngineApplicationActions(session, new ActionSeams
            {
                FindInDirectories = (_, _, _) => new[] { found, listed }
            });

            var result = await actions.FindApplicationsAsync(new[] { folder }, CancellationToken.None);

            Assert.AreEqual(2, result.Applications.Count);
            var id = result.Applications[0].Id;
            Assert.AreEqual("Portable", result.Applications[0].Name);
            Assert.AreEqual("scan-0", result.Applications[1].Id);
            Assert.IsTrue(session.TryGet(id, out var entry));
            Assert.AreSame(found, entry);
            Assert.AreEqual(id, session.IdOf(found));
            // It is not an application of the scan: the guards of the leftover search do not count it as installed
            Assert.IsFalse(session.Installed.Contains(found));

            // The same application keeps its key in a second lookup
            var again = await actions.FindApplicationsAsync(new[] { folder }, CancellationToken.None);
            Assert.AreEqual(id, again.Applications[0].Id);

            session.SetScan(new[] { "next-0" }, new[] { listed }, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            Assert.IsFalse(session.TryGet(id, out _));
            Assert.IsNull(session.IdOf(found));
        }

        // ---- Manual ----

        [TestMethod]
        public void The_manual_opens_only_when_its_file_is_in_the_program_folder()
        {
            var rig = new Rig();
            Assert.IsFalse(rig.Actions.CanOpenManual);
            Assert.AreEqual(Strings.Manual_Missing, rig.Actions.OpenManual());
            Assert.AreEqual(0, rig.Started.Count);

            rig.Files.Add(@"C:\Program Files\BCU\" + EngineApplicationActions.ManualFileName);
            Assert.IsTrue(rig.Actions.CanOpenManual);
            Assert.IsNull(rig.Actions.OpenManual());
            Assert.AreEqual(@"C:\Program Files\BCU\BCU_manual.html", rig.Started.Single().FileName);
            Assert.AreEqual(string.Empty, rig.Started.Single().Arguments);
        }

        [TestMethod]
        public void The_manual_is_a_part_of_the_program_output()
        {
            Assert.IsTrue(File.Exists(Path.Combine(AppContext.BaseDirectory, EngineApplicationActions.ManualFileName)));
        }

        // ---- Uninstall by hand ----

        [TestMethod]
        public async Task The_scan_for_an_uninstall_by_hand_skips_a_protected_application_and_one_of_an_earlier_scan()
        {
            var session = new EngineSession();
            var edge = Entry("Edge", isProtected: true);
            session.SetScan(new[] { "scan-0" }, new[] { edge }, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            var service = new EngineUninstallService(session, () => true, _ => Assert.Fail("no uninstall must start"));

            var scan = await service.FindItemsOfInstalledAsync(
                new[] { new ApplicationInfo { Id = "scan-0", Name = "Edge" }, new ApplicationInfo { Id = "old-3", Name = "Gone" } },
                null, CancellationToken.None);

            Assert.AreEqual(0, scan.Items.Count);
            Assert.IsNull(scan.Problem);
            Assert.IsFalse(scan.IsPreview);
            CollectionAssert.AreEqual(
                new[] { string.Format(Strings.Manual_NoteProtected, "Edge"), string.Format(Strings.Manual_NoteNotInScan, "Gone") },
                scan.Notes.ToArray());
        }

        [TestMethod]
        public async Task The_scan_for_an_uninstall_by_hand_is_a_preview_without_administrator_rights()
        {
            var session = new EngineSession();
            session.SetScan(new[] { "scan-0" }, new[] { Entry("Edge", isProtected: true) }, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            var service = new EngineUninstallService(session, () => false, _ => Assert.Fail("no uninstall must start"));

            var scan = await service.FindItemsOfInstalledAsync(new[] { new ApplicationInfo { Id = "scan-0", Name = "Edge" } },
                null, CancellationToken.None);

            Assert.IsTrue(scan.IsPreview);
        }

        [TestMethod]
        public async Task The_scan_for_an_uninstall_by_hand_offers_nothing_after_an_incomplete_scan_of_the_list()
        {
            var session = new EngineSession();
            session.SetScan(new[] { "scan-0" }, new[] { Entry("App") },
                new[] { new UninstallTools.Factory.FactoryFailure("RegistryFactory", new IOException("no access")) });
            var service = new EngineUninstallService(session, () => true, _ => Assert.Fail("no uninstall must start"));

            var scan = await service.FindItemsOfInstalledAsync(new[] { new ApplicationInfo { Id = "scan-0", Name = "App" } },
                null, CancellationToken.None);

            Assert.AreEqual(0, scan.Items.Count);
            Assert.IsNotNull(scan.Problem);
            StringAssert.Contains(scan.Problem, "RegistryFactory");
        }
    }
}
