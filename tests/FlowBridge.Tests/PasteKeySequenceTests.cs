using FlowBridge.Core;
using Xunit;

namespace FlowBridge.Tests;

public class PasteKeySequenceTests
{
    private static KeyCombo Combo(KeyModifiers modifiers, string key) => new(modifiers, key);

    // Ctrl+Shift+V → Ctrl down, Shift down, V down, V up, Shift up, Ctrl up
    [Fact]
    public void Build_CtrlShiftV_EmitsCanonicalDownUpOrder()
    {
        var events = PasteKeySequence.Build(Combo(KeyModifiers.Ctrl | KeyModifiers.Shift, "V"));

        Assert.Equal(new[]
        {
            new KeyEvent(VirtualKeyCodes.Control, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.Shift, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.A + ('V' - 'A'), KeyUp: false),
            new KeyEvent(VirtualKeyCodes.A + ('V' - 'A'), KeyUp: true),
            new KeyEvent(VirtualKeyCodes.Shift, KeyUp: true),
            new KeyEvent(VirtualKeyCodes.Control, KeyUp: true),
        }, events);
    }

    // No modifiers → just the key down and up
    [Fact]
    public void Build_NoModifiers_EmitsSingleKeyDownUp()
    {
        var events = PasteKeySequence.Build(Combo(KeyModifiers.None, "V"));

        Assert.Equal(new[]
        {
            new KeyEvent(VirtualKeyCodes.A + ('V' - 'A'), KeyUp: false),
            new KeyEvent(VirtualKeyCodes.A + ('V' - 'A'), KeyUp: true),
        }, events);
    }

    // Named keys resolve to their virtual-key codes (Ctrl+Insert is Windows Terminal's paste)
    [Fact]
    public void Build_CtrlInsert_UsesNamedKeyVirtualCode()
    {
        var events = PasteKeySequence.Build(Combo(KeyModifiers.Ctrl, "INSERT"));

        Assert.Equal(new[]
        {
            new KeyEvent(VirtualKeyCodes.Control, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.Insert, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.Insert, KeyUp: true),
            new KeyEvent(VirtualKeyCodes.Control, KeyUp: true),
        }, events);
    }

    // All four modifiers → pressed in canonical order, released in reverse order
    [Fact]
    public void Build_AllFourModifiers_ReleasesInReversePressOrder()
    {
        var combo = Combo(KeyModifiers.Ctrl | KeyModifiers.Alt | KeyModifiers.Shift | KeyModifiers.Win, "V");
        var events = PasteKeySequence.Build(combo);

        Assert.Equal(new[]
        {
            new KeyEvent(VirtualKeyCodes.Control, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.Menu, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.Shift, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.LeftWindows, KeyUp: false),
            new KeyEvent(VirtualKeyCodes.A + ('V' - 'A'), KeyUp: false),
            new KeyEvent(VirtualKeyCodes.A + ('V' - 'A'), KeyUp: true),
            new KeyEvent(VirtualKeyCodes.LeftWindows, KeyUp: true),
            new KeyEvent(VirtualKeyCodes.Shift, KeyUp: true),
            new KeyEvent(VirtualKeyCodes.Menu, KeyUp: true),
            new KeyEvent(VirtualKeyCodes.Control, KeyUp: true),
        }, events);
    }

    // Digit keys map to VK_0..VK_9
    [Fact]
    public void Build_DigitKey_MapsToDigitVirtualCode()
    {
        var events = PasteKeySequence.Build(Combo(KeyModifiers.Ctrl, "9"));

        Assert.Contains(events, e => e.VirtualKey == VirtualKeyCodes.D0 + 9 && !e.KeyUp);
    }

    // Function keys map to VK_F1..VK_F24
    [Fact]
    public void Build_FunctionKey_MapsToFunctionVirtualCode()
    {
        var events = PasteKeySequence.Build(Combo(KeyModifiers.Shift, "F5"));

        Assert.Contains(events, e => e.VirtualKey == VirtualKeyCodes.F1 + 4 && !e.KeyUp);
    }

