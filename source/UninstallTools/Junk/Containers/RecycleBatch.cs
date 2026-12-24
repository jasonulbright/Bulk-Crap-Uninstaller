using System;
using System.Collections.Generic;

namespace UninstallTools.Junk.Containers
{
    /// <summary>
    ///     Keeps a running total of the size sent to the Recycle Bin of each drive during one delete run.
    ///     The shell purges the oldest items of a bin that grows past its capacity, so each item that fits
    ///     alone can still make earlier items of the same run vanish. An item that would push the total over
    ///     the capacity is refused. A run is delimited by <see cref="Begin" /> and the disposal of its result,
    ///     and applies to the calling thread.
    /// </summary>
    public sealed class RecycleBatch : IDisposable
    {
        [ThreadStatic] private static RecycleBatch _current;

        private readonly RecycleBatch _previous;
        private readonly Dictionary<string, long> _totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        internal RecycleBatch()
        {
            _previous = _current;
        }

        internal static RecycleBatch Current => _current;

        public static RecycleBatch Begin()
        {
            var batch = new RecycleBatch();
            _current = batch;
            return batch;
        }

        public void Dispose()
        {
            if (ReferenceEquals(_current, this))
                _current = _previous;
        }

        /// <summary>
        ///     Add the item to the total of its drive. Returns false, without adding, if the total would pass the capacity.
        /// </summary>
        internal bool TryAdd(string volume, long size, long capacity)
        {
            volume ??= string.Empty;
            _totals.TryGetValue(volume, out var total);
            if (total + size > capacity)
                return false;

            _totals[volume] = total + size;
            return true;
        }
    }
}
