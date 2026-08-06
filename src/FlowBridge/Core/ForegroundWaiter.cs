using FlowBridge.Config;
using FlowBridge.Win32;

namespace FlowBridge.Core;

/// <summary>
/// Implements the grace period as a foreground-wait loop budget (per SPEC):
/// after a Wispr Flow clipboard event, Wispr's own window is usually still
/// foreground — poll the foreground window until a known terminal is focused,
/// giving up after the budget. A fixed delay would be insufficient.
/// </summary>
public static class ForegroundWaiter
{
    /// <summary>
    /// Polls until a configured terminal owns the foreground, or the budget runs out.
    /// </summary>
    /// <returns>The terminal window, or null when no terminal gained focus in time.</returns>
    public static WindowInfo? WaitForKnownTerminal(
        IWindowInfo windows,
        FlowBridgeConfig config,
        TimeSpan budget,
        TimeSpan pollInterval)
    {
        var deadline = DateTime.UtcNow + (budget > TimeSpan.Zero ? budget : TimeSpan.Zero);

        do
        {
            var window = windows.GetForegroundWindow();
            if (DecisionCore.TryGetTerminal(window, config) is not null)
            {
                return window;
            }

            if (DateTime.UtcNow >= deadline)
            {
                return null;
            }

            if (pollInterval > TimeSpan.Zero)
            {
                Thread.Sleep(pollInterval);
            }
        }
        while (true);
    }
}
