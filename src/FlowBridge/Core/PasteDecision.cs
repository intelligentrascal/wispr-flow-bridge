namespace FlowBridge.Core;

/// <summary>Why the decision core chose to paste or not — used for tests and tray feedback.</summary>
public enum PasteDecisionReason
{
    /// <summary>A paste is being sent now.</summary>
    Pasted,
    /// <summary>autoPaste is disabled; only the fallback hotkey applies.</summary>
    NoAutoPaste,
    /// <summary>Clipboard content is not owned by a Wispr Flow process.</summary>
    NotWisprSource,
    /// <summary>Clipboard content is not text (image, file, ...).</summary>
    NonTextClipboard,
    /// <summary>The foreground window matched no configured terminal.</summary>
    UnknownTerminal,
}

/// <summary>Pure decision result: whether to paste, which keybinding, and why.</summary>
public sealed record PasteDecision(bool ShouldPaste, KeyCombo? Keybinding, PasteDecisionReason Reason);
