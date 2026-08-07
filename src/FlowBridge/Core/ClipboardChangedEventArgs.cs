namespace FlowBridge.Core;

/// <summary>
/// Typed payload for a clipboard change observed by the clipboard listener.
/// Carries the exact <see cref="ClipboardInfo"/> snapshot the decision core
/// consumes, so observation and decision stay decoupled and testable.
/// </summary>
public sealed class ClipboardChangedEventArgs : EventArgs
{
    public ClipboardChangedEventArgs(ClipboardInfo snapshot) => Snapshot = snapshot;

    /// <summary>Owner process name (or null when unresolved) and text presence at event time.</summary>
    public ClipboardInfo Snapshot { get; }
}
