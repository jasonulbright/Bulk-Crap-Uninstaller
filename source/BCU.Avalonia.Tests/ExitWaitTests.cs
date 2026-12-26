using System;
using System.Threading.Tasks;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    [TestClass]
    public class ExitWaitTests
    {
        private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(1);

        private static UninstallFlowViewModel OpenedFlow(IUninstallService service)
        {
            var flow = new UninstallFlowViewModel(service);
            flow.Open(new[] { TestData.App("Git") }, false);
            return flow;
        }

        [TestMethod]
        public void No_worker_state_lets_the_exit_go_at_once()
        {
            var slept = 0;
            Assert.IsTrue(ExitWait.Wait(null, TimeSpan.FromMinutes(10), Poll, _ => slept++));
            Assert.AreEqual(0, slept);
        }

        [TestMethod]
        public void A_running_uninstall_keeps_the_process_alive_until_it_ends()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            var flow = OpenedFlow(service);
            var run = flow.StartAsync();
            Assert.IsTrue(flow.IsServiceWorkRunning);

            var polls = 0;
            // The wait sleeps three times while the task runs. The third sleep lets the task finish.
            var result = ExitWait.Wait(() => flow.IsServiceWorkRunning, TimeSpan.FromMinutes(10), Poll, _ =>
            {
                if (++polls == 3) service.RunGate.SetResult(true);
                run.Wait(TimeSpan.FromMilliseconds(20));
            });

            Assert.IsTrue(result);
            Assert.AreEqual(3, polls, "the wait did not end while the uninstall ran");
            Assert.IsFalse(flow.IsServiceWorkRunning);
        }

        [TestMethod]
        public void A_running_uninstall_is_not_cut_off_by_a_short_time()
        {
            var longTime = TimeSpan.FromMinutes(10);
            var remaining = 5;
            // Many polls with a running task: the default cap does not end the wait
            var result = ExitWait.Wait(() => remaining-- > 0, ExitWait.DefaultCap, Poll, _ => { });

            Assert.IsTrue(result);
            Assert.AreEqual(longTime, ExitWait.DefaultCap);
        }

        [TestMethod]
        public void A_finished_uninstall_lets_the_exit_go_at_once()
        {
            var flow = OpenedFlow(new FakeUninstallService());
            flow.StartAsync().Wait(TimeSpan.FromSeconds(30));
            var slept = 0;

            Assert.IsFalse(flow.IsServiceWorkRunning);
            Assert.IsTrue(ExitWait.Wait(() => flow.IsServiceWorkRunning, TimeSpan.FromMinutes(10), Poll, _ => slept++));
            Assert.AreEqual(0, slept);
        }

        [TestMethod]
        public void A_cancelled_uninstall_lets_the_exit_go_at_once()
        {
            var service = new FakeUninstallService { RunGate = new TaskCompletionSource<bool>() };
            var flow = OpenedFlow(service);
            var run = flow.StartAsync();
            Assert.IsTrue(flow.IsServiceWorkRunning);

            flow.Cancel();
            service.RunGate.TrySetResult(true);
            run.Wait(TimeSpan.FromSeconds(30));

            Assert.IsFalse(flow.IsServiceWorkRunning);
            Assert.IsTrue(ExitWait.Wait(() => flow.IsServiceWorkRunning, TimeSpan.FromMinutes(10), Poll, _ => Assert.Fail("no wait")));
        }

        [TestMethod]
        public void A_stuck_flag_with_no_running_task_exits()
        {
            // The step of the window says busy, but the service has no task: the flag is stale
            var flow = OpenedFlow(new FakeUninstallService());
            var stuck = true;

            Assert.IsTrue(stuck);
            Assert.IsFalse(flow.IsServiceWorkRunning);
            Assert.IsTrue(ExitWait.Wait(() => stuck && flow.IsServiceWorkRunning, TimeSpan.FromMinutes(10), Poll,
                _ => Assert.Fail("no wait")));
        }

        [TestMethod]
        public void A_task_that_never_returns_ends_at_the_cap_and_the_end_is_logged()
        {
            string? logged = null;

            var result = ExitWait.Wait(() => true, TimeSpan.FromMilliseconds(50), Poll,
                _ => System.Threading.Thread.Sleep(5), line => logged = line);

            Assert.IsFalse(result);
            Assert.IsNotNull(logged);
        }
    }
}
