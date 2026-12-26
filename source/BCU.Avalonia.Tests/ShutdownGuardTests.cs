using System;
using System.Threading;
using BCU.AvaloniaUI.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>The guard that ends the process when it stays alive after the main window closed.</summary>
    [TestClass]
    public class ShutdownGuardTests
    {
        private static readonly TimeSpan Grace = TimeSpan.FromMilliseconds(100);
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

        [TestMethod]
        public void Guard_asks_for_the_exit_after_the_grace_time_and_does_not_kill_when_the_exit_returns()
        {
            using var exited = new ManualResetEventSlim();
            var kills = 0;
            var guard = new ShutdownGuard(Grace, exited.Set, () => Interlocked.Increment(ref kills));
            Assert.IsFalse(guard.IsStarted);

            var started = DateTime.UtcNow;
            var thread = guard.Start();

            Assert.IsNotNull(thread);
            Assert.IsTrue(thread!.IsBackground, "the guard must not keep the process alive");
            Assert.IsTrue(guard.IsStarted);
            Assert.IsTrue(exited.Wait(Limit), "the guard did not ask for the exit");
            Assert.IsTrue(DateTime.UtcNow - started >= Grace - TimeSpan.FromMilliseconds(20), "the guard did not wait");
            Assert.IsTrue(thread.Join(Limit));
            Assert.AreEqual(0, kills);
        }

        [TestMethod]
        public void Guard_kills_the_process_when_the_exit_does_not_return()
        {
            using var release = new ManualResetEventSlim();
            using var killed = new ManualResetEventSlim();
            var guard = new ShutdownGuard(Grace, () => release.Wait(Limit), killed.Set);

            var thread = guard.Start();

            Assert.IsTrue(killed.Wait(Limit), "the guard did not end a process whose exit waits");
            release.Set();
            Assert.IsTrue(thread!.Join(Limit));
        }

        [TestMethod]
        public void Guard_starts_one_time_only()
        {
            var exits = 0;
            using var exited = new ManualResetEventSlim();
            var guard = new ShutdownGuard(Grace, () => { Interlocked.Increment(ref exits); exited.Set(); }, () => { });

            var first = guard.Start();
            Assert.IsNull(guard.Start());
            Assert.IsTrue(exited.Wait(Limit));
            Assert.IsTrue(first!.Join(Limit));
            Thread.Sleep(Grace + Grace);
            Assert.AreEqual(1, exits);
        }

        [TestMethod]
        public void Guard_needs_both_actions()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new ShutdownGuard(Grace, null!, () => { }));
            Assert.ThrowsExactly<ArgumentNullException>(() => new ShutdownGuard(Grace, () => { }, null!));
            Assert.AreEqual(TimeSpan.FromSeconds(3), ShutdownGuard.DefaultGrace);
        }
    }
}
