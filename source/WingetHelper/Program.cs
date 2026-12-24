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
        ///     WingetHelper.exe /query    Writes one JSON line per installed package. Needs no network.
        ///     WingetHelper.exe /sources  Writes one JSON line per installed package that a winget source has,
        ///                                with the package id, the source and the newest version. Needs the network.
        ///     The two are separate so that a slow source cannot lose the installed list.
        /// </summary>
        private static int Main(string[] args)
        {
            HelperTools.SetupEncoding();

            var query = args.Length == 1 && string.Equals(args[0], "/query", StringComparison.OrdinalIgnoreCase);
            var sources = args.Length == 1 && string.Equals(args[0], "/sources", StringComparison.OrdinalIgnoreCase);
            if (!query && !sources)
                return (int)ResultWin32.ERROR_BAD_ARGUMENTS;

            try
            {
                if (query)
                {
                    foreach (var package in PackageReader.ReadInstalled())
                        WingetHelperProtocol.WritePackage(Console.Out, package);
                }
                else
                {
                    foreach (var source in PackageReader.ReadSources())
                        WingetHelperProtocol.WriteSource(Console.Out, source);
                }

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
