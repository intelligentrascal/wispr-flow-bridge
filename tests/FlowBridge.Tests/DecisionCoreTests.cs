using FlowBridge.Config;
using FlowBridge.Core;
using Xunit;

namespace FlowBridge.Tests;

public class DecisionCoreTests
{
    private static readonly FlowBridgeConfig Config = new(
        AutoPaste: true,
        GracePeriodMs: 150,
        SuppressNotifications: false,
        Hotkey: "Ctrl+Alt+V",
        WisprProcessNames: new[] { "Wispr Flow.exe" },
        Terminals: new[]
        {
            new TerminalConfig("Alacritty", "alacritty.exe", "Ctrl+Shift+V"),
            new TerminalConfig("WezTerm", "WezTerm.exe", "Ctrl+Shift+V"),
            new TerminalConfig("Windows Terminal", "WindowsTerminal.exe", "Ctrl+Insert"),
        });

    private static ClipboardInfo WisprClipboard(bool hasText = true) => new("Wispr Flow.exe", hasText);

    private static WindowInfo Focused(string? process) => new(process, null, null);

    // Wispr-owned clipboard + focused Alacritty → paste with Ctrl+Shift+V
    [Fact]
    public void Decide_WisprClipboardAndKnownTerminal_PastesWithTerminalKeybinding()
    {
        var decision = DecisionCore.Decide(WisprClipboard(), Focused("alacritty.exe"), Config);

        Assert.True(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.Pasted, decision.Reason);
        Assert.Equal(KeyModifiers.Ctrl | KeyModifiers.Shift, decision.Keybinding!.Modifiers);
        Assert.Equal("V", decision.Keybinding.Key);
    }

    // Per-terminal paste key from config (Windows Terminal uses Ctrl+Insert here)
    [Fact]
    public void Decide_WisprClipboardAndTerminalWithCustomKey_ResolvesPerTerminalKey()
    {
        var decision = DecisionCore.Decide(WisprClipboard(), Focused("WindowsTerminal.exe"), Config);

        Assert.True(decision.ShouldPaste);
        Assert.Equal(KeyModifiers.Ctrl, decision.Keybinding!.Modifiers);
        Assert.Equal("INSERT", decision.Keybinding.Key);
    }

    // Non-Wispr clipboard + focused terminal → no paste
    [Fact]
    public void Decide_NonWisprClipboardAndTerminal_DoesNotPaste()
    {
        var decision = DecisionCore.Decide(new ClipboardInfo("explorer.exe", true), Focused("alacritty.exe"), Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NotWisprSource, decision.Reason);
        Assert.Null(decision.Keybinding);
    }

    // Wispr clipboard + focused browser → no paste
    [Fact]
    public void Decide_WisprClipboardAndNonTerminal_DoesNotPaste()
    {
        var decision = DecisionCore.Decide(WisprClipboard(), Focused("chrome.exe"), Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.UnknownTerminal, decision.Reason);
    }

    // Non-text clipboard (image/file) → no paste
    [Fact]
    public void Decide_NonTextClipboard_DoesNotPaste()
    {
        var decision = DecisionCore.Decide(WisprClipboard(hasText: false), Focused("alacritty.exe"), Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NonTextClipboard, decision.Reason);
    }

    // Unknown terminal not in config → no paste, with the UnknownTerminal reason
    [Fact]
    public void Decide_UnknownTerminal_DoesNotPasteWithUnknownTerminalReason()
    {
        var decision = DecisionCore.Decide(WisprClipboard(), Focused("weirdterminal.exe"), Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.UnknownTerminal, decision.Reason);
    }

    // autoPaste=false → no paste
    [Fact]
    public void Decide_AutoPasteDisabled_DoesNotPaste()
    {
        var disabled = Config with { AutoPaste = false };
        var decision = DecisionCore.Decide(WisprClipboard(), Focused("alacritty.exe"), disabled);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NoAutoPaste, decision.Reason);
    }

    // Ownership detection must be case-insensitive (Electron may set different casing)
    [Fact]
    public void Decide_OwnerProcessNameMatchesCaseInsensitively()
    {
        var decision = DecisionCore.Decide(new ClipboardInfo("wispr flow.exe", true), Focused("alacritty.exe"), Config);
        Assert.True(decision.ShouldPaste);
    }

    // Foreground process match is case-insensitive
    [Fact]
    public void Decide_ForegroundProcessMatchesCaseInsensitively()
    {
        var decision = DecisionCore.Decide(WisprClipboard(), Focused("ALACRITTY.EXE"), Config);
        Assert.True(decision.ShouldPaste);
    }

    // Foreground process may be reported with or without the .exe extension
    [Fact]
    public void Decide_ForegroundProcessMatchesWithOrWithoutExtension()
    {
        Assert.True(DecisionCore.Decide(WisprClipboard(), Focused("alacritty"), Config).ShouldPaste);
        Assert.True(DecisionCore.Decide(WisprClipboard(), Focused("alacritty.exe"), Config).ShouldPaste);
    }

    // Wispr process names list is also case-insensitive
    [Fact]
    public void Decide_WisprProcessListMatchesCaseInsensitively()
    {
        var config = Config with { WisprProcessNames = new[] { "WISPR FLOW.EXE" } };
        Assert.True(DecisionCore.Decide(new ClipboardInfo("Wispr Flow.exe", true), Focused("alacritty.exe"), config).ShouldPaste);
    }

    // Multi-process Electron: any listed helper process is a valid Wispr source
    [Fact]
    public void Decide_AnyListedElectronHelper_Pastes()
    {
        var config = Config with
        {
            WisprProcessNames = new[]
            {
                "Wispr Flow.exe",
                "Wispr Flow Helper.exe",
                "Wispr Flow Helper (Renderer).exe",
                "Wispr Flow Helper (GPU).exe",
                "Wispr Flow Helper (Utility).exe",
            },
        };

        foreach (var owner in config.WisprProcessNames)
        {
            var decision = DecisionCore.Decide(new ClipboardInfo(owner, true), Focused("alacritty.exe"), config);
            Assert.True(decision.ShouldPaste, $"owner '{owner}' should be treated as a Wispr source");
        }
    }

    // An unlisted helper process is not a Wispr source — config must name it explicitly
    [Fact]
    public void Decide_UnlistedHelperProcess_DoesNotPaste()
    {
        var decision = DecisionCore.Decide(new ClipboardInfo("Wispr Flow Helper.exe", true), Focused("alacritty.exe"), Config);

        Assert.False(decision.ShouldPaste);
        Assert.Equal(PasteDecisionReason.NotWisprSource, decision.Reason);
    }
}
