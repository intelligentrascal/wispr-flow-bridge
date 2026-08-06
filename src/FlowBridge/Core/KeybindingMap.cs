using FlowBridge.Config;

namespace FlowBridge.Core;

/// <summary>
/// Resolves keybinding strings from config. Every configured terminal carries its
/// own paste key; anything unparseable or missing falls back to the default
/// Ctrl+Shift+V used by Alacritty, WezTerm, Windows Terminal, and Ghostty.
/// </summary>
public static class KeybindingMap
{
    public const string DefaultPasteKey = "Ctrl+Shift+V";

    private static readonly KeyCombo DefaultCombo =
        KeyCombo.TryParse(DefaultPasteKey, out var combo) ? combo! : new KeyCombo(KeyModifiers.Ctrl | KeyModifiers.Shift, "V");

    public static KeyCombo Resolve(string? pasteKey) =>
        KeyCombo.ParseOrDefault(pasteKey, DefaultCombo);

    public static KeyCombo Resolve(TerminalConfig terminal) => Resolve(terminal.PasteKey);
}
