using Klocman.Forms.Tools;
using UninstallTools.Properties;

namespace UninstallTools.Uninstaller;

/// <summary>
/// Thrown when there are no usable ways of uninstalling an application entry.
/// </summary>
/// <inheritdoc />
public sealed class NoWayToUninstallException(string message) : PremadeDialogs.NotSendableException(message)
{
    public NoWayToUninstallException() : this(Localisation.UninstallError_Nowaytouninstall)
    {
    }
}
