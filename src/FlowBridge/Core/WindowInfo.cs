namespace FlowBridge.Core;

/// <summary>Snapshot of the clipboard relevant to the paste decision.</summary>
public readonly record struct ClipboardInfo(string? OwnerProcess, bool HasText);

/// <summary>Identity of a (foreground) window as seen by the OS.</summary>
public readonly record struct WindowInfo(string? ProcessName, string? WindowClass, string? Title);
