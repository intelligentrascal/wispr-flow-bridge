using System.ComponentModel;
using System.Runtime.InteropServices;
using FlowBridge.Core;

namespace FlowBridge.Win32;

/// <summary>
/// Synthesizes a paste keybinding through the Windows input queue via
/// <c>SendInput</c>. The exact key-down/key-up sequence comes from
/// <see cref="PasteKeySequence"/> (pure, unit-tested); this class is a thin
/// P/Invoke wrapper. All events for one paste are submitted in a single
/// SendInput call, so the chord is delivered as one unit and no modifier key is
/// left pressed when the call completes.
/// </summary>
public sealed class Win32InputSender : IInputSender
{
    private const uint InputKeyboard = 1;       // INPUT_KEYBOARD
    private const uint KeyEventFKeyUp = 0x0002; // KEYEVENTF_KEYUP

    /// <inheritdoc />
    public void SendPaste(KeyCombo combo)
    {
        var events = PasteKeySequence.Build(combo);
        var inputs = new INPUT[events.Count];
        for (var i = 0; i < events.Count; i++)
        {
            inputs[i] = new INPUT
            {
                Type = InputKeyboard,
                Data = new InputUnion
                {
                    Keyboard = new KeyboardInput
                    {
                        VirtualKey = events[i].VirtualKey,
                        Flags = events[i].KeyUp ? KeyEventFKeyUp : 0,
                    },
                },
            };
        }

        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>()) != inputs.Length)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                $"SendInput failed synthesizing paste keybinding '{combo.Modifiers}+{combo.Key}'.");
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint Type;
        public InputUnion Data;
    }

    /// <summary>
    /// The union must stay sized by its largest member (MOUSEINPUT) so
    /// <c>Marshal.SizeOf(INPUT)</c> matches what user32 expects; keyboard-only
    /// sends are still laid out correctly because KEYBDINPUT starts at offset zero.
    /// </summary>
    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public HardwareInput Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey; // wVk
        public ushort ScanCode;   // wScan
        public uint Flags;        // dwFlags
        public uint Time;         // time
        public UIntPtr ExtraInfo; // dwExtraInfo
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X;             // dx
        public int Y;             // dy
        public uint MouseData;    // mouseData
        public uint Flags;        // dwFlags
        public uint Time;         // time
        public UIntPtr ExtraInfo; // dwExtraInfo
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput
    {
        public uint Message;      // uMsg
        public ushort ParamL;     // wParamL
        public ushort ParamH;     // wParamH
    }
}
