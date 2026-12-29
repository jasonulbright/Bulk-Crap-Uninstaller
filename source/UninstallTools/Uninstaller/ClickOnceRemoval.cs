using System;
using System.IO;
using Klocman.Tools;

namespace UninstallTools.Uninstaller
{
    internal static class ClickOnceRemoval
    {
        internal static bool IsMaintenanceCommand(string command)
        {
            if (!ProcessStartCommand.TryParse(command, out var start) ||
                !string.Equals(Path.GetFileNameWithoutExtension(start.FileName), "rundll32", StringComparison.OrdinalIgnoreCase) ||
                (Path.HasExtension(start.FileName) && !string.Equals(Path.GetExtension(start.FileName), ".exe", StringComparison.OrdinalIgnoreCase)))
                return false;

            var parts = start.Arguments.Split(',', 2);
            if (parts.Length != 2 || !string.Equals(Path.GetFileName(parts[0].Trim().Trim('"')), "dfshim.dll", StringComparison.OrdinalIgnoreCase))
                return false;

            var verb = parts[1].TrimStart().Split((char[])null, 2, StringSplitOptions.RemoveEmptyEntries);
            return verb.Length > 0 && verb[0].Equals("ShArpMaintain", StringComparison.OrdinalIgnoreCase);
        }

        // The launcher can exit successfully before the deployment service removes the user's registration.
        internal static bool Verify(ApplicationUninstallerEntry entry, Func<ApplicationUninstallerEntry, bool> keyExists,
            Action<int> sleep)
        {
            if (string.IsNullOrWhiteSpace(entry.RegistryPath))
                return false;

            for (var attempt = 0; attempt < 12; attempt++)
            {
                if (!keyExists(entry))
                    return true;
                sleep(250);
            }

            return !keyExists(entry);
        }
    }
}
