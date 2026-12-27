using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     Safe use of the headless session in a test. The Dispatch method of the session completes its task on the
    ///     dispatch thread of the session. A test that awaits it then continues on that thread. When the test then
    ///     fails, the test framework runs the class cleanup in that continuation, and the Dispose method of the
    ///     session waits for the dispatch thread: the thread waits for itself and the test host never exits. These
    ///     helpers keep the failure away from the dispatch thread and leave it as a normal test failure.
    /// </summary>
    internal static class HeadlessSessionExtensions
    {
        /// <summary>
        ///     Runs the action on the dispatch thread of the session. A failure of the action (for example a failed
        ///     assertion) is caught there and thrown again on a thread of the pool, after the dispatch thread is free.
        /// </summary>
        public static async Task DispatchSafe(this HeadlessUnitTestSession session, Action action, CancellationToken cancellationToken)
        {
            ExceptionDispatchInfo? failure = null;
            await session.Dispatch(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                }
            }, cancellationToken).ConfigureAwait(false);

            // The code after this line runs on a thread of the pool, not on the dispatch thread
            await Task.Run(static () => { }).ConfigureAwait(false);
            failure?.Throw();
        }

        /// <summary>Disposes the session on a thread of the pool and fails when it does not finish in the time.</summary>
        public static void DisposeWithin(this HeadlessUnitTestSession session, TimeSpan timeout)
        {
            var dispose = Task.Run(session.Dispose);
            try
            {
                // A fault is thrown as the inner exception; a timeout is a TimeoutException.
                // After a timeout the Dispose task keeps running on the pool.
                dispose.WaitAsync(timeout).GetAwaiter().GetResult();
            }
            catch (TimeoutException)
            {
                throw new TimeoutException("The headless session did not stop in " + timeout + ".");
            }
        }
    }
}
