/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using Klocman;
using StoreApps;
using Microsoft.Win32.Interop;

namespace StoreAppHelper
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            var command = HelperCommand.Parse(args);
            if (command.Verb == HelperVerb.Invalid)
            {
                Console.Error.WriteLine(command.Problem);
                return (int)ResultWin32.ERROR_BAD_ARGUMENTS;
            }

            HelperTools.SetupEncoding();

            switch (command.Verb)
            {
                case HelperVerb.Query:
                    return RunQuery(command);
                case HelperVerb.LegacyQuery:
                    return RunLegacyQuery();
                case HelperVerb.LegacyUninstall:
                    return RunLegacyUninstall(command.FullName);
                default:
                    return (int)ResultWin32.ERROR_BAD_ARGUMENTS;
            }
        }

        private static int RunQuery(HelperCommand command)
        {
            try
            {
                var packages = new WinRtPackageCatalog().ListPackages(command.Scope, command.IncludeComponents);
                foreach (var package in packages)
                    Console.WriteLine(StoreAppProtocol.WritePackage(package));
                return (int)ResultWin32.ERROR_SUCCESS;
            }
            catch (Exception ex)
            {
                LogWriter.WriteExceptionToLog(ex);
                var code = ex is UnauthorizedAccessException ? (int)ResultWin32.ERROR_ACCESS_DENIED
                    : ex is NotSupportedException ? (int)ResultWin32.ERROR_NOT_SUPPORTED
                    : ex is IOException ? (int)HelperTools.ExtractHrefCode(ex)
                    : (int)ResultWin32.ERROR_FUNCTION_FAILED;
                var kind = ex is UnauthorizedAccessException ? "AccessDenied" : ex is NotSupportedException ? "NotSupported" : "Failed";
                Console.WriteLine(StoreAppProtocol.WriteError(
                    new ProtocolError(StoreAppProtocol.FormatHResult(code), ex.Message, kind)));
                return code;
            }
        }

        private static int RunLegacyQuery()
        {
            try
            {
                var result = AppManager.QueryApps(new WinRtPackageCatalog());
                foreach (var app in result)
                    Console.WriteLine(LegacyAppFormat.Format(app));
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
        }

        private static int RunLegacyUninstall(string fullName)
        {
            try
            {
                AppManager.UninstallApp(fullName);
                return (int)ResultWin32.ERROR_SUCCESS;
            }
            catch (IOException ex)
            {
                return (int)HelperTools.ExtractHrefCode(ex);
            }
            catch (Exception ex)
            {
                LogWriter.WriteExceptionToLog(ex);
                return (int)ResultWin32.ERROR_FUNCTION_FAILED;
            }
        }
    }
}
