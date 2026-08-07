namespace FlowBridge.Core;

/// <summary>
/// Decides whether a paste outcome surfaces a tray balloon, honoring
/// <c>suppressNotifications</c>. Pure logic — no Win32/WinForms calls — so the
/// notification behavior is unit-testable. Never includes clipboard content:
/// messages describe the *outcome*, not the text.
/// </summary>
public static class NotificationPolicy
{
    /// <summary>
    /// True when the outcome should raise a tray notification. Normal events stay
    /// silent (successful pastes, non-Wispr copies, non-text clipboard); only
    /// "the bridge was expected to act but couldn't" outcomes surface
    /// (auto-paste off, no known terminal focused).
    /// </summary>
    public static bool ShouldNotify(PasteDecision decision, bool suppressNotifications)
    {
        if (suppressNotifications)
        {
            return false;
        }

        return decision.Reason switch
        {
            PasteDecisionReason.Pasted => false,
            PasteDecisionReason.NotWisprSource => false,
            PasteDecisionReason.NonTextClipboard => false,
            PasteDecisionReason.NoAutoPaste => true,
            PasteDecisionReason.UnknownTerminal => true,
            _ => false,
        };
    }

    /// <summary>
    /// Balloon text for a notifiable outcome, or null when the outcome is silent.
    /// <paramref name="hotkey"/> is the configured fallback hotkey, used when
    /// auto-paste is disabled.
    /// </summary>
    public static string? MessageFor(PasteDecision decision, string hotkey) => decision.Reason switch
    {
        PasteDecisionReason.NoAutoPaste =>
            $"Auto-paste is disabled — press {hotkey} to paste into the focused terminal.",
        PasteDecisionReason.UnknownTerminal =>
            "No known terminal is focused — nothing pasted.",
        _ => null,
    };
}
