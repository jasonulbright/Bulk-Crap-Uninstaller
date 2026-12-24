using System;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UninstallTools.Factory;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class FactoryToolsTests
    {
        private static string CmdPath => Path.Combine(Environment.SystemDirectory, "cmd.exe");

        [TestMethod]
        public void StartHelperAndReadOutput_ReturnsNullWhenFileIsMissing()
        {
            var result = FactoryTools.StartHelperAndReadOutput(@"C:\missing\helper.exe", "", TimeSpan.FromSeconds(5));

            Assert.IsNull(result);
        }

        [TestMethod]
        public void StartHelperAndReadOutput_ReturnsOutputOfFinishedHelper()
        {
            var result = FactoryTools.StartHelperAndReadOutput(CmdPath, "/c exit 0", TimeSpan.FromSeconds(30));

            Assert.IsNotNull(result);
        }

        [TestMethod]
        public void StartHelperAndReadOutput_ReturnsNullWhenHelperFails()
        {
            var result = FactoryTools.StartHelperAndReadOutput(CmdPath, "/c exit 3", TimeSpan.FromSeconds(30));

            Assert.IsNull(result);
        }

        [TestMethod]
        public void StartHelperAndReadOutput_KillsHelperThatExceedsTimeout()
        {
            // The marker makes the ping command line unique so it can be found afterwards
            var marker = "127.0.0." + (Random.Shared.Next(10, 250));
            var args = $"/c ping -n 40 {marker} > nul";
            var sw = Stopwatch.StartNew();

            var result = FactoryTools.StartHelperAndReadOutput(CmdPath, args, TimeSpan.FromMilliseconds(1500));

            Assert.IsNull(result);
            Assert.IsTrue(sw.Elapsed < TimeSpan.FromSeconds(20), "Took " + sw.Elapsed);
            System.Threading.Thread.Sleep(500);
            Assert.AreEqual(0, CountProcessesWithCommandLine(marker), "The helper or its child is still running");
        }

        [TestMethod]
        public void RunHelper_ReturnsExitCodeOfFailedHelper()
        {
            var result = FactoryTools.RunHelper(CmdPath, "/c exit 3", TimeSpan.FromSeconds(30));

            Assert.IsTrue(result.Started);
            Assert.IsTrue(result.Finished);
            Assert.AreEqual(3, result.ExitCode);
            Assert.IsNotNull(result.Output);
        }

        [TestMethod]
        public void RunHelper_ReportsMissingFileAsNotStarted()
        {
            var result = FactoryTools.RunHelper(@"C:\missing\helper.exe", "", TimeSpan.FromSeconds(5));

            Assert.IsFalse(result.Started);
            Assert.IsFalse(result.Finished);
        }

        [TestMethod]
        public void RunHelper_ReportsHelperThatExceedsTimeoutAsNotFinished()
        {
            var result = FactoryTools.RunHelper(CmdPath, "/c ping -n 40 127.0.0.77 > nul", TimeSpan.FromMilliseconds(1000));

            Assert.IsTrue(result.Started);
            Assert.IsFalse(result.Finished);
            Assert.IsNull(result.Output);
        }

        private static int CountProcessesWithCommandLine(string marker)
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT CommandLine FROM Win32_Process WHERE Name = 'ping.exe' OR Name = 'cmd.exe'");
            var count = 0;
            foreach (System.Management.ManagementObject mo in searcher.Get())
            {
                if ((mo["CommandLine"] as string)?.Contains(marker) == true)
                    count++;
            }
            return count;
        }
    }
}
