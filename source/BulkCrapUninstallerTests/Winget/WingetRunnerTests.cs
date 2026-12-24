using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    /// <summary>
    ///     Runs the real runner against Windows PowerShell as a stand-in child process. winget.exe is never started.
    /// </summary>
    [TestClass]
    public class WingetRunnerTests
    {
        private static readonly string PowerShellPath = Path.Combine(Environment.SystemDirectory,
            "WindowsPowerShell", "v1.0", "powershell.exe");

        private const string Utf8Output = "[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false); ";

        private static WingetRunResult RunScript(string script, TimeSpan timeout) =>
            new WingetRunner(() => PowerShellPath).Run(
                ["-NoProfile", "-NonInteractive", "-Command", script], timeout);

        [TestMethod]
        public void Run_ReturnsExitCodeAndBothStreams()
        {
            var result = RunScript(Utf8Output + "[Console]::Out.Write('out text'); [Console]::Error.Write('err text'); exit 7",
                TimeSpan.FromSeconds(60));

            Assert.AreEqual(7, result.ExitCode);
            Assert.AreEqual("out text", result.StdOut);
            Assert.AreEqual("err text", result.StdErr);
            Assert.IsFalse(result.TimedOut);
        }

        [TestMethod]
        public void Run_ReadsOutputAsUtf8()
        {
            var result = RunScript(Utf8Output + "[Console]::Out.Write([string][char]0x2026 + [char]0x00E9)", TimeSpan.FromSeconds(60));

            Assert.AreEqual("\u2026\u00E9", result.StdOut);
        }

        [TestMethod]
        public void Run_HresultExitCode_IsReturnedAsNegativeInteger()
        {
            var result = RunScript("exit -1978335107", TimeSpan.FromSeconds(60));

            Assert.AreEqual(-1978335107, result.ExitCode);
            Assert.AreEqual(WingetExitCode.AdminContextActionProhibited, WingetExitCodes.Classify(result.ExitCode));
        }

        [TestMethod]
        public void Run_ArgumentWithSpacesAndQuotes_ArrivesIntact()
        {
            var result = RunScript(Utf8Output + "[Console]::Out.Write(\"a b\" + 'c')", TimeSpan.FromSeconds(60));

            Assert.AreEqual("a bc", result.StdOut);
        }

        [TestMethod]
        public void Run_ClosedInput_DoesNotWaitForTyping()
        {
            var result = RunScript("$x = [Console]::In.ReadLine(); if ($null -eq $x) { exit 5 } else { exit 6 }",
                TimeSpan.FromSeconds(60));

            Assert.AreEqual(5, result.ExitCode);
            Assert.IsFalse(result.TimedOut);
        }

        [TestMethod]
        public void Run_Timeout_KillsTheProcessTree()
        {
            var pidFile = Path.Combine(Path.GetTempPath(), "bcu-winget-test-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                var script = "$p = Start-Process -FilePath ping.exe -ArgumentList '-n','120','127.0.0.1' -PassThru -WindowStyle Hidden; " +
                             $"Set-Content -Path '{pidFile}' -Value $p.Id; Start-Sleep -Seconds 120";

                // The child must have started before the timeout passes, so the timeout is long enough for a slow machine
                var result = RunScript(script, TimeSpan.FromSeconds(20));

                Assert.IsTrue(result.TimedOut);
                var childPid = ReadPid(pidFile, TimeSpan.FromSeconds(10));

                var stopwatch = Stopwatch.StartNew();
                while (IsRunning(childPid) && stopwatch.Elapsed < TimeSpan.FromSeconds(10))
                    Thread.Sleep(100);
                Assert.IsFalse(IsRunning(childPid), "The grandchild process is still running");
            }
            finally
            {
                File.Delete(pidFile);
            }
        }

        private static int ReadPid(string pidFile, TimeSpan wait)
        {
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < wait)
            {
                try
                {
                    if (int.TryParse(File.ReadAllText(pidFile).Trim(), out var pid)) return pid;
                }
                catch (IOException)
                {
                    // Not written yet, or still being written
                }
                Thread.Sleep(100);
            }
            Assert.Fail("The child process did not start in time");
            return 0;
        }

        [TestMethod]
        public void Run_ChildKeepsPipeOpen_ReturnsIncompleteResultInsteadOfHanging()
        {
            // Winget exits at once, a detached child keeps inheriting the output pipes
            var script = "Start-Process -FilePath ping.exe -ArgumentList '-n','20','127.0.0.1' -NoNewWindow; exit 3";
            var stopwatch = Stopwatch.StartNew();

            var result = RunScript(script, TimeSpan.FromSeconds(60));

            Assert.AreEqual(3, result.ExitCode);
            Assert.IsFalse(result.TimedOut);
            Assert.IsTrue(result.OutputIncomplete);
            Assert.IsLessThan(TimeSpan.FromSeconds(15), stopwatch.Elapsed);
        }

        [TestMethod]
        public void Run_MissingExecutable_ThrowsFileNotFound()
        {
            var runner = new WingetRunner(() => null);

            Assert.ThrowsExactly<FileNotFoundException>(() => runner.Run(["--version"], TimeSpan.FromSeconds(1)));
            Assert.IsNull(runner.GetWingetPath());
        }

        private static bool IsRunning(int pid)
        {
            try
            {
                using var process = Process.GetProcessById(pid);
                return !process.HasExited;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
