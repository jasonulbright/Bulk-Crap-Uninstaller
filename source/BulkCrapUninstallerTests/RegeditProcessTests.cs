using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     Regedit is never started for real here. A copy of ping.exe named regedit.exe plays another user's window.
    /// </summary>
    [TestClass]
    public class RegeditProcessTests
    {
        private string _folder;
        private string _fakeRegedit;
        private readonly List<Process> _started = new();

        private Func<string, Process> _command;
        private Func<Process> _window;
        private Action<string> _lastKey;

        [TestInitialize]
        public void Setup()
        {
            _command = RegistryTools.RegeditCommandStarter;
            _window = RegistryTools.RegeditWindowStarter;
            _lastKey = RegistryTools.RegeditLastKeyWriter;

            _folder = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "polish-regedit-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _fakeRegedit = Path.Combine(_folder, "regedit.exe");
            File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), _fakeRegedit);
        }

        [TestCleanup]
        public void Cleanup()
        {
            RegistryTools.RegeditCommandStarter = _command;
            RegistryTools.RegeditWindowStarter = _window;
            RegistryTools.RegeditLastKeyWriter = _lastKey;

            foreach (var process in _started)
            {
                try { if (!process.HasExited) process.Kill(); process.WaitForExit(5000); } catch { }
                process.Dispose();
            }
            try { Directory.Delete(_folder, true); } catch { }
        }

        private readonly List<int> _ids = new();

        // The code under test disposes the process objects it was given, so the tests watch by id
        private static bool IsRunning(int id)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                return !process.HasExited;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static bool WaitUntilGone(int id)
        {
            for (var i = 0; i < 50; i++)
            {
                if (!IsRunning(id)) return true;
                System.Threading.Thread.Sleep(100);
            }
            return false;
        }

        private Process StartLongRunning()
        {
            var process = Process.Start(new ProcessStartInfo(_fakeRegedit, "-n 60 127.0.0.1")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            });
            _started.Add(process);
            _ids.Add(process.Id);
            return process;
        }

        [TestMethod]
        public void OpenRegKeyInRegedit_ClosesOnlyTheWindowItOpened()
        {
            var foreign = StartLongRunning().Id;
            var keys = new List<string>();
            RegistryTools.RegeditLastKeyWriter = keys.Add;
            RegistryTools.RegeditWindowStarter = StartLongRunning;

            RegistryTools.OpenRegKeyInRegedit(@"HKEY_CURRENT_USER\Software\First");
            var first = _ids[^1];
            Assert.AreNotEqual(foreign, first);
            Assert.IsTrue(IsRunning(first));

            RegistryTools.OpenRegKeyInRegedit(@"HKEY_CURRENT_USER\Software\Second");
            var second = _ids[^1];

            Assert.IsTrue(WaitUntilGone(first), "The window that BCU opened earlier should be replaced.");
            Assert.IsTrue(IsRunning(second));
            Assert.IsTrue(IsRunning(foreign), "A regedit window of someone else must stay open.");
            CollectionAssert.AreEqual(new[] { @"HKEY_CURRENT_USER\Software\First", @"HKEY_CURRENT_USER\Software\Second" }, keys);

            RegistryTools.RegeditWindowStarter = () => null;
            RegistryTools.OpenRegKeyInRegedit(@"HKEY_CURRENT_USER\Software\Third");
            Assert.IsTrue(WaitUntilGone(second));
        }

        [TestMethod]
        public void OpenRegKeyInRegedit_DoesNotKillAWindowItDidNotOpen()
        {
            var foreign = StartLongRunning().Id;
            RegistryTools.RegeditLastKeyWriter = _ => { };
            var opened = 0;
            RegistryTools.RegeditWindowStarter = () => { opened++; return null; };

            RegistryTools.OpenRegKeyInRegedit(@"HKEY_CURRENT_USER\Software\Test");

            Assert.AreEqual(1, opened, "A new instance is started instead.");
            Assert.IsTrue(IsRunning(foreign));
        }

        [TestMethod]
        public void OpenRegKeyInRegedit_FailureToStoreTheKeyIsReported()
        {
            RegistryTools.RegeditLastKeyWriter = _ => throw new IOException("denied");
            RegistryTools.RegeditWindowStarter = () => throw new AssertFailedException("Must not start");

            Assert.ThrowsExactly<IOException>(() => RegistryTools.OpenRegKeyInRegedit(@"HKEY_CURRENT_USER\Software\Test"));
        }

        [TestMethod]
        public void RegeditCommand_LeavesOtherRegeditProcessesRunning()
        {
            var foreign = StartLongRunning().Id;
            string received = null;
            RegistryTools.RegeditCommandStarter = command =>
            {
                received = command;
                var process = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit 0")
                { UseShellExecute = false, CreateNoWindow = true });
                _started.Add(process);
                return process;
            };

            var target = Path.Combine(_folder, "backup.reg");
            RegistryTools.ExportRegistry(target, @"HKEY_CURRENT_USER\Software\BcuFixtureDoesNotExist");

            StringAssert.StartsWith(received, "/e ");
            Assert.IsTrue(IsRunning(foreign), "A regedit window of someone else must stay open.");
        }

        [TestMethod]
        public void RegeditCommand_FailedStartIsReported()
        {
            RegistryTools.RegeditCommandStarter = _ => null;

            var file = Path.Combine(_folder, "x.reg");
            File.WriteAllText(file, "Windows Registry Editor Version 5.00");

            Assert.ThrowsExactly<IOException>(() => RegistryTools.AddRegToRegistry(file, true));
        }
    }
}
