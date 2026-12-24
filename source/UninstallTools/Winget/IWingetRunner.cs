using System;
using System.Collections.Generic;

namespace UninstallTools.Winget
{
    /// <summary>
    ///     Runs winget.exe with a list of arguments. Exists so that code using winget can be tested without starting it.
    /// </summary>
    public interface IWingetRunner
    {
        /// <summary>
        ///     Run winget with the given arguments and wait for it to exit or for the timeout to pass.
        ///     When the timeout passes, the process and its children are stopped and TimedOut is set.
        /// </summary>
        /// <exception cref="System.IO.FileNotFoundException">winget.exe could not be found.</exception>
        WingetRunResult Run(IReadOnlyList<string> args, TimeSpan timeout);
    }

    /// <summary>
    ///     Outcome of one winget run. ExitCode is the raw process exit code (a negative number for HRESULT values).
    ///     OutputIncomplete is set when the output streams did not close in time, so StdOut or StdErr can be cut short.
    /// </summary>
    public sealed record WingetRunResult(int ExitCode, string StdOut, string StdErr, bool TimedOut, bool OutputIncomplete = false);
}
