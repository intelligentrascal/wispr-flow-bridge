using FlowBridge.Config;

namespace FlowBridge.Core;

/// <summary>
/// The decision core — the project's single highest-value testing seam.
/// Pure logic, no Win32 calls: given clipboard and window snapshots and the
/// config, decide whether to paste and with what keybinding.
/// </summary>
public static class DecisionCore
{
    public static PasteDecision Decide(ClipboardInfo clipboard, WindowInfo foreground, FlowBridgeConfig config)
    {
        if (!config.AutoPaste)
        {
            return new PasteDecision(false, null, PasteDecisionReason.NoAutoPaste);
        }

        if (!clipboard.HasText)
        {
            return new PasteDecision(false, null, PasteDecisionReason.NonTextClipboard);
        }

        if (!IsWisprSource(clipboard.OwnerProcess, config.WisprProcessNames))
        {
            return new PasteDecision(false, null, PasteDecisionReason.NotWisprSource);
        }

        var terminal = TryGetTerminal(foreground, config);
        if (terminal is null)
        {
            return new PasteDecision(false, null, PasteDecisionReason.UnknownTerminal);
        }

        return new PasteDecision(true, KeybindingMap.Resolve(terminal), PasteDecisionReason.Pasted);
    }

    /// <summary>True when the clipboard owner matches any configured Wispr process name.</summary>
    public static bool IsWisprSource(string? ownerProcess, IReadOnlyList<string> wisprProcessNames) =>
        !string.IsNullOrWhiteSpace(ownerProcess)
        && wisprProcessNames.Any(name => NamesEqual(name, ownerProcess));

    /// <summary>
    /// Finds the configured terminal matching the foreground window.
    /// Primary signal: the window's owning process executable name. If no terminal
    /// matches by process, falls back to per-terminal window class/title patterns —
    /// for terminals that host their input in a child window owned by a different
    /// process (e.g. a conhost-style host window), where the process name of the
    /// foreground window is not the terminal's own.
    /// </summary>
    public static TerminalConfig? TryGetTerminal(WindowInfo foreground, FlowBridgeConfig config)
    {
        if (!string.IsNullOrWhiteSpace(foreground.ProcessName))
        {
            var byProcess = config.Terminals.FirstOrDefault(terminal => NamesEqual(terminal.ProcessName, foreground.ProcessName));
            if (byProcess is not null)
            {
                return byProcess;
            }
        }

        return config.Terminals.FirstOrDefault(terminal => MatchesWindowPattern(terminal, foreground));
    }

    /// <summary>
    /// True when the terminal's configured window class/title patterns match the
    /// window. Patterns are case-insensitive substring matches; a terminal with
    /// neither pattern configured never matches via this path.
    /// </summary>
    public static bool MatchesWindowPattern(TerminalConfig terminal, WindowInfo foreground)
    {
        var hasClass = !string.IsNullOrWhiteSpace(terminal.WindowClass);
        var hasTitle = !string.IsNullOrWhiteSpace(terminal.WindowTitle);
        if (!hasClass && !hasTitle)
        {
            return false;
        }

        if (hasClass && foreground.WindowClass?.Contains(terminal.WindowClass!, StringComparison.OrdinalIgnoreCase) == true)
        {
            return true;
        }

        return hasTitle && foreground.Title?.Contains(terminal.WindowTitle!, StringComparison.OrdinalIgnoreCase) == true;
    }

    /// <summary>
    /// Process-name equality, case-insensitive and tolerant of the ".exe"
    /// extension — GetWindowThreadProcessId may report either form.
    /// </summary>
    private static bool NamesEqual(string a, string b) =>
        string.Equals(StripExe(a), StripExe(b), StringComparison.OrdinalIgnoreCase);

    private static string StripExe(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
}
