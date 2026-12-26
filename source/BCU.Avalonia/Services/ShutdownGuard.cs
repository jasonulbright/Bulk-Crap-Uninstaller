using System;
using System.Threading;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     Ends the process when it stays alive after the main window closed. The normal end is the return of the
    ///     message loop in <c>Program.Main</c>. That return can wait a long time (seen with a UI Automation client
    ///     attached in a session with no desktop), and the end of the process can wait on a foreground thread of a
    ///     scan. The guard runs on a background thread, so it never keeps the process alive.
    /// </summary>
    public sealed class ShutdownGuard
    {
        /// <summary>The time that the normal end has before the guard ends the process.</summary>
        public static readonly TimeSpan DefaultGrace = TimeSpan.FromSeconds(3);

        private readonly TimeSpan _grace;
        private readonly Action _exit;
        private readonly Action _kill;
        private int _started;

        /// <param name="grace">The time for the normal end, and after it the time for <paramref name="exit" />.</param>
        /// <param name="exit">Ends the process in the normal way, with the exit handlers.</param>
        /// <param name="kill">Ends the process at once. It runs only when <paramref name="exit" /> does not return in time.</param>
        public ShutdownGuard(TimeSpan grace, Action exit, Action kill)
        {
            _grace = grace;
            _exit = exit ?? throw new ArgumentNullException(nameof(exit));
            _kill = kill ?? throw new ArgumentNullException(nameof(kill));
        }

        /// <summary>The guard of the application: <c>Environment.Exit</c>, and then the end of the process without exit handlers.</summary>
        public static ShutdownGuard ForProcess(int exitCode)
        {
            return new ShutdownGuard(DefaultGrace, () => Environment.Exit(exitCode), () => System.Diagnostics.Process.GetCurrentProcess().Kill());
        }

        /// <summary>True after the first call of <see cref="Start" />.</summary>
        public bool IsStarted => Volatile.Read(ref _started) != 0;

        /// <summary>
        ///     Starts the wait. Call it when the main window has closed. A second call does nothing. The returned
        ///     thread is a background thread: when the process ends in the normal way first, the guard ends with it.
        /// </summary>
        public Thread? Start()
        {
            if (Interlocked.Exchange(ref _started, 1) != 0) return null;

            var thread = new Thread(Run) { IsBackground = true, Name = "Shutdown guard" };
            thread.Start();
            return thread;
        }

        private void Run()
        {
            Thread.Sleep(_grace);

            // The exit can wait too, on an exit handler or on a foreground thread. It gets the same time.
            var exit = new Thread(() => _exit()) { IsBackground = true, Name = "Shutdown guard exit" };
            exit.Start();
            if (!exit.Join(_grace)) _kill();
        }
    }
}
