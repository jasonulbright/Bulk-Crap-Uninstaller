using UninstallTools.Winget;

namespace UninstallTools.Factory.InfoAdders
{
    /// <summary>
    ///     Records the winget product code of entries whose uninstall command is the one registered by winget.
    /// </summary>
    public class WingetProductCodeAdder : IMissingInfoAdder
    {
        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            if (WingetUninstallString.TryGetProductCode(target.UninstallString, out var code) ||
                WingetUninstallString.TryGetProductCode(target.QuietUninstallString, out code))
            {
                target.WingetProductCode = code;
            }
        }

        public string[] RequiredValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.UninstallString),
            nameof(ApplicationUninstallerEntry.QuietUninstallString)
        };
        public bool RequiresAllValues { get; } = false;
        public bool AlwaysRun { get; } = false;

        public string[] CanProduceValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.WingetProductCode)
        };

        public InfoAdderPriority Priority { get; } = InfoAdderPriority.Normal;
    }
}
