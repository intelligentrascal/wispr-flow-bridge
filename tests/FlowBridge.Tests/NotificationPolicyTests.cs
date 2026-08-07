using FlowBridge.Config;
using FlowBridge.Core;
using Xunit;

namespace FlowBridge.Tests;

public class NotificationPolicyTests
{
    private const string Hotkey = "Ctrl+Alt+V";

    private static PasteDecision Decision(PasteDecisionReason reason, bool shouldPaste = false) =>
        new(shouldPaste, null, reason);

    // Successful pastes stay silent.
    [Fact]
    public void ShouldNotify_Pasted_IsSilent()
    {
        Assert.False(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.Pasted, shouldPaste: true), suppressNotifications: false));
    }

    // Normal copy/paste events (non-Wispr source, non-text) stay silent.
    [Fact]
    public void ShouldNotify_NonWisprOrNonText_IsSilent()
    {
        Assert.False(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.NotWisprSource), suppressNotifications: false));
        Assert.False(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.NonTextClipboard), suppressNotifications: false));
    }

    // "Expected to act but couldn't" outcomes surface.
    [Fact]
    public void ShouldNotify_NoAutoPaste_Notifies()
    {
        Assert.True(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.NoAutoPaste), suppressNotifications: false));
    }

    [Fact]
    public void ShouldNotify_UnknownTerminal_Notifies()
    {
        Assert.True(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.UnknownTerminal), suppressNotifications: false));
    }

    // suppressNotifications silences everything, including notifiable outcomes.
    [Fact]
    public void ShouldNotify_SuppressNotifications_SilencesAll()
    {
        Assert.False(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.UnknownTerminal), suppressNotifications: true));
        Assert.False(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.NoAutoPaste), suppressNotifications: true));
        Assert.False(NotificationPolicy.ShouldNotify(Decision(PasteDecisionReason.Pasted, shouldPaste: true), suppressNotifications: true));
    }

    // Message text: points at the hotkey when auto-paste is off; never clipboard content.
    [Fact]
    public void MessageFor_NoAutoPaste_MentionsHotkey()
    {
        var message = NotificationPolicy.MessageFor(Decision(PasteDecisionReason.NoAutoPaste), Hotkey);
        Assert.NotNull(message);
        Assert.Contains(Hotkey, message);
    }

    [Fact]
    public void MessageFor_UnknownTerminal_IsTerminalMessage()
    {
        var message = NotificationPolicy.MessageFor(Decision(PasteDecisionReason.UnknownTerminal), Hotkey);
        Assert.NotNull(message);
        Assert.Contains("terminal", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MessageFor_SilentOutcomes_IsNull()
    {
        Assert.Null(NotificationPolicy.MessageFor(Decision(PasteDecisionReason.Pasted, shouldPaste: true), Hotkey));
        Assert.Null(NotificationPolicy.MessageFor(Decision(PasteDecisionReason.NotWisprSource), Hotkey));
        Assert.Null(NotificationPolicy.MessageFor(Decision(PasteDecisionReason.NonTextClipboard), Hotkey));
    }
}
