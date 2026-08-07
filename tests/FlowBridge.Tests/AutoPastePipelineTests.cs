using FlowBridge.Config;
using FlowBridge.Core;
using FlowBridge.Win32;
using Xunit;

namespace FlowBridge.Tests;

public class AutoPastePipelineTests
{
    private static readonly FlowBridgeConfig Config = new(
        AutoPaste: true,
        GracePeriodMs: 150,
        SuppressNotifications: false,
        Hotkey: "Ctrl+Alt+V",
        WisprProcessNames: new[] { "Wispr Flow.exe", "Wispr Flow Helper.exe" },
        Terminals: new[]
        {
            new TerminalConfig("Alacritty", "alacritty.exe", "Ctrl+Shift+V"),
            new TerminalConfig("Windows Terminal", "WindowsTerminal.exe", "Ctrl+Shift+V"),
        });

    private sealed class FakeWindows : IWindowInfo
    {
        private readonly WindowInfo[] _sequence;
        private int _index;
        public int PollCount => _index;

        public FakeWindows(params WindowInfo[] sequence) => _sequence = sequence;

        public WindowInfo GetForegroundWindow() =>
            _sequence.Length == 0 ? default : _sequence[Math.Min(_index++, _sequence.Length - 1)];
    }

    private sealed class FakeSender : IInputSender
    {
        public List<KeyCombo> Sent { get; } = new();

        public void SendPaste(KeyCombo combo) => Sent.Add(combo);
    }

    private static ClipboardInfo WisprClipboard() => new("Wispr Flow Helper.exe", HasText: true);

    private static WindowInfo Focused(string process) => new(process, null, null);

