using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The export of the list and the safe start of the file manager and of Registry Editor. No test starts
    ///     a program: the start is replaced, and the tests check the start data. Files are written only below
    ///     the fixture folder of the tests, which is removed at the end.
    /// </summary>
    [TestClass]
    public class ApplicationToolsTests
    {
        private static readonly string FixtureRoot =
            Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia4", Guid.NewGuid().ToString("N"));

        private const string UninstallKey = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\";

        [ClassCleanup]
        public static void RemoveFixtures()
        {
            if (Directory.Exists(FixtureRoot)) Directory.Delete(FixtureRoot, true);
        }

        private sealed class Rig
        {
            public List<ProcessStartInfo> Started { get; } = new();
            public List<string> OpenedKeys { get; } = new();
            public List<(string File, string Text, Encoding Encoding)> Written { get; } = new();
            public HashSet<string> Folders { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Exception? StartThrows { get; set; }
            public Exception? WriteThrows { get; set; }
            public EngineSession Session { get; } = new();
            public EngineApplicationTools Tools { get; }

            public Rig(params ApplicationUninstallerEntry[] entries)
            {
                Session.SetScan(entries.Select((_, i) => "scan-" + i).ToList(), entries, Array.Empty<UninstallTools.Factory.FactoryFailure>());
                Tools = new EngineApplicationTools(Session, new ToolSeams
                {
                    DirectoryExists = Folders.Contains,
                    WindowsFolder = @"C:\Windows",
                    StartProcess = info =>
                    {
                        if (StartThrows != null) throw StartThrows;
                        Started.Add(info);
                    },
                    OpenRegistryKey = key =>
                    {
                        if (StartThrows != null) throw StartThrows;
                        OpenedKeys.Add(key);
                    },
                    WriteFile = (file, text, encoding) =>
                    {
                        if (WriteThrows != null) throw WriteThrows;
                        Written.Add((file, text, encoding));
                    }
                });
            }

            public ApplicationInfo Info(int index) => new() { Id = "scan-" + index, Name = Session.Installed[index].DisplayName };
        }

        private static ApplicationUninstallerEntry Entry(string name, string? folder = null, string? registryPath = null)
        {
            return new ApplicationUninstallerEntry
            {
                DisplayName = name, IsValid = true, Publisher = "Example Software", DisplayVersion = "1.2.3",
                InstallLocation = folder, RegistryPath = registryPath,
                UninstallString = @"C:\bcu-fixture-that-does-not-exist\" + name + @"\uninstall.exe"
            };
        }

        // ---- The folder check ----

        [TestMethod]
        public void A_folder_on_a_local_drive_that_exists_is_accepted_as_a_full_path()
        {
            Assert.AreEqual(@"C:\Program Files\Git", SafeLauncher.CheckFolder(@"  C:\Program Files\Git\..\Git ", _ => true, out var problem));
            Assert.AreEqual(string.Empty, problem);
            Assert.AreEqual(@"D:\Apps", SafeLauncher.CheckFolder("D:/Apps", _ => true, out _));
        }

        [TestMethod]
        public void A_folder_that_is_not_on_a_local_drive_is_refused_before_the_disk_is_read()
        {
            var refused = new[]
            {
                @"\\server\share\Git", @"\\?\C:\Program Files\Git", @"\\.\C:\Git", @"\\?\UNC\server\share", "Git", @"..\Git", @"\Git",
                "C:Git", "https://example.com/Git", "shell:AppsFolder", "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}",
                "C:\\Git\" /select,\"C:\\Windows", "C:\\Git\r\nD:\\Other", "C:\\Git\0", "calc.exe", "file:///C:/Git"
            };
            foreach (var folder in refused)
            {
                var result = SafeLauncher.CheckFolder(folder, _ => throw new AssertFailedException("the disk was read for " + folder), out var problem);

                Assert.IsNull(result, folder);
                Assert.AreEqual(Strings.Open_FolderRefused, problem, folder);
            }
        }

        [TestMethod]
        public void No_folder_and_a_folder_that_does_not_exist_have_their_own_reasons()
        {
            Assert.IsNull(SafeLauncher.CheckFolder(null, _ => true, out var none));
            Assert.AreEqual(Strings.Open_NoFolder, none);
            Assert.IsNull(SafeLauncher.CheckFolder("   ", _ => true, out none));
            Assert.AreEqual(Strings.Open_NoFolder, none);

            Assert.IsNull(SafeLauncher.CheckFolder(@"C:\Program Files\Git", _ => false, out var missing));
            Assert.AreEqual(Strings.Open_FolderMissing, missing);
        }

        [TestMethod]
        public void The_file_manager_is_started_by_its_full_path_without_the_shell_and_with_one_quoted_folder()
        {
            var info = SafeLauncher.ExplorerStartInfo(@"C:\Program Files\Git\", @"C:\Windows");

            Assert.AreEqual(@"C:\Windows\explorer.exe", info.FileName);
            Assert.IsFalse(info.UseShellExecute);
            Assert.AreEqual("\"C:\\Program Files\\Git\"", info.Arguments);
            Assert.AreEqual(string.Empty, info.Verb);

            Assert.AreEqual(@"D:\", SafeLauncher.ExplorerStartInfo(@"D:\", @"C:\Windows").Arguments);
            Assert.ThrowsExactly<IOException>(() => SafeLauncher.ExplorerStartInfo(@"C:\Git", string.Empty));
            Assert.ThrowsExactly<IOException>(() => SafeLauncher.ExplorerStartInfo(@"C:\Git", "Windows"));
        }

        // ---- The registry key check ----

        [TestMethod]
        public void A_key_below_a_registry_root_is_accepted()
        {
            Assert.AreEqual(UninstallKey + "Git", SafeLauncher.CheckRegistryPath(" " + UninstallKey + @"Git\ ", out var problem));
            Assert.AreEqual(string.Empty, problem);
            Assert.IsNotNull(SafeLauncher.CheckRegistryPath(@"hkey_current_user\Software\Git", out _));
            Assert.IsNotNull(SafeLauncher.CheckRegistryPath(@"HKEY_USERS\S-1-5-21-1000\Software\Git", out _));
        }

        [TestMethod]
        public void A_text_that_is_no_key_below_a_registry_root_is_refused()
        {
            var refused = new[]
            {
                "HKEY_LOCAL_MACHINE", @"HKLM\SOFTWARE\Git", @"SOFTWARE\Git", @"\\server\HKEY_LOCAL_MACHINE\SOFTWARE", "calc.exe",
                @"Computer\HKEY_LOCAL_MACHINE\SOFTWARE", "HKEY_LOCAL_MACHINE\\SOFTWARE\r\nGit", @"HKEY_LOCAL_MACHINEX\SOFTWARE",
                @"HKEY_LOCAL_MACHINE\" + new string('a', SafeLauncher.MaximumRegistryPathLength)
            };
            foreach (var key in refused)
            {
                Assert.IsNull(SafeLauncher.CheckRegistryPath(key, out var problem), key);
                Assert.AreEqual(Strings.Open_RegistryKeyRefused, problem, key);
            }

            Assert.IsNull(SafeLauncher.CheckRegistryPath(null, out var none));
            Assert.AreEqual(Strings.Open_NoRegistryKey, none);
        }

        // ---- Open, in the engine tools ----

        [TestMethod]
        public void The_install_folder_of_the_session_entry_is_opened_and_not_the_text_of_the_row()
        {
            var rig = new Rig(Entry("Git", @"C:\Program Files\Git"));
            rig.Folders.Add(@"C:\Program Files\Git");
            var row = new ApplicationInfo { Id = "scan-0", Name = "Git", InstallLocation = @"C:\Windows\System32" };

            Assert.IsTrue(rig.Tools.CanOpenInstallFolder(row));
            Assert.IsNull(rig.Tools.OpenInstallFolder(row));

            var info = rig.Started.Single();
            Assert.AreEqual(@"C:\Windows\explorer.exe", info.FileName);
            Assert.AreEqual("\"C:\\Program Files\\Git\"", info.Arguments);
            Assert.IsFalse(info.UseShellExecute);
        }

        [TestMethod]
        public void A_folder_that_is_refused_or_missing_starts_nothing()
        {
            var rig = new Rig(Entry("Share", @"\\server\share\App"), Entry("Gone", @"C:\Program Files\Gone"), Entry("None"));

            Assert.IsFalse(rig.Tools.CanOpenInstallFolder(rig.Info(0)));
            Assert.AreEqual(Strings.Open_FolderRefused, rig.Tools.OpenInstallFolder(rig.Info(0)));
            Assert.IsTrue(rig.Tools.CanOpenInstallFolder(rig.Info(1)), "the disk is read when the user asks");
            Assert.AreEqual(Strings.Open_FolderMissing, rig.Tools.OpenInstallFolder(rig.Info(1)));
            Assert.IsFalse(rig.Tools.CanOpenInstallFolder(rig.Info(2)));
            Assert.AreEqual(Strings.Open_NoFolder, rig.Tools.OpenInstallFolder(rig.Info(2)));
            Assert.AreEqual(0, rig.Started.Count);
        }

        [TestMethod]
        public void An_application_that_is_not_in_the_session_opens_nothing()
        {
            var rig = new Rig(Entry("Git", @"C:\Program Files\Git", UninstallKey + "Git"));
            rig.Folders.Add(@"C:\Program Files\Git");
            var foreign = new ApplicationInfo
            {
                Id = "other-0", Name = "Git", InstallLocation = @"C:\Program Files\Git", RegistryPath = UninstallKey + "Git"
            };

            Assert.IsFalse(rig.Tools.CanOpenInstallFolder(foreign));
            Assert.IsFalse(rig.Tools.CanOpenRegistryKey(foreign));
            Assert.AreEqual(Strings.Open_NoFolder, rig.Tools.OpenInstallFolder(foreign));
            Assert.AreEqual(Strings.Open_NoRegistryKey, rig.Tools.OpenRegistryKey(foreign));
            Assert.AreEqual(0, rig.Started.Count + rig.OpenedKeys.Count);
        }

        [TestMethod]
        public void The_registry_key_of_the_session_entry_is_opened()
        {
            var rig = new Rig(Entry("Git", null, UninstallKey + "Git"), Entry("Odd", null, @"SOFTWARE\Odd"));

            Assert.IsTrue(rig.Tools.CanOpenRegistryKey(rig.Info(0)));
            Assert.IsNull(rig.Tools.OpenRegistryKey(rig.Info(0)));
            CollectionAssert.AreEqual(new[] { UninstallKey + "Git" }, rig.OpenedKeys);

            Assert.IsFalse(rig.Tools.CanOpenRegistryKey(rig.Info(1)));
            Assert.AreEqual(Strings.Open_RegistryKeyRefused, rig.Tools.OpenRegistryKey(rig.Info(1)));
            Assert.AreEqual(1, rig.OpenedKeys.Count);
        }

        [TestMethod]
        public void A_start_that_fails_gives_the_reason()
        {
            var rig = new Rig(Entry("Git", @"C:\Program Files\Git", UninstallKey + "Git"));
            rig.Folders.Add(@"C:\Program Files\Git");
            rig.StartThrows = new Win32Exception(740, "The requested operation requires elevation.");

            Assert.AreEqual("The requested operation requires elevation.", rig.Tools.OpenRegistryKey(rig.Info(0)));
            Assert.AreEqual("The requested operation requires elevation.", rig.Tools.OpenInstallFolder(rig.Info(0)));

            rig.StartThrows = new IOException("outer", new InvalidOperationException("inner"));
            Assert.AreEqual("outer inner", rig.Tools.OpenRegistryKey(rig.Info(0)));
        }

        // ---- CSV ----

        private static string Csv(string json)
        {
            using var document = JsonDocument.Parse(json);
            return ListCsv.Write(document.RootElement);
        }

        [TestMethod]
        public void The_first_row_gives_the_columns_and_each_row_is_one_line()
        {
            var csv = Csv("[{\"Name\":\"Git\",\"Size\":12,\"Protected\":false,\"Note\":null},{\"Name\":\"Edge\",\"Size\":3.5,\"Protected\":true,\"Note\":\"x\"}]");

            Assert.AreEqual("Name,Size,Protected,Note\r\nGit,12,false,\r\nEdge,3.5,true,x\r\n", csv);
        }

        [TestMethod]
        public void Text_with_a_comma_a_quote_or_a_line_break_is_quoted()
        {
            var csv = Csv("[{\"A\":\"one, two\",\"B\":\"say \\\"hi\\\"\",\"C\":\"line\\nnext\",\"D\":\" padded \"}]");

            Assert.AreEqual("A,B,C,D\r\n\"one, two\",\"say \"\"hi\"\"\",\"line\nnext\",\" padded \"\r\n", csv);
        }

        [TestMethod]
        public void Text_that_a_spreadsheet_program_reads_as_a_formula_gets_an_apostrophe()
        {
            var csv = Csv("[{\"A\":\"=1+1\",\"B\":\"+cmd\",\"C\":\"-2\",\"D\":\"@SUM(A1)\",\"E\":\"\\tx\",\"F\":-2,\"G\":\"a=b\"}]");

            Assert.AreEqual("A,B,C,D,E,F,G\r\n'=1+1,'+cmd,'-2,'@SUM(A1),'\tx,-2,a=b\r\n", csv);
        }

        [TestMethod]
        public void A_missing_field_is_an_empty_cell_and_a_nested_value_is_its_text()
        {
            var csv = Csv("[{\"A\":\"x\",\"B\":[1,2]},{\"B\":{\"k\":1}}]");

            Assert.AreEqual("A,B\r\nx,\"[1,2]\"\r\n,\"{\"\"k\"\":1}\"\r\n", csv);
        }

        [TestMethod]
        public void No_rows_give_an_empty_text_and_a_value_that_is_no_list_is_refused()
        {
            Assert.AreEqual(string.Empty, Csv("[]"));
            Assert.ThrowsExactly<ArgumentException>(() => Csv("{}"));
        }

        // ---- Export ----

        [TestMethod]
        public void The_JSON_export_is_the_text_of_the_console_writer_without_a_byte_order_mark()
        {
            var rig = new Rig(Entry("Git", @"C:\Program Files\Git"), Entry("Edge"));
            var file = Path.Combine(FixtureRoot, "list.json");

            var result = rig.Tools.Export(new[] { rig.Info(1), rig.Info(0) }, file, ExportFormat.Json);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(string.Empty, result.Message);
            var written = rig.Written.Single();
            Assert.AreEqual(file, written.File);
            Assert.AreEqual(ApplicationEntrySerializer.SerializeApplicationEntriesToJson(new[] { rig.Session.Installed[1], rig.Session.Installed[0] }),
                written.Text);
            Assert.AreEqual(0, written.Encoding.GetPreamble().Length);
            using var document = JsonDocument.Parse(written.Text);
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
        }

        [TestMethod]
        public void The_CSV_export_has_the_fields_of_the_JSON_export_and_a_byte_order_mark()
        {
            var rig = new Rig(Entry("=Git, the \"tool\"", @"C:\Program Files\Git"));
            var file = Path.Combine(FixtureRoot, "list.csv");

            var result = rig.Tools.Export(new[] { rig.Info(0) }, file, ExportFormat.Csv);

            Assert.IsTrue(result.Success);
            var written = rig.Written.Single();
            Assert.AreEqual(3, written.Encoding.GetPreamble().Length);
            var lines = written.Text.Split("\r\n");
            using var json = JsonDocument.Parse(ApplicationEntrySerializer.SerializeApplicationEntriesToJson(rig.Session.Installed));
            var fields = json.RootElement[0].EnumerateObject().Select(x => x.Name).ToArray();
            Assert.AreEqual(string.Join(",", fields), lines[0]);
            StringAssert.Contains(lines[1], "\"'=Git, the \"\"tool\"\"\"");
            Assert.AreEqual(string.Empty, lines[2]);
            Assert.AreEqual(3, lines.Length);
        }

        [TestMethod]
        public void Applications_that_are_not_in_the_session_are_not_written_and_are_counted()
        {
            var rig = new Rig(Entry("Git"));
            var foreign = new ApplicationInfo { Id = "other-0", Name = "Other" };
            var file = Path.Combine(FixtureRoot, "list.json");

            var some = rig.Tools.Export(new[] { foreign, rig.Info(0) }, file, ExportFormat.Json);
            Assert.IsTrue(some.Success);
            Assert.AreEqual(1, some.Count);
            Assert.AreEqual(string.Format(Strings.Export_Skipped, 1), some.Message);

            var none = rig.Tools.Export(new[] { foreign }, file, ExportFormat.Json);
            Assert.IsFalse(none.Success);
            Assert.AreEqual(Strings.Export_Nothing, none.Message);
            Assert.AreEqual(1, rig.Written.Count);
        }

        [TestMethod]
        public void A_file_name_that_is_not_a_full_path_writes_nothing()
        {
            var rig = new Rig(Entry("Git"));

            foreach (var file in new[] { "", "  ", "list.json", @"..\list.json" })
            {
                var result = rig.Tools.Export(new[] { rig.Info(0) }, file, ExportFormat.Json);
                Assert.IsFalse(result.Success, file);
                Assert.AreEqual(Strings.Export_NoFile, result.Message, file);
            }
            Assert.AreEqual(0, rig.Written.Count);
        }

        [TestMethod]
        public void A_write_that_fails_gives_the_reason()
        {
            var rig = new Rig(Entry("Git")) { WriteThrows = new UnauthorizedAccessException("no access") };

            var result = rig.Tools.Export(new[] { rig.Info(0) }, Path.Combine(FixtureRoot, "list.json"), ExportFormat.Json);

            Assert.IsFalse(result.Success);
            Assert.AreEqual("no access", result.Message);
        }

        [TestMethod]
        public void The_export_writes_real_files_that_can_be_read_back()
        {
            Directory.CreateDirectory(FixtureRoot);
            var session = new EngineSession();
            var entries = new[] { Entry("Git", @"C:\Program Files\Git"), Entry("Ünïcode Tool") };
            session.SetScan(new[] { "scan-0", "scan-1" }, entries, Array.Empty<UninstallTools.Factory.FactoryFailure>());
            var tools = new EngineApplicationTools(session);
            var infos = new[] { new ApplicationInfo { Id = "scan-0", Name = "Git" }, new ApplicationInfo { Id = "scan-1", Name = "Ünïcode Tool" } };
            var json = Path.Combine(FixtureRoot, "real.json");
            var csv = Path.Combine(FixtureRoot, "real.csv");

            Assert.IsTrue(tools.Export(infos, json, ExportFormat.Json).Success);
            Assert.IsTrue(tools.Export(infos, csv, ExportFormat.Csv).Success);

            using var document = JsonDocument.Parse(File.ReadAllText(json));
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            Assert.AreNotEqual((byte)0xEF, File.ReadAllBytes(json)[0]);
            CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(csv).Take(3).ToArray());
            var lines = File.ReadAllLines(csv);
            Assert.AreEqual(3, lines.Length);
            StringAssert.Contains(lines[2], "Ünïcode Tool");

            var missingFolder = tools.Export(infos, Path.Combine(FixtureRoot, "no-such-folder", "list.json"), ExportFormat.Json);
            Assert.IsFalse(missingFolder.Success);
            Assert.IsFalse(string.IsNullOrEmpty(missingFolder.Message));
        }

        // ---- The sample tools ----

        [TestMethod]
        public void The_sample_tools_record_the_requests_and_write_and_start_nothing()
        {
            var tools = new FakeApplicationTools();
            var app = new ApplicationInfo { Id = "a", Name = "Git", InstallLocation = @"C:\Program Files\Git", RegistryPath = UninstallKey + "Git" };
            var bare = new ApplicationInfo { Id = "b", Name = "Bare" };
            var file = Path.Combine(FixtureRoot, "sample.json");

            var result = tools.Export(new[] { app, bare }, file, ExportFormat.Json);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(Strings.Export_SampleNote, result.Message);
            Assert.IsFalse(File.Exists(file));
            Assert.IsNull(tools.OpenInstallFolder(app));
            Assert.IsNull(tools.OpenRegistryKey(app));
            Assert.AreEqual(Strings.Open_NoFolder, tools.OpenInstallFolder(bare));
            Assert.AreEqual(Strings.Open_NoRegistryKey, tools.OpenRegistryKey(bare));
            Assert.AreEqual(1, tools.OpenedFolders.Count);
            Assert.AreEqual(1, tools.OpenedRegistryKeys.Count);

            tools.ExportProblem = "disk full";
            Assert.IsFalse(tools.Export(new[] { app }, file, ExportFormat.Csv).Success);
        }
    }
}
