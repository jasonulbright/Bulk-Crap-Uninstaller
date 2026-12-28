using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace BCU_console
{
    /// <summary>
    ///     --elevate: a command that needs administrator rights, started without them, starts an elevated copy of
    ///     the program (the user answers the Windows prompt) and returns its exit code. The right-click menu uses it.
    /// </summary>
    internal static class Elevation
    {
        /// <summary>The Windows error "The operation was canceled by the user", from a declined elevation prompt.</summary>
        private const int ErrorCancelled = 1223;

        /// <summary>
        ///     The arguments of the elevated copy: the same arguments without --elevate, and with --pause, because the
        ///     copy has its own window that would close at once when the command ends.
        /// </summary>
        public static List<string> ForElevatedCopy(IEnumerable<string> args)
        {
            var result = args.Where(x => !x.Equals("--elevate", StringComparison.OrdinalIgnoreCase)).ToList();
            if (!result.Any(x => x.Equals("--pause", StringComparison.OrdinalIgnoreCase)))
                result.Add("--pause");
            return result;
        }

        /// <summary>One argument, quoted so that Windows splits the command line back into the same argument.</summary>
        public static string QuoteArgument(string argument)
        {
            if (argument.Length > 0 && argument.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0)
                return argument;

            var builder = new StringBuilder("\"");
            var backslashes = 0;
            foreach (var c in argument)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                if (c == '"')
                    builder.Append('\\', backslashes * 2 + 1).Append('"');
                else
                    builder.Append('\\', backslashes).Append(c);
                backslashes = 0;
            }
            // Backslashes before the closing quote would escape it
            builder.Append('\\', backslashes * 2).Append('"');
            return builder.ToString();
        }

        public static string BuildCommandLine(IEnumerable<string> args) => string.Join(" ", args.Select(QuoteArgument));

        /// <summary>Starts the elevated copy and waits for it. Returns its exit code, or 1223 when the prompt was declined.</summary>
        public static int Relaunch(string[] args, out bool started)
        {
            started = false;
            var file = Environment.ProcessPath;
            var arguments = ForElevatedCopy(args).ToList();
            // "dotnet BCU-console.dll": the copy needs the program as its first argument
            if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(file), "dotnet", StringComparison.OrdinalIgnoreCase))
                arguments.Insert(0, System.Reflection.Assembly.GetExecutingAssembly().Location);

            try
            {
                using var process = Process.Start(new ProcessStartInfo
                {
                    FileName = file,
                    Arguments = BuildCommandLine(arguments),
                    UseShellExecute = true,
                    Verb = "runas"
                });
                if (process == null)
                {
                    Console.Error.WriteLine("Error: The elevated copy did not start. Nothing was changed.");
                    return ExitCodes.UnexpectedError;
                }
                started = true;
                process.WaitForExit();
                return process.ExitCode;
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                Console.Error.WriteLine("Error: The administrator prompt was declined. Nothing was changed.");
                return ExitCodes.Cancelled;
            }
            catch (Exception ex)
            {
                // Any other failure: the window of this process must show it and wait, because no copy shows it
                Console.Error.WriteLine("Error: The elevated copy could not be started: " + ex.Message + " Nothing was changed.");
                return ExitCodes.UnexpectedError;
            }
        }
    }
}