    // Every combo that passes config parsing yields a balanced sequence: each
    // key-down is paired with a later key-up, so no residual modifier state.
    [Theory]
    [InlineData("Ctrl+Shift+V", KeyModifiers.Ctrl | KeyModifiers.Shift, "V")]
    [InlineData("Ctrl+Alt+V", KeyModifiers.Ctrl | KeyModifiers.Alt, "V")]
    [InlineData("Shift+F5", KeyModifiers.Shift, "F5")]
    [InlineData("Ctrl+Insert", KeyModifiers.Ctrl, "INSERT")]
    [InlineData("V", KeyModifiers.None, "V")]
    [InlineData("Ctrl+Shift+Alt+Win+ENTER", KeyModifiers.Ctrl | KeyModifiers.Shift | KeyModifiers.Alt | KeyModifiers.Win, "ENTER")]
    [InlineData("Alt+PAGEUP", KeyModifiers.Alt, "PAGEUP")]
    public void Build_AnyCombo_IsBalancedWithNoResidualState(string _, KeyModifiers modifiers, string key)
    {
        var events = PasteKeySequence.Build(Combo(modifiers, key));

        for (var i = 0; i < events.Count; i++)
        {
            var down = events[i];
            if (down.KeyUp)
            {
                continue;
            }

            // A matching key-up must exist later in the sequence (LIFO pairing).
            var upIndex = -1;
            for (var j = i + 1; j < events.Count; j++)
            {
                if (events[j].VirtualKey == down.VirtualKey && events[j].KeyUp)
                {
                    upIndex = j;
                    break;
                }
            }

            Assert.True(upIndex > i, $"Key 0x{down.VirtualKey:X2} down at {i} has no matching key-up.");
        }

        Assert.Equal(events.Count(e => !e.KeyUp), events.Count(e => e.KeyUp));
    }

    [Theory]
    [InlineData("ENTER", 0x0D)]
    [InlineData("RETURN", 0x0D)]
    [InlineData("TAB", 0x09)]
    [InlineData("SPACE", 0x20)]
    [InlineData("ESC", 0x1B)]
    [InlineData("ESCAPE", 0x1B)]
    [InlineData("INSERT", 0x2D)]
    [InlineData("DELETE", 0x2E)]
    [InlineData("BACKSPACE", 0x08)]
    [InlineData("HOME", 0x24)]
    [InlineData("END", 0x23)]
    [InlineData("PAGEUP", 0x21)]
    [InlineData("PAGEDOWN", 0x22)]
    [InlineData("UP", 0x26)]
    [InlineData("DOWN", 0x28)]
    [InlineData("LEFT", 0x25)]
    [InlineData("RIGHT", 0x27)]
    [InlineData("F1", 0x70)]
    [InlineData("F12", 0x7B)]
    [InlineData("F24", 0x87)]
    public void ToVirtualKey_NamedKeys_MapToExpectedCodes(string key, ushort expected)
    {
        Assert.Equal(expected, PasteKeySequence.ToVirtualKey(key));
    }

    [Theory]
    [InlineData("A", 0x41)]
    [InlineData("Z", 0x5A)]
    [InlineData("0", 0x30)]
    [InlineData("9", 0x39)]
    public void ToVirtualKey_LetterAndDigitKeys_MapToExpectedCodes(string key, ushort expected)
    {
        Assert.Equal(expected, PasteKeySequence.ToVirtualKey(key));
    }

    [Theory]
    [InlineData("")]
    [InlineData("NUMLOCK")]
    [InlineData("PRINTSCREEN")]
    [InlineData("F25")]
    public void ToVirtualKey_UnmappableKey_Throws(string key)
    {
        Assert.Throws<ArgumentException>(() => PasteKeySequence.ToVirtualKey(key));
    }

    [Theory]
    [InlineData(KeyModifiers.Ctrl, 0x11)]
    [InlineData(KeyModifiers.Alt, 0x12)]
    [InlineData(KeyModifiers.Shift, 0x10)]
    [InlineData(KeyModifiers.Win, 0x5B)]
    public void ModifierVirtualKey_SingleModifier_MapsToExpectedCode(KeyModifiers modifier, ushort expected)
    {
        Assert.Equal(expected, PasteKeySequence.ModifierVirtualKey(modifier));
    }

    [Fact]
    public void ModifierVirtualKey_MultipleFlags_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PasteKeySequence.ModifierVirtualKey(KeyModifiers.Ctrl | KeyModifiers.Shift));
    }
}
