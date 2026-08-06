using FlowBridge.Core;
using Xunit;

namespace FlowBridge.Tests;

public class KeyComboTests
{
    [Theory]
    [InlineData("Ctrl+Shift+V", KeyModifiers.Ctrl | KeyModifiers.Shift, "V")]
    [InlineData("Ctrl+Alt+V", KeyModifiers.Ctrl | KeyModifiers.Alt, "V")]
    [InlineData("Shift+F5", KeyModifiers.Shift, "F5")]
    [InlineData("V", KeyModifiers.None, "V")]
    [InlineData("ctrl+shift+v", KeyModifiers.Ctrl | KeyModifiers.Shift, "V")]
    [InlineData("Ctrl+Insert", KeyModifiers.Ctrl, "INSERT")]
    public void TryParse_ValidInput_ParsesModifiersAndKey(string input, KeyModifiers expectedModifiers, string expectedKey)
    {
        Assert.True(KeyCombo.TryParse(input, out var combo));
        Assert.NotNull(combo);
        Assert.Equal(expectedModifiers, combo!.Modifiers);
        Assert.Equal(expectedKey, combo.Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Bogus+Key")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Shift")]
    public void TryParse_InvalidInput_ReturnsFalse(string? input)
    {
        Assert.False(KeyCombo.TryParse(input, out _));
    }

    [Fact]
    public void ParseOrDefault_InvalidInput_UsesFallback()
    {
        var fallback = new KeyCombo(KeyModifiers.Ctrl | KeyModifiers.Shift, "V");
        var combo = KeyCombo.ParseOrDefault("Not+A+Key", fallback);
        Assert.Equal(fallback, combo);
    }
}
