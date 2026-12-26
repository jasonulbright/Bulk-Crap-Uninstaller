using System;

namespace BCU.AvaloniaUI.ViewModels
{
    /// <summary>
    ///     Lets one progress report of a scan through in each interval. The status text is a live region of the
    ///     window, so each text that reaches it is an event for a screen reader or another UI Automation client,
    ///     and such a client answers each event on the UI thread. A scan reports for each step of each source.
    /// </summary>
    internal sealed class ProgressThrottle
    {
        private readonly TimeSpan _interval;
        private long _last;
        private bool _hasLast;

        public ProgressThrottle(TimeSpan interval)
        {
            _interval = interval;
        }

        /// <summary>True when the report at <paramref name="nowMilliseconds" /> is to be shown. The first report always is.</summary>
        public bool ShouldShow(long nowMilliseconds)
        {
            if (_hasLast && nowMilliseconds - _last < _interval.TotalMilliseconds) return false;
            _hasLast = true;
            _last = nowMilliseconds;
            return true;
        }
    }
}