    // AC: a Wispr transcript into a focused known terminal is auto-pasted via the
    // terminal's native keybinding, through the decision core (no shortcuts).
    [Fact]
    public void Run_WisprClipboardAndTerminalFocused_SendsTerminalKeybinding()
    {
        var windows = new FakeWindows(Focused("alacritty.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(WisprClipboard(), windows, sender, Config);

        Assert.True(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.Pasted, decision.Reason);
        var sent = Assert.Single(sender.Sent);
        Assert.Equal(KeyModifiers.Ctrl | KeyModifiers.Shift, sent.Modifiers);
        Assert.Equal("V", sent.Key);
    }

    // AC: the foreground-wait loop respects the grace budget and pastes when the
    // terminal gains focus shortly after the transcript lands (Wispr's own window
    // is usually still foreground at event time).
    [Fact]
    public void Run_WisprClipboardAndTerminalGainsFocusWithinBudget_SendsPaste()
    {
        var windows = new FakeWindows(Focused("chrome.exe"), Focused("chrome.exe"), Focused("WindowsTerminal.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(WisprClipboard(), windows, sender, Config);

        Assert.True(decision.ShouldPaste);
        Assert.Single(sender.Sent);
    }

    // AC: non-Wispr clipboard changes do not trigger a paste — and never even enter
    // the foreground-wait (no polling, no delay to normal copy/paste).
    [Fact]
    public void Run_NonWisprClipboard_DoesNotPollOrSend()
    {
        var windows = new FakeWindows();
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(new ClipboardInfo("explorer.exe", true), windows, sender, Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NotWisprSource, decision.Reason);
        Assert.Equal(0, windows.PollCount);
        Assert.Empty(sender.Sent);
    }

    // AC: no known terminal gains focus within the gracePeriodMs budget → give up
    // cleanly, no paste.
    [Fact]
    public void Run_NoTerminalWithinBudget_DoesNotSend()
    {
        var windows = new FakeWindows(Focused("chrome.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(WisprClipboard(), windows, sender, Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.UnknownTerminal, decision.Reason);
        Assert.Empty(sender.Sent);
    }

    // AC: the restore event Wispr emits after its own paste (~0.5s later) is not
    // Wispr-owned (owner null) → the loop must ignore it, not paste the restored
    // (unrelated) clipboard content.
    [Fact]
    public void Run_RestoredClipboardWithNullOwner_DoesNotPollOrSend()
    {
        var windows = new FakeWindows();
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(new ClipboardInfo(null, HasText: true), windows, sender, Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NotWisprSource, decision.Reason);
        Assert.Equal(0, windows.PollCount);
        Assert.Empty(sender.Sent);
    }

    // AC: autoPaste=false disables the loop entirely.
    [Fact]
    public void Run_AutoPasteDisabled_DoesNotSend()
    {
        var disabled = Config with { AutoPaste = false };
        var windows = new FakeWindows(Focused("alacritty.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(WisprClipboard(), windows, sender, disabled);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NoAutoPaste, decision.Reason);
        Assert.Empty(sender.Sent);
    }

    // Zero grace budget → single probe, no waiting, no paste when the probe isn't a terminal.
    [Fact]
    public void Run_ZeroGracePeriod_ProbesOnceAndGivesUp()
    {
        var zero = Config with { GracePeriodMs = 0 };
        var windows = new FakeWindows(Focused("chrome.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(WisprClipboard(), windows, sender, zero);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(1, windows.PollCount);
        Assert.Empty(sender.Sent);
    }

    // The snapshot drives the decision — a re-read at decision time could catch
    // Wispr's restored (non-Wispr) content and miss the transcript. Assert the
    // pipeline uses the event snapshot by feeding a Wispr snapshot while the fake
    // foreground matches a terminal: the paste must still go out.
    [Fact]
    public void Run_UsesEventSnapshotNotReRead()
    {
        var windows = new FakeWindows(Focused("alacritty.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.Run(WisprClipboard(), windows, sender, Config);

        Assert.True(decision.ShouldPaste);
        Assert.Single(sender.Sent);
    }

    // --- Fallback hotkey path (issue #8) ---

    // AC: the hotkey pastes the current clipboard into the focused known terminal
    // regardless of clipboard source (here: explorer.exe, not Wispr).
    [Fact]
    public void RunFallback_AnySourceWithTerminalFocused_SendsTerminalKeybinding()
    {
        var windows = new FakeWindows(Focused("alacritty.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.RunFallback(new ClipboardInfo("explorer.exe", true), windows, sender, Config);

        Assert.True(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.Pasted, decision.Reason);
        var sent = Assert.Single(sender.Sent);
        Assert.Equal(KeyModifiers.Ctrl | KeyModifiers.Shift, sent.Modifiers);
        Assert.Equal("V", sent.Key);
    }

    // AC: the hotkey still works when autoPaste=false (rely on hotkey only).
    [Fact]
    public void RunFallback_WorksWhenAutoPasteDisabled()
    {
        var disabled = Config with { AutoPaste = false };
        var windows = new FakeWindows(Focused("WindowsTerminal.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.RunFallback(WisprClipboard(), windows, sender, disabled);

        Assert.True(decision.ShouldPaste);
        Assert.Single(sender.Sent);
    }

    // AC: non-text clipboard under the hotkey → no paste.
    [Fact]
    public void RunFallback_NonTextClipboard_DoesNotSend()
    {
        var windows = new FakeWindows();
        var sender = new FakeSender();

        var decision = AutoPastePipeline.RunFallback(new ClipboardInfo("explorer.exe", HasText: false), windows, sender, Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NonTextClipboard, decision.Reason);
        Assert.Equal(0, windows.PollCount);
        Assert.Empty(sender.Sent);
    }

    // AC: no known terminal focused → no paste.
    [Fact]
    public void RunFallback_NoTerminalFocused_DoesNotSend()
    {
        var windows = new FakeWindows(Focused("chrome.exe"));
        var sender = new FakeSender();

        var decision = AutoPastePipeline.RunFallback(WisprClipboard(), windows, sender, Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.UnknownTerminal, decision.Reason);
        Assert.Empty(sender.Sent);
    }
}
