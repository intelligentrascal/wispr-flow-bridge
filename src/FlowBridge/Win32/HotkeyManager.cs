using System.Windows.Forms;
using FlowBridge.Core;

namespace FlowBridge.Win32;

/// <summary>
/// Registers a global hotkey (<c>RegisterHotKey</c>) on a message-only window and
/// raises <see cref="Pressed"/> on the message-loop thread when it fires. A combo
/// that is already taken by another app is reported through <see cref="TryStart"/>'s
/// return value — the manager stays unregistered and safe to retry — so a conflict
/// never crashes the app.
/// </summary>
public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private const int HotkeyId = 0xFB00;

    private KeyCombo? _combo;
    private bool _disposed;

    /// <summary>Raised on the UI thread when the registered hotkey is pressed.</summary>
    public event EventHandler? Pressed;

    /// <summary>
    /// Registers <paramref name="combo"/> as a global hotkey. Returns false when
    /// registration fails (combo already taken or invalid), leaving the manager
    /// unregistered.
    /// </summary>
    public bool TryStart(KeyCombo combo)
    {
        ArgumentNullException.ThrowIfNull(combo);

        if (Handle != IntPtr.Zero)
        {
            return _combo == combo; // already registered for this exact combo
        }

        var parameters = new CreateParams { Parent = ClipboardInterop.HwndMessage };
        CreateHandle(parameters);

        if (!HotkeyInterop.RegisterHotKey(Handle, HotkeyId, ToModifiers(combo.Modifiers), PasteKeySequence.ToVirtualKey(combo.Key)))
        {
            DestroyHandle();
            return false;
        }

        _combo = combo;
        return true;
    }

    /// <summary>Unregisters the hotkey and destroys the window. Idempotent.</summary>
    public void Stop()
    {
        if (Handle != IntPtr.Zero)
        {
            if (_combo is not null)
            {
                HotkeyInterop.UnregisterHotKey(Handle, HotkeyId);
                _combo = null;
            }

            DestroyHandle();
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == HotkeyInterop.WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            Pressed?.Invoke(this, EventArgs.Empty);
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
        GC.SuppressFinalize(this);
    }

    private static uint ToModifiers(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Ctrl) ? HotkeyInterop.ModControl : 0)
        | (modifiers.HasFlag(KeyModifiers.Alt) ? HotkeyInterop.ModAlt : 0)
        | (modifiers.HasFlag(KeyModifiers.Shift) ? HotkeyInterop.ModShift : 0)
        | (modifiers.HasFlag(KeyModifiers.Win) ? HotkeyInterop.ModWin : 0);
}
