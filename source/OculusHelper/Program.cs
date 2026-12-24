/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using Klocman;
using Microsoft.Win32.Interop;

namespace OculusHelper
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0)
                return (int)ResultWin32.ERROR_BAD_ARGUMENTS;

            HelperTools.SetupEncoding();

            if (args.Length == 1 && string.Equals(args[0], @"/query", StringComparison.OrdinalIgnoreCase))
                try
                {
                    var result = OculusManager.QueryOculusApps();
                    foreach (var app in result)
                        Console.WriteLine(HelperTools.ObjectToConsoleOutput(app));
                    return (int)ResultWin32.ERROR_SUCCESS;
                }
                catch (IOException ex)
                {
                    LogWriter.WriteExceptionToLog(ex);
                    return (int)HelperTools.ExtractHrefCode(ex);
                }
                catch (Exception ex)
                {
                    LogWriter.WriteExceptionToLog(ex);
                    return (int)ResultWin32.ERROR_FUNCTION_FAILED;
                }

            if (args.Length == 2 && string.Equals(args[0], @"/uninstall", StringComparison.OrdinalIgnoreCase))
                return RunUninstall(args[1], OculusManager.RemoveApp);

            return (int)ResultWin32.ERROR_BAD_ARGUMENTS;
        }

        /// <summary>
        ///     Run the removal and return the exit code of the helper. A removal that throws never returns
        ///     ERROR_SUCCESS: the caller takes 0 as proof that the app is gone.
        /// </summary>
        internal static int RunUninstall(string canonicalName, Action<string> removeApp)
        {
            try
            {
                removeApp(canonicalName);
                return (int)ResultWin32.ERROR_SUCCESS;
            }
            catch (IOException ex)
            {
                LogWriter.WriteExceptionToLog(ex);
                var code = (int)HelperTools.ExtractHrefCode(ex);
                return code != 0 ? code : (int)ResultWin32.ERROR_INTERNAL_ERROR;
            }
            catch (ArgumentException ex)
            {
                LogWriter.WriteExceptionToLog(ex);
                return (int)ResultWin32.ERROR_BAD_ARGUMENTS;
            }
            catch (Exception ex)
            {
                LogWriter.WriteExceptionToLog(ex);
                return (int)ResultWin32.ERROR_INTERNAL_ERROR;
            }
        }
    }
}