using System.Text.Json;
using FlowBridge.Core;

namespace FlowBridge.Config;

public enum ConfigLoadSource { AppData, ExeDirectory, Defaults }

/// <summary>Outcome of a config load: the resolved config, where it came from, and any warnings.</summary>
public sealed record ConfigLoadResult(FlowBridgeConfig Config, ConfigLoadSource Source, IReadOnlyList<string> Warnings);

/// <summary>
/// Loads and validates flow-bridge.json. Precedence: <c>%APPDATA%\FlowBridge</c>,
/// then the executable's directory, then <see cref="FlowBridgeConfig.Defaults"/>.
/// Never throws on bad input — malformed or invalid files fall back to defaults
/// with a warning so the app always starts.
/// </summary>
public static class ConfigLoader
{
    private const string FileName = "flow-bridge.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <param name="appDataDir">%APPDATA%\FlowBridge directory (may not exist).</param>
    /// <param name="exeDir">Directory containing FlowBridge.exe.</param>
    public static ConfigLoadResult Load(string appDataDir, string exeDir)
    {
        foreach (var (dir, source) in new[]
                 {
                     (appDataDir, ConfigLoadSource.AppData),
                     (exeDir, ConfigLoadSource.ExeDirectory),
                 })
        {
            if (string.IsNullOrWhiteSpace(dir))
            {
                continue;
            }

            var path = Path.Combine(dir, FileName);
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                var json = File.ReadAllText(path);
                return Parse(json, source, path);
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                var problem = ex is JsonException ? "is malformed" : "could not be read";
                return Fallback(source, $"flow-bridge.json at '{path}' {problem} ({ex.Message}); using defaults.");
            }
        }

        return new ConfigLoadResult(FlowBridgeConfig.Defaults, ConfigLoadSource.Defaults, Array.Empty<string>());
    }

    private static ConfigLoadResult Parse(string json, ConfigLoadSource source, string path)
    {
        var dto = JsonSerializer.Deserialize<ConfigDto>(json, JsonOptions)
                  ?? throw new JsonException("config file is null");

        var warnings = new List<string>();
        var config = Build(dto, warnings);
        return new ConfigLoadResult(config, source, warnings);
    }

    private static FlowBridgeConfig Build(ConfigDto dto, List<string> warnings)
    {
        var defaults = FlowBridgeConfig.Defaults;

        var autoPaste = dto.AutoPaste ?? defaults.AutoPaste;
        var suppressNotifications = dto.SuppressNotifications ?? defaults.SuppressNotifications;

        var gracePeriodMs = dto.GracePeriodMs ?? defaults.GracePeriodMs;
        if (gracePeriodMs < 0)
        {
            warnings.Add($"gracePeriodMs must be >= 0; using default {defaults.GracePeriodMs}.");
            gracePeriodMs = defaults.GracePeriodMs;
        }

        var hotkey = dto.Hotkey ?? defaults.Hotkey;
        if (!KeyCombo.TryParse(hotkey, out _))
        {
            warnings.Add($"hotkey '{hotkey}' is not a valid keybinding; using default '{defaults.Hotkey}'.");
            hotkey = defaults.Hotkey;
        }

        var wisprProcessNames = (dto.WisprProcessNames ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToList();
        if (dto.WisprProcessNames is not null && wisprProcessNames.Count == 0)
        {
            warnings.Add("wisprProcessNames is empty or all blank; using default.");
            wisprProcessNames = defaults.WisprProcessNames.ToList();
        }

        var terminals = new List<TerminalConfig>();
        if (dto.Terminals is not null)
        {
            foreach (var terminal in dto.Terminals)
            {
                if (string.IsNullOrWhiteSpace(terminal.ProcessName))
                {
                    warnings.Add($"terminal '{terminal.Name ?? "<unnamed>"}' has no processName; skipped.");
                    continue;
                }

                var pasteKey = string.IsNullOrWhiteSpace(terminal.PasteKey)
                    ? KeybindingMap.DefaultPasteKey
                    : terminal.PasteKey;
                if (!KeyCombo.TryParse(pasteKey, out _))
                {
                    warnings.Add($"terminal '{terminal.Name}' has invalid pasteKey '{terminal.PasteKey}'; using default '{KeybindingMap.DefaultPasteKey}'.");
                    pasteKey = KeybindingMap.DefaultPasteKey;
                }

                var windowClass = NormalizeWindowPattern(terminal.WindowClass);
                if (terminal.WindowClass is not null && windowClass is null)
                {
                    warnings.Add($"terminal '{terminal.Name}' has a blank windowClass; ignoring it.");
                }

                var windowTitle = NormalizeWindowPattern(terminal.WindowTitle);
                if (terminal.WindowTitle is not null && windowTitle is null)
                {
                    warnings.Add($"terminal '{terminal.Name}' has a blank windowTitle; ignoring it.");
                }

                terminals.Add(new TerminalConfig(terminal.Name ?? terminal.ProcessName, terminal.ProcessName, pasteKey, windowClass, windowTitle));
            }
        }

        if (terminals.Count == 0)
        {
            warnings.Add("no usable terminals configured; using defaults.");
            terminals = defaults.Terminals.ToList();
        }

        return new FlowBridgeConfig(autoPaste, gracePeriodMs, suppressNotifications, hotkey, wisprProcessNames, terminals);
    }

    private static string? NormalizeWindowPattern(string? pattern) =>
        string.IsNullOrWhiteSpace(pattern) ? null : pattern.Trim();

    private static ConfigLoadResult Fallback(ConfigLoadSource source, string warning) =>
        new(FlowBridgeConfig.Defaults, source, new[] { warning });

    private sealed class ConfigDto
    {
        public bool? AutoPaste { get; set; }
        public int? GracePeriodMs { get; set; }
        public bool? SuppressNotifications { get; set; }
        public string? Hotkey { get; set; }
        public List<string>? WisprProcessNames { get; set; }
        public List<TerminalDto>? Terminals { get; set; }
    }

    private sealed class TerminalDto
    {
        public string? Name { get; set; }
        public string? ProcessName { get; set; }
        public string? PasteKey { get; set; }
        public string? WindowClass { get; set; }
        public string? WindowTitle { get; set; }
    }
}
