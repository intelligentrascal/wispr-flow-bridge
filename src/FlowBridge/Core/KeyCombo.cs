namespace FlowBridge.Core;

/// <summary>Modifier keys for a keybinding. Flags so combos compose.</summary>
[Flags]
public enum KeyModifiers
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>
/// A parsed keybinding such as "Ctrl+Shift+V". Modifiers are flags; <see cref="Key"/>
/// is the primary key in upper case ("V", "F5", "INSERT", "ENTER", ...).
/// </summary>
public sealed record KeyCombo(KeyModifiers Modifiers, string Key)
{
    /// <summary>
    /// Parses "Ctrl+Shift+V" style strings. Modifiers (Ctrl, Alt, Shift, Win/Windows)
    /// are case-insensitive and may be omitted; the final token is the key.
    /// </summary>
    public static bool TryParse(string? input, out KeyCombo? combo)
    {
        combo = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var parts = input.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return false;
        }

        var modifiers = KeyModifiers.None;
        foreach (var part in parts.AsSpan(0, parts.Length - 1))
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl":
                    modifiers |= KeyModifiers.Ctrl;
                    break;
                case "alt":
                    modifiers |= KeyModifiers.Alt;
                    break;
                case "shift":
                    modifiers |= KeyModifiers.Shift;
                    break;
                case "win":
                case "windows":
                    modifiers |= KeyModifiers.Win;
                    break;
                default:
                    return false;
            }
        }

        var key = parts[^1].ToUpperInvariant();
        if (!IsValidKey(key))
        {
            return false;
        }

        combo = new KeyCombo(modifiers, key);
        return true;
    }

    /// <summary>Parses <paramref name="input"/>, falling back to <paramref name="fallback"/> when unparseable.</summary>
    public static KeyCombo ParseOrDefault(string? input, KeyCombo fallback) =>
        TryParse(input, out var combo) ? combo! : fallback;

    private static bool IsValidKey(string key) =>
        (key.Length == 1 && (char.IsAsciiLetter(key[0]) || char.IsAsciiDigit(key[0])))
        || NamedKeys.Contains(key);

    private static readonly HashSet<string> NamedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "ENTER", "RETURN", "TAB", "SPACE", "ESC", "ESCAPE",
        "INSERT", "DELETE", "BACKSPACE", "HOME", "END",
        "PAGEUP", "PAGEDOWN", "UP", "DOWN", "LEFT", "RIGHT",
    }.Concat(Enumerable.Range(1, 24).Select(i => $"F{i}"))
     .ToHashSet(StringComparer.OrdinalIgnoreCase);
}
