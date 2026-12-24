using BulkCrapUninstaller.Properties;
using Klocman.Localising;

namespace BulkCrapUninstaller.Forms;

public enum AppColorMode
{
    [LocalisedName(typeof(Localisable), nameof(Localisable.AppColorMode_System))] System = 0,
    [LocalisedName(typeof(Localisable), nameof(Localisable.AppColorMode_Light))] Light,
    [LocalisedName(typeof(Localisable), nameof(Localisable.AppColorMode_Dark))] Dark
}
