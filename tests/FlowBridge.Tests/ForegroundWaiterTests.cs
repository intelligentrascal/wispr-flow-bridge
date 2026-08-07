using FlowBridge.Config;
using FlowBridge.Core;
using FlowBridge.Win32;
using Xunit;

namespace FlowBridge.Tests;

public class ForegroundWaiterTests
{
    private static readonly FlowBridgeConfig Config = FlowBridgeConfig.Defaults;

    private sealed class FakeWindows : IWindowInfo
    {
        private readonly WindowInfo[] _sequence;
        private int _index;

        public FakeWindows(params WindowInfo[] sequence) => _sequence = sequence;

        public WindowInfo GetForegroundWindow() =>
            _sequence[Math.Min(_index++, _sequence.Length - 1)];
    }

    private static WindowInfo Focused(string process) => new(process, null, null);

    // Terminal focused immediately → returned
    [Fact]
    public void Wait_KnownTerminalFocusedImmediately_ReturnsIt()
    {
        var windows = new FakeWindows(Focused("alacritty.exe"));

        var result = ForegroundWaiter.WaitForKnownTerminal(windows, Config, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(5));

        Assert.NotNull(result);
        Assert.Equal("alacritty.exe", result.Value.ProcessName);
    }

    // Terminal gains focus after a couple of polls (grace period) → returned
    [Fact]
    public void Wait_TerminalGainsFocusWithinBudget_ReturnsIt()
    {
        var windows = new FakeWindows(Focused("chrome.exe"), Focused("chrome.exe"), Focused("wezterm-gui.exe"), Focused("wezterm-gui.exe"));

        var result = ForegroundWaiter.WaitForKnownTerminal(windows, Config, TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(5));

        Assert.NotNull(result);
        Assert.Equal("wezterm-gui.exe", result.Value.ProcessName);
    }

    // No known terminal gains focus within the budget → null (give up)
    [Fact]
    public void Wait_NoTerminalWithinBudget_ReturnsNull()
    {
        var windows = new FakeWindows(Focused("chrome.exe"));

        var result = ForegroundWaiter.WaitForKnownTerminal(windows, Config, TimeSpan.FromMilliseconds(30), TimeSpan.FromMilliseconds(5));

        Assert.Null(result);
    }

    // Empty budget → single probe, no waiting
    [Fact]
    public void Wait_ZeroBudget_ProbesOnceAndGivesUp()
    {
        var windows = new FakeWindows(Focused("chrome.exe"));

        var result = ForegroundWaiter.WaitForKnownTerminal(windows, Config, TimeSpan.Zero, TimeSpan.FromMilliseconds(5));

        Assert.Null(result);
    }
}
