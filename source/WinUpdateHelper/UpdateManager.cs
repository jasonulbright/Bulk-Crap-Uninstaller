/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Klocman;

namespace WinUpdateHelper
{
    internal static class UpdateManager
    {
        // Values of the WUApiLib OperationResultCode enumeration.
        private enum OperationResultCode
        {
            NotStarted = 0,
            InProgress = 1,
            Succeeded = 2,
            SucceededWithErrors = 3,
            Failed = 4,
            Aborted = 5
        }

        // The Windows Update Agent API is used through late binding, so no interop assembly is required at build time.
        private static dynamic CreateComObject(string progId)
        {
            var type = Type.GetTypeFromProgID(progId, true);
            return Activator.CreateInstance(type);
        }

        private static List<dynamic> ToList(dynamic collection)
        {
            var result = new List<dynamic>();
            foreach (dynamic item in collection)
                result.Add(item);
            return result;
        }

        public static void UninstallUpdate(string updateId)
        {
            Console.WriteLine("Scanning updates...");
            var wuaSession = CreateComObject("Microsoft.Update.Session");
            var wuaSearcher = wuaSession.CreateUpdateSearcher();
            var wuaSearch =
                wuaSearcher.Search($"Type='Software' and IsInstalled=1 and UpdateID='{updateId}' and IsPresent=1");
            List<dynamic> updates = ToList(wuaSearch.Updates);
            if (!updates.Any())
                throw new ArgumentException("Selected update was not found");
            var uninstallable = updates.Where(x => (bool)x.IsUninstallable).ToList();
            if (!uninstallable.Any())
                throw new ArgumentException("Selected update is not uninstallable");

            var wuaInstaller = wuaSession.CreateUpdateInstaller();
            wuaInstaller.Updates = CreateComObject("Microsoft.Update.UpdateColl");
            foreach (var update in uninstallable)
                wuaInstaller.Updates.Add(update);

            Console.WriteLine("Uninstalling " + string.Join("; ", uninstallable.Select(x => (string)x.Title)) + "...");
            WaitForInstallerBusy(wuaInstaller);
            var result = wuaInstaller.Uninstall();
            WaitForInstallerBusy(wuaInstaller);

            switch ((OperationResultCode)(int)result.ResultCode)
            {
                case OperationResultCode.NotStarted:
                    throw new ArgumentException("Selected update is not uninstallable");
                case OperationResultCode.InProgress:
                    break;
                case OperationResultCode.Succeeded:
                    break;
                case OperationResultCode.SucceededWithErrors:
                    break;
                case OperationResultCode.Failed:
                    throw new COMException("Selected update is not uninstallable", (int)result.HResult);
                case OperationResultCode.Aborted:
                    throw new OperationCanceledException("Selected update is not uninstallable");
            }
            Console.WriteLine("Uninstall successful");
        }

        private static void WaitForInstallerBusy(dynamic wuaInstaller)
        {
            var count = 0;
            // Wait for some seconds
            while ((bool)wuaInstaller.IsBusy && count++ < 30) Thread.Sleep(250);
            if (count >= 20)
                throw new TimeoutException("Update installer is busy");
        }

        public static void WriteUpdateList()
        {
            var wuaSession = CreateComObject("Microsoft.Update.Session");
            var wuaSearcher = wuaSession.CreateUpdateSearcher();
            var wuaSearch = wuaSearcher.Search("IsInstalled=1 and IsPresent=1 and Type='Software'");
            List<dynamic> updates = ToList(wuaSearch.Updates);
            
            foreach (var update in updates)
            {
                var id = update.Identity;

                var result = HelperTools.KeyValueListToConsoleOutput(new List<KeyValuePair<string, object>>
                {
                    new("UpdateID", (object)id.UpdateID),
                    new("RevisionNumber", (object)id.RevisionNumber),

                    new("Title", (object)update.Title),
                    new("IsUninstallable", (object)update.IsUninstallable),

                    new("SupportUrl", (object)update.SupportUrl),

                    new("MinDownloadSize", (object)update.MinDownloadSize),
                    new("MaxDownloadSize", (object)update.MaxDownloadSize),
                    new("LastDeploymentChangeTime", (object)update.LastDeploymentChangeTime)
                });

                Console.WriteLine(result);
            }
        }
    }
}