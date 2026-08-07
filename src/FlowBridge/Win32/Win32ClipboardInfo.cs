using System.Text;

namespace FlowBridge.Win32;

/// <summary>
/// Win32-backed implementation of <see cref="IClipboardInfo"/>. Resolves the
/// clipboard source through <c>GetClipboardOwner</c> → <c>GetWindowThreadProcessId</c>
/// → <c>QueryFullProcessImageName</c>, and reports text presence without ever
/// opening the clipboard (the source app may still hold it open right after a
/// change, and we only need to know whether the content is text, not its value).
/// </summary>
public sealed class Win32ClipboardInfo : IClipboardInfo
{
    /// <inheritdoc />
    public string? GetOwnerProcessName()
    {
        var owner = ClipboardInterop.GetClipboardOwner();
        if (owner == IntPtr.Zero)
        {
            return null; // clipboard was opened without an owner window (common for Electron)
        }

        ClipboardInterop.GetWindowThreadProcessId(owner, out var processId);
        if (processId == 0)
        {
            return null;
        }

        var process = ClipboardInterop.OpenProcess(ClipboardInterop.ProcessQueryLimitedInformation, false, processId);
        if (process == IntPtr.Zero)
        {
            return null; // no permission to inspect the process; treat as unknown source
        }

        try
        {
            var imageName = new StringBuilder(4096);
            var size = imageName.Capacity;
            return ClipboardInterop.QueryFullProcessImageName(process, 0, imageName, ref size)
                ? Path.GetFileName(imageName.ToString())
                : null;
        }
        finally
        {
            ClipboardInterop.CloseHandle(process);
        }
    }

    /// <inheritdoc />
    public bool HasText() =>
        ClipboardInterop.IsClipboardFormatAvailable(ClipboardInterop.CfUnicodeText)
        || ClipboardInterop.IsClipboardFormatAvailable(ClipboardInterop.CfText);
}
