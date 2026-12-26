using System;
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    /// <summary>
    ///     The only process started here is a hidden command prompt that waits. It is stopped by the test.
    /// </summary>
    [TestClass]
    public class StartedProcessTests
    {
        [TestMethod]
        public void ProcessWithTheSameIdAndAnotherStartTime_IsNotTheStartedProcess()
        {
            // The id of this test host stands in for an id that Windows gave to a new process
            using var current = Process.GetCurrentProcess();
            var stale = new StartedProcess(current.Id, current.StartTime.AddSeconds(-5));

            Assert.IsFalse(stale.IsAlive());
            using (var opened = stale.Open())
                Assert.IsNull(opened);
            // Stops nothing. A wrong match would try to stop the process tree of the test host
            stale.KillTree();

            Assert.IsTrue(new StartedProcess(current.Id, current.StartTime).IsAlive());
        }

        [TestMethod]
        public void KillTree_StopsTheStartedProcess_AndIsHarmlessAfterItEnded()
        {
            using var process = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1 >nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            var started = StartedProcess.From(process);
            Assert.IsTrue(started.IsAlive());

            started.KillTree();

            Assert.IsTrue(process.WaitForExit(5000));
            Assert.IsFalse(started.IsAlive());
            started.KillTree();
            StartedProcess.KillTree(process);
        }
    }
}
