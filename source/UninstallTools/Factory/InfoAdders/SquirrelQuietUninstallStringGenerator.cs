/*
    Apache License Version 2.0
*/

namespace UninstallTools.Factory.InfoAdders
{
    public class SquirrelQuietUninstallStringGenerator : IMissingInfoAdder
    {
        public void AddMissingInformation(ApplicationUninstallerEntry target)
        {
            // Squirrel registers its own quiet command. A registered command is kept
            if (target.UninstallerKind != UninstallerType.Squirrel || target.QuietUninstallPossible
                || string.IsNullOrEmpty(target.UninstallString))
                return;

            if (!UninstallToolsGlobalConfig.QuietAutomatization)
                return;

            var quietCommand = SquirrelUninstaller.GetQuietCommand(target.UninstallString);
            if (quietCommand != null)
                target.QuietUninstallString = quietCommand;
        }

        public string[] RequiredValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.UninstallString),
            nameof(ApplicationUninstallerEntry.UninstallerKind)
        };

        public bool RequiresAllValues { get; } = true;
        public bool AlwaysRun { get; } = true;

        public string[] CanProduceValueNames { get; } = {
            nameof(ApplicationUninstallerEntry.QuietUninstallString)
        };

        public InfoAdderPriority Priority { get; } = InfoAdderPriority.Normal;
    }
}
