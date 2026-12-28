/*
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Text;
using System.Threading;
using UninstallTools.Uninstaller;

namespace EpicHelper
{
    internal static class Program
    {
        internal const string MutexName = @"Global\BcuEpicHelper";

        /// <summary>How long a removal waits for another removal. The tests shorten it.</summary>
        internal static TimeSpan MutexWait { get; set; } = TimeSpan.FromSeconds(60);
        internal static string MutexNameInUse { get; set; } = MutexName;

        /// <summary>
        ///     Command (fixed positions, nothing else is accepted):
        ///     remove GameId [/silent]   Delete the folder of a game of the Epic Games launcher, and then its record.
        ///
        ///     Exit codes:
        ///     0     The game was removed.
        ///     3200  The removal was refused, another removal runs, or an unexpected error stopped it before the first delete. Nothing was deleted. The reason is written to standard error.
        ///     3201  Some files of the game could not be deleted. The record was kept.
        ///     3202  The folder was deleted, and the record of the launcher could not be removed.
        ///     87    The arguments are wrong.
        /// </summary>
        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch (IOException)
            {
                // The output keeps its encoding
            }

            return Run(args, Console.Error);
        }

        internal static int Run(string[] args, TextWriter log) => Run(args, log, id => EpicGamesRemoval.Remove(id, log));

        internal static int Run(string[] args, TextWriter log, Func<string, int> remove)
        {
            // "remove", the id, and an optional "/silent". An id such as "remove" or "/s" is the id, never a verb.
            var valid = args != null && (args.Length == 2 || (args.Length == 3 && args[2].Equals("/silent", StringComparison.OrdinalIgnoreCase)))
                        && args[0].Equals("remove", StringComparison.OrdinalIgnoreCase);
            if (!valid || !UninstallTools.Factory.EpicGamesIdCheck.IsValid(args[1]))
            {
                log.WriteLine("Usage: EpicHelper.exe remove <game id> [/silent]. The id has letters, digits, '_', '.' and '-' only.");
                return 87;
            }

            try
            {
                // Two removals change the same list of installations, so one runs after the other
                using var mutex = new Mutex(false, MutexNameInUse);
                var owned = false;
                try
                {
                    try
                    {
                        owned = mutex.WaitOne(MutexWait);
                    }
                    catch (AbandonedMutexException)
                    {
                        owned = true;
                    }

                    if (!owned)
                    {
                        log.WriteLine("Another removal of an Epic Games game runs. Nothing was deleted. Try again later.");
                        return EpicGamesRemoval.ExitRefused;
                    }

                    return remove(args[1]);
                }
                finally
                {
                    if (owned)
                        mutex.ReleaseMutex();
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.WriteLine("The removal stopped because of an unexpected error: " + ex.Message);
                return EpicGamesRemoval.ExitRefused;
            }
        }
    }
}
