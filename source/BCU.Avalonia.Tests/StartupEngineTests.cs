using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BCU.AvaloniaUI.Properties;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Startup;
using UninstallTools.Startup.Browser;
using UninstallTools.Startup.Service;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The adapter of the engine startup code. Every read of the computer, every change and every start of a
    ///     program is replaced by a seam, so no test reaches the registry, the task scheduler, the services or a
    ///     startup folder. The entries are test classes of the engine base type, and an entry of the service kind
    ///     is used only where its state comes from the seam and its own members are never called.
    /// </summary>
    [TestClass]
    public class StartupEngineTests
    {
        private sealed class TestEntry : StartupEntryBase
        {
            private bool _disabled;

            public TestEntry(string name, string command, string commandPath, bool disabled = false)
            {
                ProgramName = name;
                Command = command;
                CommandFilePath = commandPath;
                ParentShortName = "Test Run key";
                ParentLongName = @"HKEY_CURRENT_USER\Test\Run";
                EntryLongName = name;
                _disabled = disabled;
            }

            public Exception? ThrowOnChange { get; set; }
            public Exception? ThrowOnDelete { get; set; }
            public bool IgnoreChange { get; set; }
            public bool SurvivesDelete { get; set; }
            public bool WasDeleted { get; private set; }
            public int Writes { get; private set; }

            public override bool Disabled
            {
                get => _disabled;
                set
                {
                    Writes++;
                    if (ThrowOnChange != null) throw ThrowOnChange;
                    if (!IgnoreChange) _disabled = value;
                }
            }

            public override void Delete()
            {
                if (ThrowOnDelete != null) throw ThrowOnDelete;
                WasDeleted = true;
            }

            public override bool StillExists() => SurvivesDelete || !WasDeleted;

            public override void CreateBackup(string backupPath) => throw new InvalidOperationException("a test never writes a backup");
        }

        private sealed class Rig
        {
            public List<StartupEntryBase> Entries { get; } = new();
            public List<StartupEntryBase> Shown { get; } = new();
            public List<ProcessStartInfo> Started { get; } = new();
            public Func<string, bool> DirectoryExists { get; set; } = _ => true;
            public Exception? ShowFailure { get; set; }
            public HashSet<StartupEntryBase> Unreadable { get; } = new();

            public EngineStartupSystem System() => new(new StartupSeams
            {
                ReadEntries = () => Entries.ToList(),
                // A service entry would ask WMI: no test reads the state of an entry from the computer
                ReadDisabled = entry => Unreadable.Contains(entry)
                    ? throw new InvalidOperationException("the state cannot be read")
                    : entry is TestEntry test ? test.Disabled : false,
                ShowEntryLocation = entry =>
                {
                    if (ShowFailure != null) throw ShowFailure;
                    Shown.Add(entry);
                },
                DirectoryExists = path => DirectoryExists(path),
                WindowsFolder = @"C:\Windows",
                StartProcess = info => Started.Add(info)
            });
        }

        [TestMethod]
        public void Load_maps_the_fields_of_each_entry_and_gives_each_one_an_id()
        {
            var rig = new Rig();
            rig.Entries.Add(new TestEntry("Contoso Sync", "\"C:\\Program Files\\Contoso\\sync.exe\" /bg", @"C:\Program Files\Contoso\sync.exe"));
            rig.Entries.Add(new TestEntry("Old", "old.exe", null!, disabled: true));

            var items = rig.System().Load();

            Assert.AreEqual(2, items.Count);
            Assert.AreEqual(2, items.Select(x => x.Id).Distinct().Count());
            var first = items[0];
            Assert.AreEqual("Contoso Sync", first.Name);
            Assert.AreEqual(StartupKind.Startup, first.Kind);
            Assert.AreEqual("\"C:\\Program Files\\Contoso\\sync.exe\" /bg", first.Command);
            Assert.IsFalse(first.IsDisabled);
            Assert.IsTrue(first.CanChange && first.CanDelete && first.CanOpenLocation && first.CanOpenFolder);
            StringAssert.Contains(first.Location, @"HKEY_CURRENT_USER\Test\Run");
            Assert.IsTrue(items[1].IsDisabled);
            Assert.IsFalse(items[1].CanOpenFolder, "an entry without a program file has no folder");
        }

        [TestMethod]
        public void A_browser_helper_has_its_kind_and_a_service_is_read_only()
        {
            var rig = new Rig();
            rig.Entries.Add(new BrowserHelperEntry("Adatum Toolbar", @"C:\Missing\Adatum\toolbar.dll", @"HKEY_LOCAL_MACHINE\Test\BHO", "{GUID}", false, false));
            rig.Entries.Add(new ServiceEntry("TestService", "Test service", @"C:\Missing\Test\service.exe"));

            var system = rig.System();
            var items = system.Load();

            Assert.AreEqual(StartupKind.BrowserHelper, items[0].Kind);
            Assert.IsTrue(items[0].CanChange && items[0].CanDelete);
            Assert.AreEqual(StartupKind.Service, items[1].Kind);
            Assert.IsFalse(items[1].CanChange);
            Assert.IsFalse(items[1].CanDelete);
            Assert.IsFalse(items[1].CanOpenLocation);

            // The adapter refuses a service before the engine entry is touched. The engine entry would reach WMI.
            Assert.AreEqual(Strings.Startup_ServiceReadOnly, system.SetEnabled(items[1].Id, false));
            Assert.AreEqual(Strings.Startup_ServiceReadOnly, system.Delete(items[1].Id));
            Assert.AreEqual(Strings.Startup_NoLocation, system.OpenLocation(items[1].Id));
        }

        [TestMethod]
        public void SetEnabled_changes_the_entry_and_reads_the_state_back()
        {
            var rig = new Rig();
            var entry = new TestEntry("A", "a.exe", null!);
            rig.Entries.Add(entry);
            var system = rig.System();
            var id = system.Load()[0].Id;

            Assert.IsNull(system.SetEnabled(id, false));
            Assert.IsTrue(entry.Disabled);
            Assert.IsNull(system.SetEnabled(id, true));
            Assert.IsFalse(entry.Disabled);
        }

        [TestMethod]
        public void An_entry_that_keeps_its_state_in_silence_is_reported()
        {
            // The engine entry of a task logs a failure and returns, so the state is read back
            var rig = new Rig();
            rig.Entries.Add(new TestEntry("A", "a.exe", null!) { IgnoreChange = true });
            var system = rig.System();
            var id = system.Load()[0].Id;
            Assert.AreEqual(Strings.Startup_NotChanged, system.SetEnabled(id, false));
        }

        [TestMethod]
        public void A_failure_of_the_entry_is_returned_as_text_and_access_denied_says_how_to_fix_it()
        {
            var rig = new Rig();
            var denied = new TestEntry("A", "a.exe", null!) { ThrowOnChange = new UnauthorizedAccessException("registry key"), ThrowOnDelete = new UnauthorizedAccessException("registry key") };
            var other = new TestEntry("B", "b.exe", null!) { ThrowOnChange = new InvalidOperationException("no task"), ThrowOnDelete = new System.IO.IOException("file in use") };
            rig.Entries.Add(denied);
            rig.Entries.Add(other);
            var system = rig.System();
            var items = system.Load();

            Assert.AreEqual(Strings.Startup_AccessDenied + " registry key", system.SetEnabled(items[0].Id, false));
            Assert.AreEqual(Strings.Startup_AccessDenied + " registry key", system.Delete(items[0].Id));
            Assert.AreEqual("no task", system.SetEnabled(items[1].Id, false));
            Assert.AreEqual("file in use", system.Delete(items[1].Id));
            Assert.IsFalse(denied.WasDeleted);
        }

        [TestMethod]
        public void Delete_removes_the_entry_through_the_engine_entry()
        {
            var rig = new Rig();
            var entry = new TestEntry("A", "a.exe", null!);
            rig.Entries.Add(entry);
            var system = rig.System();
            Assert.IsNull(system.Delete(system.Load()[0].Id));
            Assert.IsTrue(entry.WasDeleted);
        }

        [TestMethod]
        public void An_id_of_an_earlier_read_or_an_unknown_id_is_refused_and_changes_nothing()
        {
            var rig = new Rig();
            var entry = new TestEntry("A", "a.exe", null!);
            rig.Entries.Add(entry);
            var system = rig.System();
            Assert.AreEqual(Strings.Startup_Gone, system.SetEnabled("nothing", false));
            Assert.AreEqual(Strings.Startup_Gone, system.Delete("nothing"));
            Assert.AreEqual(Strings.Startup_Gone, system.OpenLocation("nothing"));
            Assert.AreEqual(Strings.Startup_Gone, system.OpenFolder("nothing"));
            Assert.AreEqual(Strings.Startup_Gone, system.SetEnabled(null!, false));

            var oldId = system.Load()[0].Id;
            rig.Entries.Clear();
            system.Load();
            Assert.AreEqual(Strings.Startup_Gone, system.Delete(oldId));
            Assert.AreEqual(0, entry.Writes);
            Assert.IsFalse(entry.WasDeleted);
        }

        [TestMethod]
        public void OpenLocation_goes_through_the_seam_and_a_failure_is_returned()
        {
            var rig = new Rig();
            var entry = new TestEntry("A", "a.exe", null!);
            rig.Entries.Add(entry);
            var system = rig.System();
            var id = system.Load()[0].Id;

            Assert.IsNull(system.OpenLocation(id));
            CollectionAssert.AreEqual(new StartupEntryBase[] { entry }, rig.Shown);

            rig.ShowFailure = new System.ComponentModel.Win32Exception("regedit did not start");
            StringAssert.Contains(system.OpenLocation(id), "regedit did not start");
        }

        [TestMethod]
        public void OpenFolder_shows_the_folder_of_the_program_with_the_file_manager_and_no_shell()
        {
            var rig = new Rig();
            rig.Entries.Add(new TestEntry("A", "a.exe", @"C:\Program Files\Contoso\sync.exe"));
            var system = rig.System();

            Assert.IsNull(system.OpenFolder(system.Load()[0].Id));
            var info = rig.Started.Single();
            Assert.AreEqual(@"C:\Windows\explorer.exe", info.FileName);
            Assert.AreEqual("\"C:\\Program Files\\Contoso\"", info.Arguments);
            Assert.IsFalse(info.UseShellExecute);
        }

        [TestMethod]
        public void OpenFolder_refuses_a_network_path_a_missing_folder_and_an_entry_without_a_program()
        {
            var rig = new Rig();
            rig.Entries.Add(new TestEntry("Network", "x", @"\\server\share\app.exe"));
            rig.Entries.Add(new TestEntry("Missing", "x", @"C:\Gone\app.exe"));
            rig.Entries.Add(new TestEntry("None", "x", null!));
            rig.DirectoryExists = path => !path.Contains("Gone");
            var system = rig.System();
            var items = system.Load();

            Assert.AreEqual(Strings.Open_FolderRefused, system.OpenFolder(items[0].Id));
            Assert.AreEqual(Strings.Open_FolderMissing, system.OpenFolder(items[1].Id));
            Assert.AreEqual(Strings.Open_NoFolder, system.OpenFolder(items[2].Id));
            Assert.AreEqual(0, rig.Started.Count, "no program started");
        }

        [TestMethod]
        public void OpenFolder_returns_the_reason_when_the_file_manager_does_not_start()
        {
            var rig = new Rig();
            rig.Entries.Add(new TestEntry("A", "a.exe", @"C:\Program Files\Contoso\sync.exe"));
            var system = new EngineStartupSystem(new StartupSeams
            {
                ReadEntries = () => rig.Entries,
                ReadDisabled = _ => false,
                DirectoryExists = _ => true,
                WindowsFolder = @"C:\Windows",
                StartProcess = _ => throw new System.ComponentModel.Win32Exception("no explorer")
            });
            StringAssert.Contains(system.OpenFolder(system.Load()[0].Id), "no explorer");
        }

        public static IEnumerable<object[]> UnexpectedFailures => new[]
        {
            new object[] { new NullReferenceException("null in the entry") },
            new object[] { new KeyNotFoundException("the key is not there") },
            new object[] { new FormatException("the value has a bad format") },
            new object[] { new OverflowException("the value is too large") }
        };

        [TestMethod]
        [DynamicData(nameof(UnexpectedFailures))]
        public void Any_exception_of_a_change_is_returned_as_text_and_does_not_leave_the_adapter(Exception failure)
        {
            var rig = new Rig();
            var entry = new TestEntry("A", "a.exe", null!) { ThrowOnChange = failure };
            rig.Entries.Add(entry);
            var system = rig.System();
            var id = system.Load()[0].Id;

            Assert.AreEqual(failure.Message, system.SetEnabled(id, false));
        }

        [TestMethod]
        [DynamicData(nameof(UnexpectedFailures))]
        public void Any_exception_of_a_delete_an_open_location_and_an_open_folder_is_returned_as_text(Exception failure)
        {
            var rig = new Rig { ShowFailure = failure };
            var entry = new TestEntry("A", "a.exe", @"C:\Program Files\A\a.exe") { ThrowOnDelete = failure };
            rig.Entries.Add(entry);
            var system = rig.System();
            var id = system.Load()[0].Id;

            Assert.AreEqual(failure.Message, system.Delete(id));
            Assert.AreEqual(failure.Message, system.OpenLocation(id));

            var opened = new EngineStartupSystem(new StartupSeams
            {
                ReadEntries = () => new StartupEntryBase[] { entry },
                ReadDisabled = _ => false,
                DirectoryExists = _ => true,
                WindowsFolder = @"C:\Windows",
                StartProcess = _ => throw failure
            });
            var openedId = opened.Load()[0].Id;
            Assert.AreEqual(failure.Message, opened.OpenFolder(openedId));
        }

        [TestMethod]
        public void An_exception_that_no_code_can_handle_goes_on()
        {
            var rig = new Rig();
            rig.Entries.Add(new TestEntry("A", "a.exe", null!) { ThrowOnChange = new OutOfMemoryException() });
            var system = rig.System();
            var id = system.Load()[0].Id;

            Assert.ThrowsExactly<OutOfMemoryException>(() => system.SetEnabled(id, false));
        }

        [TestMethod]
        public void A_delete_that_leaves_the_entry_in_its_place_is_a_failure()
        {
            var rig = new Rig();
            var entry = new TestEntry("A", "a.exe", null!) { SurvivesDelete = true };
            rig.Entries.Add(entry);
            var system = rig.System();

            var problem = system.Delete(system.Load()[0].Id);

            Assert.AreEqual(Strings.Startup_NotDeleted, problem);
            Assert.IsTrue(entry.WasDeleted, "the engine delete ran");
        }

        [TestMethod]
        public void A_state_that_cannot_be_read_is_unknown_and_not_enabled()
        {
            var rig = new Rig();
            var unreadable = new TestEntry("Task A", "a.exe", null!);
            var readable = new TestEntry("Task B", "b.exe", null!);
            rig.Entries.Add(unreadable);
            rig.Entries.Add(readable);
            rig.Unreadable.Add(unreadable);

            var items = rig.System().Load();

            Assert.IsTrue(items[0].StateUnknown);
            Assert.IsFalse(items[1].StateUnknown);
        }
    }
}
