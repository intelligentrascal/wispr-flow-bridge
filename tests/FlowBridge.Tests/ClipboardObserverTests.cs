using FlowBridge.Config;
using FlowBridge.Core;
using FlowBridge.Win32;
using Xunit;

namespace FlowBridge.Tests;

/// <summary>
/// The clipboard observer's event shape is tested with a fake <see cref="IClipboardInfo"/>
/// so no Win32 calls are needed to verify the contract (per SPEC testing decisions).
/// Registration/lifecycle tests use the real message-only window.
/// </summary>
public class ClipboardObserverTests
{
    private sealed class FakeClipboard : IClipboardInfo
    {
        public string? OwnerProcess { get; init; }
        public bool TextPresent { get; init; }

        public string? GetOwnerProcessName() => OwnerProcess;
        public bool HasText() => TextPresent;
    }

    // Text clipboard with a known owner → typed event carrying owner + text flag
    [Fact]
    public void Update_TextClipboard_RaisesTypedEventWithSnapshot()
    {
        using var observer = new ClipboardObserver(new FakeClipboard { OwnerProcess = "Wispr Flow.exe", TextPresent = true });
        ClipboardChangedEventArgs? captured = null;
        observer.ClipboardChanged += (_, e) => captured = e;

        observer.ProcessClipboardUpdate();

        Assert.NotNull(captured);
        Assert.Equal("Wispr Flow.exe", captured!.Snapshot.OwnerProcess);
        Assert.True(captured.Snapshot.HasText);
    }

    // Non-text clipboard (image, file) → ignored, no event at all
    [Fact]
    public void Update_NonTextClipboard_RaisesNoEvent()
    {
        using var observer = new ClipboardObserver(new FakeClipboard { OwnerProcess = "Wispr Flow.exe", TextPresent = false });
        var raised = false;
        observer.ClipboardChanged += (_, _) => raised = true;

        observer.ProcessClipboardUpdate();

        Assert.False(raised);
    }

    // Text with an unresolved owner → event still emitted; gating is the decision core's job
    [Fact]
    public void Update_TextWithUnknownOwner_RaisesEventWithNullOwner()
    {
        using var observer = new ClipboardObserver(new FakeClipboard { TextPresent = true });
        ClipboardChangedEventArgs? captured = null;
        observer.ClipboardChanged += (_, e) => captured = e;

        observer.ProcessClipboardUpdate();

        Assert.NotNull(captured);
        Assert.Null(captured!.Snapshot.OwnerProcess);
        Assert.True(captured.Snapshot.HasText);
    }

    // The emitted event is directly consumable by the decision core (AC: well-typed event)
    [Fact]
    public void Update_WisprTextEvent_FeedsDecisionCoreAndPastes()
    {
        using var observer = new ClipboardObserver(new FakeClipboard { OwnerProcess = "Wispr Flow.exe", TextPresent = true });
        ClipboardChangedEventArgs? captured = null;
        observer.ClipboardChanged += (_, e) => captured = e;

        observer.ProcessClipboardUpdate();

        var decision = DecisionCore.Decide(
            captured!.Snapshot,
            new WindowInfo("alacritty.exe", null, null),
            FlowBridgeConfig.Defaults);
        Assert.True(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.Pasted, decision.Reason);
    }

    // Registration lifecycle: Start registers the message-only window as a listener
    [Fact]
    public void Start_RegistersListener()
    {
        using var observer = new ClipboardObserver(new FakeClipboard());
        observer.Start();
        Assert.True(observer.IsListening);
    }

    // Start is idempotent — calling twice must not double-register
    [Fact]
    public void Start_CalledTwice_IsIdempotent()
    {
        using var observer = new ClipboardObserver(new FakeClipboard());
        observer.Start();
        observer.Start();
        Assert.True(observer.IsListening);
    }

    // Dispose unregisters cleanly and is safe to call twice
    [Fact]
    public void Dispose_UnregistersAndIsIdempotent()
    {
        var observer = new ClipboardObserver(new FakeClipboard());
        observer.Start();
        Assert.True(observer.IsListening);

        observer.Dispose();
        Assert.False(observer.IsListening);

        observer.Dispose(); // must not throw
    }
}
