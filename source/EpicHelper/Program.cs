/*
    Apache License Version 2.0
*/

using System;
using System.Text;
using UninstallTools.Uninstaller;

namespace EpicHelper
{
    internal static class Program
    {
        /// <summary>
        ///     Commands:
        ///     remove [/silent] GameId   Delete the folder of a game of the Epic Games launcher, and then its record.
        ///
        ///     Exit codes:
        ///     0     The game was removed.
        ///     3200  The removal was refused. Nothing was deleted. The reason is written to standard error.
        ///     3201  Some files of the game could not be deleted. The record of the launcher was kept.
        ///     3202  The folder was deleted, and the record of the launcher could not be removed.
        ///     87    The arguments are wrong.
        /// </summary>
        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch (System.IO.IOException)
            {
                // The output keeps its encoding
            }

            string id = null;
            var remove = false;
            foreach (var arg in args)
            {
                if (arg.Equals("remove", StringComparison.OrdinalIgnoreCase) || arg.Equals("r", StringComparison.OrdinalIgnoreCase))
                    remove = true;
                else if (arg.Equals("/silent", StringComparison.OrdinalIgnoreCase) || arg.Equals("/s", StringComparison.OrdinalIgnoreCase))
                    continue;
                else if (id == null)
                    id = arg;
                else
                    remove = false;
            }

            if (!remove || string.IsNullOrWhiteSpace(id))
            {
                Console.Error.WriteLine("Usage: EpicHelper.exe remove [/silent] <game id>");
                return 87;
            }

            return EpicGamesRemoval.Remove(id, Console.Error);
        }
    }
}
