using System.Windows.Forms;

namespace FlowBridge.UI;

/// <summary>
/// Builds the tray context menu. Extracted as a factory so the wiring
/// (Exit item → shutdown callback) is testable without a message pump.
/// </summary>
public static class TrayMenuFactory
{
    public const string ExitItemText = "Exit";

    public static ContextMenuStrip Create(Action onExit)
    {
        ArgumentNullException.ThrowIfNull(onExit);

        var menu = new ContextMenuStrip();
        var exitItem = new ToolStripMenuItem(ExitItemText);
        exitItem.Click += (_, _) => onExit();
        menu.Items.Add(exitItem);
        return menu;
    }
}
