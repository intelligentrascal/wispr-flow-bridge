namespace FlowBridge.Core;

/// <summary>One synthesized keyboard event: a Windows virtual-key code going down or up.</summary>
public readonly record struct KeyEvent(ushort VirtualKey, bool KeyUp);

/// <summary>
/// Builds the exact key-down/key-up event sequence that synthesizes a
/// <see cref="KeyCombo"/> through the Windows input queue: modifiers go down in
/// canonical order (Ctrl, Alt, Shift, Win), the primary key goes down and up,
/// then modifiers come back up in reverse order. Pure logic — no Win32 calls —
/// so the emitted sequence is unit-testable in CI and the Win32 sender stays a
/// thin P/Invoke wrapper.
/// </summary>
public static class PasteKeySequence
{
    /// <summary>Canonical press order for modifiers, matching how users type chords.</summary>
    private static readonly KeyModifiers[] ModifierOrder =
    {
        KeyModifiers.Ctrl,
        KeyModifiers.Alt,
        KeyModifiers.Shift,
        KeyModifiers.Win,
    };

    /// <summary>
    /// Builds the ordered events for <paramref name="combo"/>. The sequence is
    /// balanced by construction: every key-down is paired with a later key-up,
    /// so a complete send can never leave modifier state behind.
    /// </summary>
    public static IReadOnlyList<KeyEvent> Build(KeyCombo combo)
    {
        var modifiers = ModifierOrder.Where(modifier => combo.Modifiers.HasFlag(modifier)).ToArray();
        var key = ToVirtualKey(combo.Key);

        var events = new List<KeyEvent>(2 * (modifiers.Length + 1));
        foreach (var modifier in modifiers)
        {
            events.Add(new KeyEvent(ModifierVirtualKey(modifier), KeyUp: false));
        }

        events.Add(new KeyEvent(key, KeyUp: false));
        events.Add(new KeyEvent(key, KeyUp: true));

        for (var i = modifiers.Length - 1; i >= 0; i--)
        {
            events.Add(new KeyEvent(ModifierVirtualKey(modifiers[i]), KeyUp: true));
        }

        return events;
    }

    /// <summary>Maps a single key token ("V", "F5", "INSERT", ...) to its virtual-key code.</summary>
    /// <exception cref="ArgumentException">The key has no virtual-key mapping.</exception>
    public static ushort ToVirtualKey(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new ArgumentException("Key must not be empty.", nameof(key));
        }

        if (key.Length == 1)
        {
            var c = key[0];
            if (c is >= 'A' and <= 'Z')
            {
                return (ushort)(VirtualKeyCodes.A + (c - 'A'));
            }

            if (c is >= '0' and <= '9')
            {
                return (ushort)(VirtualKeyCodes.D0 + (c - '0'));
            }
        }

        if (key.Length > 1 && key[0] == 'F' && int.TryParse(key.AsSpan(1), out var function) && function is >= 1 and <= 24)
        {
            return (ushort)(VirtualKeyCodes.F1 + (function - 1));
        }

        return key switch
        {
            "ENTER" or "RETURN" => VirtualKeyCodes.Return,
            "TAB" => VirtualKeyCodes.Tab,
            "SPACE" => VirtualKeyCodes.Space,
            "ESC" or "ESCAPE" => VirtualKeyCodes.Escape,
            "INSERT" => VirtualKeyCodes.Insert,
            "DELETE" => VirtualKeyCodes.Delete,
            "BACKSPACE" => VirtualKeyCodes.Back,
            "HOME" => VirtualKeyCodes.Home,
            "END" => VirtualKeyCodes.End,
            "PAGEUP" => VirtualKeyCodes.PageUp,
            "PAGEDOWN" => VirtualKeyCodes.PageDown,
            "UP" => VirtualKeyCodes.Up,
            "DOWN" => VirtualKeyCodes.Down,
            "LEFT" => VirtualKeyCodes.Left,
            "RIGHT" => VirtualKeyCodes.Right,
            _ => throw new ArgumentException($"Key '{key}' has no virtual-key mapping.", nameof(key)),
        };
    }

    /// <summary>Maps a single modifier flag to its virtual-key code.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a single modifier flag.</exception>
    public static ushort ModifierVirtualKey(KeyModifiers modifier) => modifier switch
    {
        KeyModifiers.Ctrl => VirtualKeyCodes.Control,
        KeyModifiers.Alt => VirtualKeyCodes.Menu,
        KeyModifiers.Shift => VirtualKeyCodes.Shift,
        KeyModifiers.Win => VirtualKeyCodes.LeftWindows,
        _ => throw new ArgumentOutOfRangeException(nameof(modifier), modifier, "Not a single modifier flag."),
    };
}

/// <summary>Windows virtual-key codes (WinUser.h) used by the paste engine.</summary>
public static class VirtualKeyCodes
{
    public const ushort Back = 0x08;       // VK_BACK
    public const ushort Tab = 0x09;        // VK_TAB
    public const ushort Return = 0x0D;     // VK_RETURN
    public const ushort Shift = 0x10;      // VK_SHIFT
    public const ushort Control = 0x11;    // VK_CONTROL
    public const ushort Menu = 0x12;       // VK_MENU (Alt)
    public const ushort Escape = 0x1B;     // VK_ESCAPE
    public const ushort Space = 0x20;      // VK_SPACE
    public const ushort PageUp = 0x21;     // VK_PRIOR
    public const ushort PageDown = 0x22;   // VK_NEXT
    public const ushort End = 0x23;        // VK_END
    public const ushort Home = 0x24;       // VK_HOME
    public const ushort Left = 0x25;       // VK_LEFT
    public const ushort Up = 0x26;         // VK_UP
    public const ushort Right = 0x27;      // VK_RIGHT
    public const ushort Down = 0x28;       // VK_DOWN
    public const ushort Insert = 0x2D;     // VK_INSERT
    public const ushort Delete = 0x2E;     // VK_DELETE
    public const ushort D0 = 0x30;         // VK_0 .. VK_9 are contiguous
    public const ushort A = 0x41;          // VK_A .. VK_Z are contiguous
    public const ushort LeftWindows = 0x5B; // VK_LWIN
    public const ushort F1 = 0x70;         // VK_F1 .. VK_F24 are contiguous
}
