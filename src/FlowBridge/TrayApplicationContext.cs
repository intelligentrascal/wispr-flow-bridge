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
///
/// Wires the user-facing surface of issue #8 on top of the #7 auto-paste loop:
/// the fallback global hotkey, tray notifications for suppressed/failed pastes,
/// the elevation-mismatch warning, and the Start-with-Windows toggle.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private static readonly TimeSpan ElevationWarningThrottle = TimeSpan.FromSeconds(60);

    private readonly NotifyIcon _notifyIcon;
    private readonly ClipboardObserver _clipboardObserver;
    private readonly IClipboardInfo _clipboard;
    private readonly IWindowInfo _windowInfo;
    private readonly IInputSender _inputSender;
    private readonly IElevationInfo _elevationInfo;
    private readonly HotkeyManager _hotkeyManager;
    private readonly AutoStartManager _autoStart;
    private readonly FlowBridgeConfig _config;

    private DateTime _lastElevationWarningUtc = DateTime.MinValue;

    /// <summary>Production wiring: real config (AppData → exe dir → defaults) and Win32 services.</summary>
    public TrayApplicationContext()
        : this(LoadConfig(), new Win32ClipboardInfo(), new Win32WindowInfo(), new Win32InputSender(), new Win32ElevationInfo())
    {
    }

    /// <summary>Injectable wiring for tests: the app starts the observer and stops it on exit.</summary>
    public TrayApplicationContext(FlowBridgeConfig config, IClipboardInfo clipboard, IWindowInfo windows, IInputSender input, IElevationInfo elevation)
    {
        _config = config;
        _clipboard = clipboard;
        _windowInfo = windows;
        _inputSender = input;
        _elevationInfo = elevation;
        _autoStart = new AutoStartManager(Environment.ProcessPath ?? AppContext.BaseDirectory);

        _clipboardObserver = new ClipboardObserver(clipboard);
        _clipboardObserver.ClipboardChanged += OnClipboardChanged;

        _hotkeyManager = new HotkeyManager();
        _hotkeyManager.Pressed += OnHotkeyPressed;

        _notifyIcon = new NotifyIcon
        {
            Icon = TrayIconFactory.Create(),
            Text = AppInfo.Tooltip,
            Visible = true,
            ContextMenuStrip = TrayMenuFactory.Create(ExitThread, OnToggleAutoStart, _autoStart.IsEnabled()),
        };

        _clipboardObserver.Start();
        if (!_clipboardObserver.IsListening)
        {
            _notifyIcon.ShowBalloonTip(
                4000, AppInfo.Name,
                "Clipboard listener failed to start — auto-paste will not work.",
                ToolTipIcon.Warning);
        }

        RegisterHotkey();
    }

    private static FlowBridgeConfig LoadConfig()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FlowBridge");
        return ConfigLoader.Load(appData, AppContext.BaseDirectory).Config;
    }

    /// <summary>
    /// Registers the configured fallback hotkey. A conflict (another app owns the
    /// combo) or an invalid combo is surfaced once as a tray warning and the
    /// hotkey stays disabled — the app keeps running.
    /// </summary>
    private void RegisterHotkey()
    {
        if (!KeyCombo.TryParse(_config.Hotkey, out var combo) || combo is null)
        {
            Notify("Fallback hotkey is disabled — invalid hotkey in config.", warning: true);
            return;
        }

        if (!_hotkeyManager.TryStart(combo))
        {
            Notify($"Fallback hotkey '{_config.Hotkey}' could not be registered (already in use by another app).", warning: true);
        }
    }

    /// <summary>
    /// One clipboard change = one run of the auto-paste loop: snapshot →
    /// foreground-wait (grace budget) → decision core → SendPaste. Non-Wispr
    /// changes return immediately. Suppressed/failed outcomes raise a tray
    /// notification (unless <c>suppressNotifications</c>).
    /// </summary>
    private void OnClipboardChanged(object? sender, ClipboardChangedEventArgs e)
    {
        try
        {
            var decision = AutoPastePipeline.Run(e.Snapshot, _windowInfo, _inputSender, _config);
            HandleOutcome(decision);
        }
        catch (Exception ex)
        {
            Notify($"Auto-paste failed: {ex.Message}", warning: true);
        }

        WarnOnElevationMismatch();
    }

    /// <summary>Fallback hotkey: paste the current clipboard into the focused terminal, any source.</summary>
    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        var snapshot = new ClipboardInfo(_clipboard.GetOwnerProcessName(), _clipboard.HasText());
        try
        {
            var decision = AutoPastePipeline.RunFallback(snapshot, _windowInfo, _inputSender, _config);
            HandleOutcome(decision);
        }
        catch (Exception ex)
        {
            Notify($"Fallback paste failed: {ex.Message}", warning: true);
        }

        WarnOnElevationMismatch();
    }

    /// <summary>Surfaces a tray balloon for suppressed outcomes per the notification policy.</summary>
    private void HandleOutcome(PasteDecision decision)
    {
        if (NotificationPolicy.ShouldNotify(decision, _config.SuppressNotifications))
        {
            Notify(NotificationPolicy.MessageFor(decision, _config.Hotkey) ?? "Paste suppressed.", warning: true);
        }
    }

    /// <summary>
    /// Warns when Flow Bridge and the focused terminal run at different integrity
    /// levels (e.g. terminal elevated, bridge not) — SendInput between integrity
    /// levels is blocked by UIPI. Throttled to one warning per 60s.
    /// </summary>
    private void WarnOnElevationMismatch()
    {
        if (_config.SuppressNotifications || DateTime.UtcNow - _lastElevationWarningUtc < ElevationWarningThrottle)
        {
            return;
        }

        var selfElevated = _elevationInfo.IsSelfElevated();
        var foregroundElevated = _elevationInfo.IsForegroundElevated();
        if (foregroundElevated is null)
        {
            return; // unresolvable — don't guess
        }

        if (selfElevated && foregroundElevated == false)
        {
            _lastElevationWarningUtc = DateTime.UtcNow;
            Notify("Flow Bridge is running elevated but the focused terminal is not — the paste may be blocked. Run Flow Bridge normally to match.", warning: true);
        }
        else if (!selfElevated && foregroundElevated == true)
        {
            _lastElevationWarningUtc = DateTime.UtcNow;
            Notify("The focused terminal is running elevated but Flow Bridge is not — the paste may be blocked. Run Flow Bridge as Administrator.", warning: true);
        }
    }

    private void OnToggleAutoStart(bool enabled)
    {
        if (enabled)
        {
            _autoStart.Enable();
        }
        else
        {
            _autoStart.Disable();
        }
    }

    private void Notify(string message, bool warning)
    {
        _notifyIcon.ShowBalloonTip(
            4000, AppInfo.Name, message,
            warning ? ToolTipIcon.Warning : ToolTipIcon.Info);
    }

    protected override void ExitThreadCore()
    {
        // Unregister the clipboard listener and hotkey before the loop ends.
        _clipboardObserver.Dispose();
        _hotkeyManager.Dispose();

        // Release the shell resources before the loop ends so no tray icon is left behind.
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _notifyIcon.Icon?.Dispose();
        base.ExitThreadCore();
    }
}
