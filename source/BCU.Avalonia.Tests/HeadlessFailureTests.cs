using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Headless;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     A failed assertion inside a headless test must end as a normal failure. It once held the test host: the
    ///     failure completed the dispatch task on the dispatch thread, the class cleanup ran there and waited for
    ///     the thread. These tests start a nested session and a nested failing run, so the suite has no failing test.
    /// </summary>
    public partial class MainWindowHeadlessTests
    {
        [TestMethod]
        public async Task A_failed_assertion_in_the_right_to_left_helper_returns_and_restores_the_culture()
        {
            var previous = CultureInfo.DefaultThreadCurrentUICulture;
            var windowCount = 0;

            var failure = await Assert.ThrowsExactlyAsync<AssertFailedException>(() => InCulture("ar", () => RunDemo(1440, 900, (window, _, _) =>
            {
                windowCount++;
                Assert.AreEqual(Avalonia.Media.FlowDirection.RightToLeft, window.FlowDirection);
                Assert.Fail("planned failure in the right to left run");
            }))).WaitAsync(TimeSpan.FromSeconds(60));

            StringAssert.Contains(failure.Message, "planned failure");
            Assert.AreEqual(1, windowCount);
            Assert.AreEqual(previous, CultureInfo.DefaultThreadCurrentUICulture, "the culture is restored");

            // The session still runs the next test (the run closes its window in a finally)
            await RunDemo(1440, 900, (window, _, _) => Assert.AreEqual(Avalonia.Media.FlowDirection.LeftToRight, window.FlowDirection)).WaitAsync(TimeSpan.FromSeconds(60));
        }

        [TestMethod]
        public async Task A_failed_assertion_leaves_the_dispatch_thread_and_the_session_stops()
        {
            var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestApp));
            try
            {
                var dispatchThread = 0;
                Exception? failure = null;
                try
                {
                    await session.DispatchSafe(() =>
                    {
                        dispatchThread = Environment.CurrentManagedThreadId;
                        Assert.Fail("planned failure in the nested session");
                    }, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    failure = ex;
                }

                // The test continues here. On the dispatch thread the stop below would wait for itself.
                var continueThread = Environment.CurrentManagedThreadId;
                Assert.AreNotEqual(0, dispatchThread);
                Assert.AreNotEqual(dispatchThread, continueThread, "the test continues on the dispatch thread");
                Assert.IsInstanceOfType<AssertFailedException>(failure);
                StringAssert.Contains(failure!.Message, "planned failure");
            }
            finally
            {
                // The stop runs on the pool and has a limit: a fault ends as a failure and not as a held host
                session.DisposeWithin(TimeSpan.FromSeconds(30));
            }
        }
    }
}
