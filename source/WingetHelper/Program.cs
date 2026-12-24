using System;
using System.IO;
using System.Runtime.InteropServices;
using Klocman;
using Microsoft.Win32.Interop;
using UninstallTools.Winget;

namespace WingetHelper
{
    internal static class Program
    {
        /// <summary>
        ///     WingetHelper.exe /query [/available]
        ///     Writes one JSON line per installed package. /available also looks in the winget sources, which needs
        ///     the network, to add the package id, the source and the newest version.
        /// </summary>
        private static int Main(string[] args)
        {
            HelperTools.SetupEncoding();

            if (args.Length == 0 || !string.Equals(args[0], "/query", StringComparison.OrdinalIgnoreCase)
                || args.Length > 2 || (args.Length == 2 && !string.Equals(args[1], "/available", StringComparison.OrdinalIgnoreCase)))
                return (int)ResultWin32.ERROR_BAD_ARGUMENTS;

            var includeAvailable = args.Length == 2;
            try
            {
                var errors = new System.Collections.Generic.List<(string Code, string Message)>();
                var packages = PackageReader.Read(includeAvailable, (code, message) => errors.Add((code, message)));

                foreach (var package in packages)
                    WingetHelperProtocol.WritePackage(Console.Out, package);
                foreach (var (code, message) in errors)
                    WingetHelperProtocol.WriteError(Console.Out, code, message);

                return (int)ResultWin32.ERROR_SUCCESS;
            }
            catch (COMException ex)
            {
                WingetHelperProtocol.WriteError(Console.Out, "0x" + ex.HResult.ToString("X8"), ex.Message);
                return (int)ResultWin32.ERROR_SUCCESS;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return (int)ResultWin32.ERROR_FUNCTION_FAILED;
            }
        }
    }
}
