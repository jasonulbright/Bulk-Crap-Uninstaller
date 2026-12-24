using System;
using System.IO;
using Klocman.Forms.Tools;

namespace UninstallTools
{
    /// <summary>
    ///     Destination for non-fatal errors that the library catches and continues from.
    ///     Implementations must be thread safe, scans report from worker threads.
    /// </summary>
    public interface IErrorReporter
    {
        void Report(Exception ex);
    }

    /// <summary>
    ///     Shows a modal dialog for every error. Only for graphical applications.
    /// </summary>
    public sealed class DialogErrorReporter : IErrorReporter
    {
        /// <summary>
        ///     Opens the dialog. Tests replace it, so that a test process never opens a window.
        /// </summary>
        internal static Action<Exception> ShowDialog { get; set; } = PremadeDialogs.GenericError;

        public void Report(Exception ex) => ShowDialog(ex);
    }

    /// <summary>
    ///     Writes one line per error to a text writer, never opens a window.
    /// </summary>
    public sealed class TextWriterErrorReporter : IErrorReporter
    {
        private readonly TextWriter _writer;
        private readonly bool _includeDetails;
        private readonly object _lock = new();

        /// <param name="writer">Usually standard error.</param>
        /// <param name="includeDetails">Write the full exception (type, stack trace, inner exceptions).</param>
        public TextWriterErrorReporter(TextWriter writer, bool includeDetails = false)
        {
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            _includeDetails = includeDetails;
        }

        public void Report(Exception ex)
        {
            if (ex == null)
                return;

            var text = _includeDetails
                ? "Warning: " + ex
                : "Warning: " + ex.GetType().Name + ": " + ex.Message;

            lock (_lock)
                _writer.WriteLine(text);
        }
    }
}
