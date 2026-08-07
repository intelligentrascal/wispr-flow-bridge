namespace FlowBridge.Config;

/// <summary>A terminal emulator entry: display name, process name to match, paste keybinding.</summary>
public sealed record TerminalConfig(string Name, string ProcessName, string PasteKey);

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
            new TerminalConfig("Alacritty", "alacritty.exe", "Ctrl+Shift+V"),
            new TerminalConfig("WezTerm", "WezTerm.exe", "Ctrl+Shift+V"),
            new TerminalConfig("Windows Terminal", "WindowsTerminal.exe", "Ctrl+Shift+V"),
            new TerminalConfig("Ghostty", "ghostty.exe", "Ctrl+Shift+V"),
        });
}
