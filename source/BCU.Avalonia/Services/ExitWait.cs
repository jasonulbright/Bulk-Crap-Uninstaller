using System;
using System.Diagnostics;
using System.Threading;

namespace BCU.AvaloniaUI.Services
{
    /// <summary>
    ///     The wait of <c>Program.Main</c> for work that is still running when the message loop has returned. It
    ///     follows the real state of the worker (the task of the uninstall service), not a flag of the window, so a
    ///     flag that stays set with no task never keeps the process alive. A hard cap ends the wait in the end.
    /// </summary>
    public static class ExitWait
    {
        /// <summary>
        ///     The longest wait. It is long on purpose: an uninstall that really runs must never be cut off by a short
        ///     cap. The cap only stops a task that does not return at all.
        /// </summary>
        public static readonly TimeSpan DefaultCap = TimeSpan.FromMinutes(10);

        /// <summary>How often the wait looks at the worker again.</summary>
        public static readonly TimeSpan DefaultPoll = TimeSpan.FromMilliseconds(250);

        /// <summary>Waits while <paramref name="isWorkRunning" /> is true. True when the work ended, false when the cap ended the wait.</summary>
        /// <param name="isWorkRunning">True while an uninstall or a removal of leftovers really runs. Null means no work.</param>
        /// <param name="cap">The longest wait.</param>
        /// <param name="poll">The time between two looks at the worker.</param>
        /// <param name="sleep">Sleeps for a time. The default is <see cref="Thread.Sleep(TimeSpan)" />.</param>
        /// <param name="log">Receives a line when the cap ended the wait, so the end is never silent.</param>
        public static bool Wait(Func<bool>? isWorkRunning, TimeSpan cap, TimeSpan poll, Action<TimeSpan>? sleep = null,
            Action<string>? log = null)
        {
            if (isWorkRunning == null || !isWorkRunning()) return true;

            sleep ??= Thread.Sleep;
            var clock = Stopwatch.StartNew();
            while (isWorkRunning())
            {
                if (clock.Elapsed >= cap)
                {
                    log?.Invoke(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "The uninstall work did not return in {0} minutes. The process ends now.", cap.TotalMinutes));
                    return false;
                }
                sleep(poll);
            }
            return true;
        }
    }
}
