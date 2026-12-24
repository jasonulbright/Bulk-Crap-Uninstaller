using System;
using System.Collections.Generic;
using System.Linq;
using UninstallTools.Winget;

namespace BulkCrapUninstallerTests.Winget
{
    /// <summary>
    ///     Returns canned results by argument list and records every call. Never starts a process.
    /// </summary>
    internal sealed class FakeWingetRunner : IWingetRunner
    {
        private readonly List<(Func<IReadOnlyList<string>, bool> Match, WingetRunResult Result)> _rules = [];

        public List<IReadOnlyList<string>> Calls { get; } = [];

        public WingetRunResult DefaultResult { get; set; } = new(0, "", "", false);

        /// <summary>
        ///     If set, Run throws it instead of returning a result.
        /// </summary>
        public Exception Throw { get; set; }

        public FakeWingetRunner When(Func<IReadOnlyList<string>, bool> match, WingetRunResult result)
        {
            _rules.Add((match, result));
            return this;
        }

        public FakeWingetRunner WhenArgs(string[] args, WingetRunResult result) =>
            When(x => x.SequenceEqual(args), result);

        public WingetRunResult Run(IReadOnlyList<string> args, TimeSpan timeout)
        {
            Calls.Add(args.ToList());
            if (Throw != null) throw Throw;
            foreach (var (match, result) in _rules)
                if (match(args)) return result;
            return DefaultResult;
        }
    }
}
