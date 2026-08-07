using System.Windows.Forms;
using FlowBridge.Config;
using FlowBridge.Core;
using FlowBridge.UI;
using FlowBridge.Win32;

namespace FlowBridge;

/// <summary>
/// Application context for a tray-only app. Owns the <see cref="NotifyIcon"/>, shows
/// it in the system tray, and tears it down when the message loop ends — which happens
/// when the user picks Exit from the tray context menu.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ClipboardObserver _clipboardObserver;
    private readonly FlowBridgeConfig _config;

    /// <summary>Production wiring: real config (AppData → exe dir → defaults) and Win32 clipboard.</summary>
    public TrayApplicationContext()
        : this(LoadConfig(), new Win32ClipboardInfo())
    {
    }

    /// <summary>Injectable wiring for tests: the app starts the observer and stops it on exit.</summary>
    public TrayApplicationContext(FlowBridgeConfig config, IClipboardInfo clipboard)
    {
        _config = config;

        _clipboardObserver = new ClipboardObserver(clipboard);
        _clipboardObserver.ClipboardChanged += OnClipboardChanged;

        _notifyIcon = new NotifyIcon
        {
            Icon = TrayIconFactory.Create(),
            Text = AppInfo.Tooltip,
            Visible = true,
            ContextMenuStrip = TrayMenuFactory.Create(ExitThread),
        };

        _clipboardObserver.Start();
        if (!_clipboardObserver.IsListening)
        {
            _notifyIcon.ShowBalloonTip(
                4000, AppInfo.Name,
                "Clipboard listener failed to start — auto-paste will not work.",
                ToolTipIcon.Warning);
        }
    }

    private static FlowBridgeConfig LoadConfig()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FlowBridge");
        return ConfigLoader.Load(appData, AppContext.BaseDirectory).Config;
    }

    /// <summary>
    /// Integration seam for the clipboard ticket: a typed snapshot now reaches
    /// this handler on every text clipboard change. The foreground-window
    /// observation (#5) and the paste engine (#6) complete the loop in #7;
    /// until then, surface source detection so the load-bearing SPEC assumption
    /// (GetClipboardOwner resolves Wispr Flow) can be verified on real hardware.
    /// </summary>
    private void OnClipboardChanged(object? sender, ClipboardChangedEventArgs e)
    {
        if (!_config.SuppressNotifications
            && DecisionCore.IsWisprSource(e.Snapshot.OwnerProcess, _config.WisprProcessNames))
        {
            _notifyIcon.ShowBalloonTip(
                2000, AppInfo.Name,
                "Wispr Flow transcript detected on the clipboard.",
                ToolTipIcon.Info);
        }
    }

    protected override void ExitThreadCore()
    {
        // Unregister the clipboard listener before the loop ends so no window is left behind.
        _clipboardObserver.Dispose();

        // Release the shell resources before the loop ends so no tray icon is left behind.
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _notifyIcon.Icon?.Dispose();
        base.ExitThreadCore();
    }
}
