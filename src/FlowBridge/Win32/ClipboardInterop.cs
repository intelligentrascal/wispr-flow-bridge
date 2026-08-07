using System.Runtime.InteropServices;
using System.Text;

namespace FlowBridge.Win32;

/// <summary>
/// P/Invoke declarations for clipboard observation and source detection.
/// All callers go through the <see cref="IClipboardInfo"/> seam or
/// <see cref="ClipboardObserver"/>, so these are implementation details.
/// </summary>
internal static class ClipboardInterop
{
    /// <summary>WM_CLIPBOARDUPDATE — posted to a clipboard format listener when the clipboard contents change.</summary>
    internal const int WmClipboardUpdate = 0x031D;

    /// <summary>CF_UNICODETEXT — clipboard format for UTF-16 text.</summary>
    internal const uint CfUnicodeText = 13;

    /// <summary>CF_TEXT — clipboard format for ANSI text.</summary>
    internal const uint CfText = 1;

    /// <summary>HWND_MESSAGE — parent handle that makes a window a message-only window.</summary>
    internal static readonly IntPtr HwndMessage = new(-3);

    /// <summary>PROCESS_QUERY_LIMITED_INFORMATION — enough to resolve the image name without admin rights.</summary>
    internal const uint ProcessQueryLimitedInformation = 0x1000;

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr GetClipboardOwner();

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool IsClipboardFormatAvailable(uint format);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    internal static extern bool QueryFullProcessImageName(IntPtr hProcess, uint flags, StringBuilder imageName, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern bool CloseHandle(IntPtr hObject);
}
