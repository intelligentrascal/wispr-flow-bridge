using System.Reflection;

namespace FlowBridge;

/// <summary>
/// Static identity of the application. Kept in one place so the tray icon,
/// context menu, and tests all share the same strings.
/// </summary>
public static class AppInfo
{
    public const string Name = "Flow Bridge";

    /// <summary>Shown as the tray tooltip. Kept short — Windows truncates long tooltips.</summary>
    public const string Tooltip = "Flow Bridge — Wispr Flow → WSL terminal paste";

    /// <summary>Assembly version, e.g. "0.1.0".</summary>
    public static string Version =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
}
