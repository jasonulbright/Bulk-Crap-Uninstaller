using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace BCU.AvaloniaUI.Views
{
    /// <summary>
    ///     The content of a dialog of the window. A dialog is an overlay in the main window, and a Border has no
    ///     peer for UI Automation, so a dialog had no name and no role for a screen reader (O2). This element is
    ///     the dialog for UI Automation: a window with the title of the dialog as its name. It draws nothing and
    ///     takes the size of its child.
    /// </summary>
    public class DialogRegion : Decorator
    {
        protected override AutomationPeer OnCreateAutomationPeer() => new DialogRegionPeer(this);
    }

    /// <summary>
    ///     Avalonia has no dialog role. The role window with a name is the nearest one: a screen reader announces
    ///     the name when the focus enters it.
    /// </summary>
    internal sealed class DialogRegionPeer : ControlAutomationPeer
    {
        public DialogRegionPeer(DialogRegion owner) : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Window;

        protected override string GetClassNameCore() => nameof(DialogRegion);

        protected override bool IsControlElementCore() => true;

        protected override bool IsContentElementCore() => true;
    }
}
