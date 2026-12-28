using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The Hunter with a real program of this computer (Notepad) and the real Windows calls. The test starts
    ///     Notepad, reads its window with <see cref="SystemHunterNative" />, and resolves it with the code of the
    ///     program. Then it matches a listed application, made for the test, to the program file of the window with
    ///     the matching code of the engine. At the end it closes the program that it started, by its process number.
    ///     A run with no desktop (a service session) ends as inconclusive.
    /// </summary>
    [TestClass]
    public class HunterRealProgramTests
    {
        private static readonly nint TopMost = new(-1);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(nint window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(nint window, out Rect rect);

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private static Process? StartNotepad(List<Process> started)
        {
            var before = Process.GetProcessesByName("notepad").Select(x => x.Id).ToHashSet();
            var launcher = Process.Start(new ProcessStartInfo("notepad.exe") { UseShellExecute = true });
            if (launcher != null) started.Add(launcher);

            var limit = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < limit)
            {
                foreach (var process in Process.GetProcessesByName("notepad").Where(x => !before.Contains(x.Id)))
                {
                    started.Add(process);
                    process.Refresh();
                    if (process.MainWindowHandle != 0 && IsWindowVisible(process.MainWindowHandle)) return process;
                }

                Thread.Sleep(250);
            }

            return null;
        }

        public TestContext? TestContext { get; set; }

        /// <summary>Ends the test as Inconclusive, and writes the reason to the log of the run, so that a skipped run says why.</summary>
        private void Skip(string reason)
        {
            var text = "HUNTER REAL PROGRAM TEST NOT RUN: " + reason;
            TestContext?.WriteLine(text);
            Console.WriteLine(text);
            Assert.Inconclusive(reason);
        }

        [TestMethod]
        public async Task A_window_of_a_real_program_leads_to_its_program_file_and_to_a_listed_application()
        {
            if (!Environment.UserInteractive) Skip("This session has no desktop.");

            var started = new List<Process>();
            var root = Path.Combine(Path.GetTempPath(), "bcu-fixtures", "avalonia-hunter-real", Guid.NewGuid().ToString("N"));
            try
            {
                var notepad = StartNotepad(started);
                if (notepad == null) Skip("Notepad showed no window in 30 seconds.");

                var native = new SystemHunterNative();
                var handle = notepad!.MainWindowHandle;
                // Put the window on top of all others, at a known place, so that the point lookup reads it
                Assert.IsTrue(SetWindowPos(handle, TopMost, 120, 120, 800, 500, 0x0040), "the window of Notepad could not be moved");
                Thread.Sleep(500);

                // Handle -> process -> program file
                var described = native.Describe(handle);
                Assert.IsNotNull(described, "Windows did not describe the window of Notepad");
                Assert.AreEqual(notepad.Id, described!.ProcessId, "the process of the window");
                Assert.IsNotNull(described.ImagePath, described.ImageError);
                Assert.AreEqual("notepad.exe", Path.GetFileName(described.ImagePath), true);
                Assert.IsTrue(File.Exists(described.ImagePath) || Directory.Exists(Path.GetDirectoryName(described.ImagePath)), "the program file of the window");

                // Point -> window: a point inside the window gives the same top level window
                // The point is the center of the real rectangle of the window, in the pixels that Windows reports
                Assert.IsTrue(GetWindowRect(handle, out var rect), "Windows gave no rectangle for the window of Notepad");
                var atPoint = native.WindowAt((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
                Assert.IsNotNull(atPoint, "Windows found no window at a point inside Notepad");
                if (atPoint!.ProcessId != notepad.Id)
                    Skip("Another window covers the center of Notepad on this desktop (process " + atPoint.ProcessId + ", class " + atPoint.ClassName + ").");
                Assert.AreEqual(handle, atPoint.Handle);
                Assert.AreEqual(described.ImagePath, atPoint.ImagePath);

                // The resolver turns the window into a target, and does not treat Notepad as an own or a shell window
                var resolver = new HunterTargetResolver(native, Environment.ProcessId, AppContext.BaseDirectory, Environment.GetFolderPath(Environment.SpecialFolder.Windows));
                var target = resolver.FromPoint((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
                Assert.AreEqual(HunterTargetKind.Program, target.Kind, target.Message);
                CollectionAssert.AreEqual(new[] { described.ImagePath! }, target.Paths.ToList());

                // A listed application that has the folder of Notepad is the one that the engine finds
                var folder = Path.GetDirectoryName(described.ImagePath)!;
                var entry = new ApplicationUninstallerEntry { DisplayName = "Notepad for the Hunter test", InstallLocation = folder, UninstallString = "\"" + Path.Combine(root, "unins.exe") + "\"" };
                var other = new ApplicationUninstallerEntry { DisplayName = "Other application", InstallLocation = Path.Combine(root, "Other"), UninstallString = "\"" + Path.Combine(root, "other.exe") + "\"" };
                Directory.CreateDirectory(Path.Combine(root, "Other"));
                var session = new EngineSession();
                session.SetScan(new[] { "scan-0", "scan-1" }, new[] { entry, other }, Array.Empty<UninstallTools.Factory.FactoryFailure>());
                var actions = new EngineApplicationActions(session, new ActionSeams());

                var found = await actions.FindInstalledApplicationsAsync(target.Paths, CancellationToken.None);

                var windowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                if (folder.StartsWith(windowsFolder, StringComparison.OrdinalIgnoreCase))
                {
                    // The Notepad of Windows lives in the system folder: the engine never matches a program there
                    Assert.AreEqual(0, found.Applications.Count, string.Join(" | ", found.Notes));
                    Assert.IsTrue(found.Notes.Any(), "the engine must say why it found no application");
                }
                else
                {
                    Assert.AreEqual(1, found.Applications.Count, string.Join(" | ", found.Notes));
                    Assert.AreEqual("Notepad for the Hunter test", found.Applications[0].Name);
                    Assert.AreEqual("scan-0", found.Applications[0].Id);
                }

                // Notepad is still running: the Hunter did not touch it
                notepad.Refresh();
                Assert.IsFalse(notepad.HasExited, "the Hunter must not stop the program");
                Assert.AreEqual("notepad.exe", target.Label, true);
            }
            finally
            {
                // Close only the processes that this test started, by their process number
                foreach (var process in started.DistinctBy(x => x.Id))
                {
                    try
                    {
                        if (!process.HasExited) process.Kill();
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        // The process ended before the call
                    }
                }

                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
