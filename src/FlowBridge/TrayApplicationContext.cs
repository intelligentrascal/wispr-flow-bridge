using System.Windows.Forms;
using FlowBridge.UI;

namespace FlowBridge;

/// <summary>
/// Application context for a tray-only app. Owns the <see cref="NotifyIcon"/>, shows
/// it in the system tray, and tears it down when the message loop ends — which happens
/// when the user picks Exit from the tray context menu.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;

    public TrayApplicationContext()
    {
        _notifyIcon = new NotifyIcon
        {
            Icon = TrayIconFactory.Create(),
            Text = AppInfo.Tooltip,
            Visible = true,
            ContextMenuStrip = TrayMenuFactory.Create(ExitThread),
        };
    }

    protected override void ExitThreadCore()
    {
        // Release the shell resources before the loop ends so no tray icon is left behind.
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _notifyIcon.Icon?.Dispose();
        base.ExitThreadCore();
    }
}
