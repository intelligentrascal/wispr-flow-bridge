using System.Windows.Forms;

namespace FlowBridge.UI;

/// <summary>
/// Builds the tray context menu. Extracted as a factory so the wiring
/// (Start-with-Windows toggle, Exit item → shutdown callback) is testable
/// without a message pump.
/// </summary>
public static class TrayMenuFactory
{
    public const string StartWithWindowsItemText = "Start with Windows";
    public const string ExitItemText = "Exit";

    /// <param name="onToggleAutoStart">Called with the new desired state when the toggle is clicked.</param>
    /// <param name="autoStartEnabled">Initial checked state of the toggle.</param>
    public static ContextMenuStrip Create(Action onExit, Action<bool> onToggleAutoStart, bool autoStartEnabled)
    {
        ArgumentNullException.ThrowIfNull(onExit);
        ArgumentNullException.ThrowIfNull(onToggleAutoStart);

        var menu = new ContextMenuStrip();

        var autoStartItem = new ToolStripMenuItem(StartWithWindowsItemText) { Checked = autoStartEnabled };
        autoStartItem.Click += (_, _) =>
        {
            var enabled = !autoStartItem.Checked;
            onToggleAutoStart(enabled);
            autoStartItem.Checked = enabled;
        };
        menu.Items.Add(autoStartItem);

        var exitItem = new ToolStripMenuItem(ExitItemText);
        exitItem.Click += (_, _) => onExit();
        menu.Items.Add(exitItem);

        return menu;
    }
}
