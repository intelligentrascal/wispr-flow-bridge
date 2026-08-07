using System.Runtime.InteropServices;

namespace FlowBridge.Win32;

/// <summary>
/// P/Invoke declarations for the global fallback hotkey (RegisterHotKey).
/// All callers go through <see cref="HotkeyManager"/>.
/// </summary>
internal static class HotkeyInterop
{
    /// <summary>WM_HOTKEY — posted to the registering window when the hotkey fires.</summary>
    internal const int WmHotkey = 0x0312;

    internal const uint ModAlt = 0x0001;
    internal const uint ModControl = 0x0002;
    internal const uint ModShift = 0x0004;
    internal const uint ModWin = 0x0008;

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
