using Microsoft.Win32;

namespace FlowBridge.Config;

/// <summary>
/// Registers and removes the HKCU Run entry so Flow Bridge starts with Windows.
/// Per-user (HKCU), so no administrator rights are required. The value is the
/// quoted path to the executable, under the standard
/// <c>Software\Microsoft\Windows\CurrentVersion\Run</c> key.
/// </summary>
public sealed class AutoStartManager
{
    public const string ValueName = "FlowBridge";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private readonly string _exePath;

    public AutoStartManager(string exePath) => _exePath = exePath;

    /// <summary>True when the Run entry exists and points at this executable.</summary>
    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(ValueName) is string value
               && string.Equals(value, QuotedPath(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Writes (or overwrites) the Run entry.</summary>
    public void Enable()
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        key.SetValue(ValueName, QuotedPath());
    }

    /// <summary>Removes the Run entry. No-op when it does not exist.</summary>
    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    private string QuotedPath() => $"\"{_exePath}\"";
}
