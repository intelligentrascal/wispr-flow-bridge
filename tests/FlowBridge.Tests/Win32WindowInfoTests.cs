using FlowBridge.Core;
using FlowBridge.Win32;
using Xunit;

namespace FlowBridge.Tests;

/// <summary>
/// Smoke tests for the real Win32 window observation. These run on any Windows
/// box with a desktop session (including CI runners) and only assert the
/// defensive contract: resolution never throws, and a resolved window carries
/// a process identity. The matching semantics themselves are covered at the
/// decision-core seam (DecisionCoreTests) — the Win32 layer stays thin.
/// </summary>
public class Win32WindowInfoTests
{
    [Fact]
    public void GetForegroundWindow_ResolvesWithoutThrowing()
    {
        var window = new Win32WindowInfo().GetForegroundWindow();

        Assert.IsType<WindowInfo>(window);
        if (window.ProcessName is not null)
        {
            // A resolved foreground window must carry a usable process identity.
            Assert.NotEmpty(window.ProcessName);
        }
    }
}
