using System.Windows.Forms;
using FlowBridge.Core;

namespace FlowBridge.Win32;

/// <summary>
/// Clipboard change listener. Registers a message-only window with
/// <c>AddClipboardFormatListener</c> and receives <c>WM_CLIPBOARDUPDATE</c> —
/// no polling. On each notification it reads the current snapshot through the
/// <see cref="IClipboardInfo"/> seam and raises <see cref="ClipboardChanged"/>
/// for text content only; non-text formats (images, files) produce no event.
/// The Win32 surface is confined to registration + message dispatch, so the
/// event shape is fully unit-testable with a fake <see cref="IClipboardInfo"/>.
/// </summary>
public sealed class ClipboardObserver : NativeWindow, IDisposable
{
    private readonly IClipboardInfo _clipboard;
    private bool _disposed;

    public ClipboardObserver(IClipboardInfo clipboard)
    {
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
    }

    /// <summary>Raised on each text clipboard change, with the owner + text snapshot.</summary>
    public event EventHandler<ClipboardChangedEventArgs>? ClipboardChanged;

    /// <summary>True once the window is registered as a clipboard format listener.</summary>
    public bool IsListening { get; private set; }

    /// <summary>
    /// Creates the message-only window and registers it with
    /// <c>AddClipboardFormatListener</c>. Safe to call once; subsequent calls
    /// are no-ops. If registration fails, the window is destroyed and
    /// <see cref="IsListening"/> stays false.
    /// </summary>
    public void Start()
    {
        if (IsListening || Handle != IntPtr.Zero)
        {
            return;
        }

        var parameters = new CreateParams { Parent = ClipboardInterop.HwndMessage };
        CreateHandle(parameters);

        IsListening = ClipboardInterop.AddClipboardFormatListener(Handle);
        if (!IsListening)
        {
            DestroyHandle();
        }
    }

    /// <summary>
    /// Handles one clipboard-update notification: asks <see cref="IClipboardInfo"/>
    /// whether the clipboard holds text and who owns it, then raises
    /// <see cref="ClipboardChanged"/> for text content. Public so tests can drive
    /// the exact event shape without synthesizing Win32 messages.
    /// </summary>
    public void ProcessClipboardUpdate()
    {
        if (!_clipboard.HasText())
        {
            return; // images, files, and other non-text formats are ignored
        }

        var snapshot = new ClipboardInfo(_clipboard.GetOwnerProcessName(), HasText: true);
        ClipboardChanged?.Invoke(this, new ClipboardChangedEventArgs(snapshot));
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == ClipboardInterop.WmClipboardUpdate)
        {
            ProcessClipboardUpdate();
        }

        base.WndProc(ref m);
    }

    /// <summary>Unregisters the listener and destroys the window. Idempotent.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (IsListening)
        {
            ClipboardInterop.RemoveClipboardFormatListener(Handle);
            IsListening = false;
        }

        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }

        GC.SuppressFinalize(this);
    }
}
