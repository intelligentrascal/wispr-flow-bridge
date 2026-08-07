namespace FlowBridge.Config;

/// <summary>
/// A terminal emulator entry: display name, process name to match, paste keybinding,
/// and optional window class/title fallback patterns for terminals that host their
/// input in a child window owned by a different process.
/// </summary>
public sealed record TerminalConfig(
    string Name,
    string ProcessName,
    string PasteKey,
    string? WindowClass = null,
    string? WindowTitle = null);

/// <summary>
/// Fully-resolved application configuration. Built by <see cref="ConfigLoader"/>
/// from flow-bridge.json (merging missing fields with <see cref="Defaults"/>).
/// </summary>
public sealed record FlowBridgeConfig(
    bool AutoPaste,
    int GracePeriodMs,
    bool SuppressNotifications,
    string Hotkey,
    IReadOnlyList<string> WisprProcessNames,
    IReadOnlyList<TerminalConfig> Terminals)
{
    /// <summary>Built-in defaults, mirroring flow-bridge.example.json.</summary>
    public static FlowBridgeConfig Defaults { get; } = new(
        AutoPaste: true,
        GracePeriodMs: 150,
        SuppressNotifications: false,
        Hotkey: "Ctrl+Alt+V",
        // Wispr Flow is an Electron app: the main process plus role-named helpers
        // (Renderer/GPU/Utility). Clipboard writes may originate from any of them,
        // so all are matched by default.
        WisprProcessNames: new[]
        {
            "Wispr Flow.exe",
            "Wispr Flow Helper.exe",
            "Wispr Flow Helper (Renderer).exe",
            "Wispr Flow Helper (GPU).exe",
            "Wispr Flow Helper (Utility).exe",
        },
        Terminals: new[]
        {
            // Alacritty's window class is the generic "Window Class", so no class
            // pattern is useful for it; the process name is the reliable signal.
            new TerminalConfig("Alacritty", "alacritty.exe", "Ctrl+Shift+V"),
            // WezTerm's GUI process is wezterm-gui.exe (verified against WezTerm
            // 2024+ installs); the window class fallback covers older layouts that
            // host input in a child window.
            new TerminalConfig("WezTerm", "wezterm-gui.exe", "Ctrl+Shift+V", WindowClass: "org.wezfurlong.wezterm"),
            new TerminalConfig("Windows Terminal", "WindowsTerminal.exe", "Ctrl+Shift+V"),
            new TerminalConfig("Ghostty", "ghostty.exe", "Ctrl+Shift+V"),
        });
}
