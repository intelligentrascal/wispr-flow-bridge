using FlowBridge.Core;

namespace FlowBridge.Win32;

/// <summary>
/// Thin Win32 seam for clipboard observation (AddClipboardFormatListener /
/// GetClipboardOwner). Implemented in the clipboard ticket; the decision core
/// depends only on this interface so it stays unit-testable without the OS.
/// </summary>
public interface IClipboardInfo
{
    /// <summary>Executable name of the process that owns the clipboard, or null.</summary>
    string? GetOwnerProcessName();

    /// <summary>Whether the clipboard currently holds text.</summary>
    bool HasText();
}

/// <summary>
/// Thin Win32 seam for window observation (GetForegroundWindow). Implemented by
/// <see cref="Win32WindowInfo"/>; the decision core depends only on this interface
/// so it stays unit-testable without the OS.
/// </summary>
public interface IWindowInfo
{
    WindowInfo GetForegroundWindow();
}

/// <summary>
/// Thin Win32 seam for input synthesis (SendInput). Implemented in the paste-engine ticket.
/// </summary>
public interface IInputSender
{
    void SendPaste(KeyCombo combo);
}

/// <summary>
/// Thin Win32 seam for integrity-level checks (elevation). Implemented by
/// <see cref="Win32ElevationInfo"/>; the tray warning logic depends only on
/// this interface so it stays unit-testable without the OS.
/// </summary>
public interface IElevationInfo
{
    /// <summary>True when this process runs elevated (admin integrity level).</summary>
    bool IsSelfElevated();

    /// <summary>Elevation of the foreground window's process, or null when unresolvable.</summary>
    bool? IsForegroundElevated();
}
