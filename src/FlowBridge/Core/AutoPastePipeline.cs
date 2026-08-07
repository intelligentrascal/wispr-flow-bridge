using FlowBridge.Config;
using FlowBridge.Win32;

namespace FlowBridge.Core;

/// <summary>
/// The end-to-end auto-paste loop (issue #7): a Wispr Flow transcript lands on the
/// clipboard -&gt; source confirmed as Wispr -&gt; the foreground-wait loop polls until a
/// known terminal is focused (within the grace budget) -&gt; the decision core says
/// paste -&gt; the input sender synthesizes the terminal's native keybinding.
///
/// Everything runs through the decision core; this class is only the sequencing.
/// All Win32 access goes through the <see cref="IWindowInfo"/> / <see cref="IInputSender"/>
/// seams, so the loop is unit-testable without the OS.
/// </summary>
public static class AutoPastePipeline
{
    /// <summary>
    /// Foreground-wait poll cadence: ~20ms gives up to ~7 probes within the default
    /// 150ms grace budget, keeping the wait responsive to focus changes after dictation.
    /// </summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);

    /// <summary>
    /// Runs the loop for one clipboard snapshot. Only Wispr-owned events enter the
    /// foreground-wait at all; everything else returns immediately so normal copy/paste
    /// is never delayed or observed. The final decision always comes from
    /// <see cref="DecisionCore.Decide"/> — the wait only supplies the post-dictation
    /// foreground window, it never decides on its own.
    /// </summary>
    /// <returns>The final decision, for tests and future tray feedback.</returns>
    public static PasteDecision Run(
        ClipboardInfo snapshot,
        IWindowInfo windows,
        IInputSender input,
        FlowBridgeConfig config)
    {
        // Gate before waiting: a non-Wispr clipboard change (a normal copy) must not
        // block the message loop for the grace budget.
        if (!DecisionCore.IsWisprSource(snapshot.OwnerProcess, config.WisprProcessNames))
        {
            return new PasteDecision(false, null, PasteDecisionReason.NotWisprSource);
        }

        // Wispr's own window is typically still foreground when the transcript lands;
        // poll until a known terminal gains focus, giving up after the grace budget.
        var foreground = ForegroundWaiter.WaitForKnownTerminal(
            windows,
            config,
            TimeSpan.FromMilliseconds(config.GracePeriodMs),
            PollInterval);

        // Decide against the event-time snapshot (not a re-read: Wispr restores the
        // previous clipboard content ~0.5s after the paste, and a re-read could catch
        // the restored, non-Wispr content and miss the transcript).
        var decision = DecisionCore.Decide(snapshot, foreground ?? default, config);
        if (decision.ShouldPaste && decision.Keybinding is not null)
        {
            input.SendPaste(decision.Keybinding);
        }

        return decision;
    }

    /// <summary>
    /// Fallback-hotkey path (SPEC user story 7): paste the *current* clipboard into
    /// the focused known terminal regardless of clipboard source. The user pressed
    /// the hotkey deliberately, so there is no Wispr-source gate and no reliance on
    /// <see cref="FlowBridgeConfig.AutoPaste"/> (user story 13 — the hotkey is the
    /// fallback when auto-paste is off). Non-text clipboard (image/file) → no paste.
    /// The terminal match and keybinding resolution go through the decision core's
    /// own helpers (<see cref="DecisionCore.TryGetTerminal"/> + <see cref="KeybindingMap"/>),
    /// so the keybinding logic is not duplicated.
    /// </summary>
    /// <returns>The final decision, for tests and tray feedback.</returns>
    public static PasteDecision RunFallback(
        ClipboardInfo snapshot,
        IWindowInfo windows,
        IInputSender input,
        FlowBridgeConfig config)
    {
        if (!snapshot.HasText)
        {
            return new PasteDecision(false, null, PasteDecisionReason.NonTextClipboard);
        }

        // Short wait so the terminal is still found if Wispr's own window briefly
        // holds focus right after a dictation; the user's focus is otherwise
        // already the terminal when they press the hotkey.
        var foreground = ForegroundWaiter.WaitForKnownTerminal(
            windows,
            config,
            FallbackWaitBudget,
            PollInterval);

        var terminal = foreground is null ? null : DecisionCore.TryGetTerminal(foreground.Value, config);
        if (terminal is null)
        {
            return new PasteDecision(false, null, PasteDecisionReason.UnknownTerminal);
        }

        var keybinding = KeybindingMap.Resolve(terminal);
        input.SendPaste(keybinding);
        return new PasteDecision(true, keybinding, PasteDecisionReason.Pasted);
    }

    /// <summary>Foreground-wait budget for the fallback hotkey (the terminal is usually already focused).</summary>
    private static readonly TimeSpan FallbackWaitBudget = TimeSpan.FromMilliseconds(150);
}
