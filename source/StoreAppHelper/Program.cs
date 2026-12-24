/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Security.Principal;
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
                case HelperVerb.Remove:
                    return RunRemove(command);
                case HelperVerb.Plan:
                    return RunPlan(command);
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

        private static string CurrentUserSid() => WindowsIdentity.GetCurrent().User?.Value;

        private static int RunPlan(HelperCommand command)
        {
            try
            {
                var plan = RemovalRunner.Plan(new WinRtPackageCatalog(), command.FullName, command.RemovalScope, CurrentUserSid());
                Console.WriteLine(StoreAppProtocol.WritePlan(plan));
                return plan.IsAllowed ? (int)ResultWin32.ERROR_SUCCESS : RemovalCodes.FromBlockReason(plan.Reason);
            }
            catch (Exception ex)
            {
                return ReportFailure(ex);
            }
        }

        private static int RunRemove(HelperCommand command)
        {
            try
            {
                var outcome = RemovalRunner.Run(new WinRtPackageCatalog(), new WinRtPackageRemover(), command.FullName,
                    command.RemovalScope, CurrentUserSid(), command.Timeout, command.Deprovision);
                Console.WriteLine(StoreAppProtocol.WriteOutcome(outcome));
                if (outcome.IsSuccess) return (int)ResultWin32.ERROR_SUCCESS;

                LogWriter.WriteMessageToLog($"Removal of {command.FullName} ended with {outcome.Result} {StoreAppProtocol.FormatHResult(outcome.HResult)} {outcome.ErrorText}");
                return outcome.HResult != 0 ? outcome.HResult : (int)ResultWin32.ERROR_FUNCTION_FAILED;
            }
            catch (Exception ex)
            {
                return ReportFailure(ex);
            }
        }

        private static int ReportFailure(Exception ex)
        {
            LogWriter.WriteExceptionToLog(ex);
            var code = ex is UnauthorizedAccessException ? (int)ResultWin32.ERROR_ACCESS_DENIED
                : ex.HResult != 0 ? ex.HResult : (int)ResultWin32.ERROR_FUNCTION_FAILED;
            Console.WriteLine(StoreAppProtocol.WriteError(new ProtocolError(StoreAppProtocol.FormatHResult(code), ex.Message,
                ex is UnauthorizedAccessException ? "AccessDenied" : "Failed")));
            return code;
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
            return RunRemove(HelperCommand.Parse(["remove", "--full-name", fullName, "--scope", "user"]));
        }
    }
}
