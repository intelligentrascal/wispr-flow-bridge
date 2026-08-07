using FlowBridge.Config;
using Xunit;

namespace FlowBridge.Tests;

public class ConfigLoaderTests : IDisposable
{
    private readonly string _appDataDir = CreateTempDir();
    private readonly string _exeDir = CreateTempDir();

    public void Dispose()
    {
        TryDelete(_appDataDir);
        TryDelete(_exeDir);
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "flowbridge-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void TryDelete(string dir)
    {
        try { Directory.Delete(dir, recursive: true); } catch { /* best effort */ }
    }

    private static string WriteConfig(string dir, string json)
    {
        var path = Path.Combine(dir, "flow-bridge.json");
        File.WriteAllText(path, json);
        return path;
    }

    // Loads from %APPDATA% first when present
    [Fact]
    public void Load_AppDataFilePresent_UsesAppDataAndHonorsSchema()
    {
        var json = """
        {
          "autoPaste": false,
          "gracePeriodMs": 250,
          "suppressNotifications": true,
          "hotkey": "Ctrl+Alt+F",
          "wisprProcessNames": ["Wispr Flow.exe", "WisprFlow Helper.exe"],
          "terminals": [
            { "name": "Alacritty", "processName": "alacritty.exe", "pasteKey": "Ctrl+Shift+V" },
            { "name": "MyTerm", "processName": "myterm.exe", "pasteKey": "Ctrl+Alt+V" }
          ]
        }
        """;
        WriteConfig(_appDataDir, json);

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.Equal(ConfigLoadSource.AppData, result.Source);
        Assert.Empty(result.Warnings);
        Assert.False(result.Config.AutoPaste);
        Assert.Equal(250, result.Config.GracePeriodMs);
        Assert.True(result.Config.SuppressNotifications);
        Assert.Equal("Ctrl+Alt+F", result.Config.Hotkey);
        Assert.Equal(new[] { "Wispr Flow.exe", "WisprFlow Helper.exe" }, result.Config.WisprProcessNames);
        Assert.Equal(2, result.Config.Terminals.Count);
        Assert.Equal("myterm.exe", result.Config.Terminals[1].ProcessName);
        Assert.Equal("Ctrl+Alt+V", result.Config.Terminals[1].PasteKey);
    }

    // Falls back to next-to-exe when AppData is missing
    [Fact]
    public void Load_AppDataMissing_UsesExeDir()
    {
        WriteConfig(_exeDir, """{ "autoPaste": false }""");

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.Equal(ConfigLoadSource.ExeDirectory, result.Source);
        Assert.False(result.Config.AutoPaste);
    }

    // Falls back to defaults when neither exists, silently
    [Fact]
    public void Load_NoFileFound_UsesDefaultsWithoutWarnings()
    {
        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.Equal(ConfigLoadSource.Defaults, result.Source);
        Assert.Empty(result.Warnings);
        Assert.Equal(FlowBridgeConfig.Defaults, result.Config);
    }

    // Malformed JSON never crashes; falls back to defaults with a warning
    [Fact]
    public void Load_MalformedJson_DefaultsWithWarning()
    {
        WriteConfig(_appDataDir, "{ this is not json !!!");

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.Equal(ConfigLoadSource.AppData, result.Source);
        Assert.Equal(FlowBridgeConfig.Defaults, result.Config);
        var warning = Assert.Single(result.Warnings);
        Assert.Contains("malformed", warning, StringComparison.OrdinalIgnoreCase);
    }

    // Wrong JSON types fall back to defaults with a warning (never crash)
    [Fact]
    public void Load_WrongJsonTypes_DefaultsWithWarning()
    {
        WriteConfig(_appDataDir, """{ "autoPaste": "not-a-bool", "gracePeriodMs": "soon" }""");

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.Equal(FlowBridgeConfig.Defaults, result.Config);
        Assert.NotEmpty(result.Warnings);
    }

    // Partial file merges missing fields with defaults
    [Fact]
    public void Load_PartialFile_MergesWithDefaults()
    {
        WriteConfig(_appDataDir, """{ "autoPaste": false }""");

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.False(result.Config.AutoPaste);
        Assert.Equal(150, result.Config.GracePeriodMs);          // default
        Assert.Equal("Ctrl+Alt+V", result.Config.Hotkey);       // default
        Assert.Equal(4, result.Config.Terminals.Count);         // default terminals
    }

    // Invalid terminal entry (blank process name) is skipped with a warning
    [Fact]
    public void Load_InvalidTerminalEntry_SkippedWithWarning()
    {
        WriteConfig(_appDataDir, """
        {
          "terminals": [
            { "name": "Good", "processName": "good.exe", "pasteKey": "Ctrl+Shift+V" },
            { "name": "Bad", "processName": "", "pasteKey": "Ctrl+Shift+V" }
          ]
        }
        """);

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        var terminal = Assert.Single(result.Config.Terminals);
        Assert.Equal("good.exe", terminal.ProcessName);
        Assert.NotEmpty(result.Warnings);
    }

    // Unparseable hotkey falls back to the default with a warning
    [Fact]
    public void Load_InvalidHotkey_FallsBackToDefaultWithWarning()
    {
        WriteConfig(_appDataDir, """{ "hotkey": "Bogus+Key" }""");

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.Equal("Ctrl+Alt+V", result.Config.Hotkey);
        Assert.NotEmpty(result.Warnings);
    }

    // Negative grace period is rejected with a warning
    [Fact]
    public void Load_NegativeGracePeriod_FallsBackToDefaultWithWarning()
    {
        WriteConfig(_appDataDir, """{ "gracePeriodMs": -5 }""");

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        Assert.Equal(150, result.Config.GracePeriodMs);
        Assert.NotEmpty(result.Warnings);
    }

    // Empty wisprProcessNames list falls back to default with a warning
    [Fact]
    public void Load_EmptyWisprProcessNames_FallsBackToDefaultWithWarning()
    {
        WriteConfig(_appDataDir, """{ "wisprProcessNames": [] }""");

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        // Default covers the multi-process Electron case: main + helper roles
        Assert.Equal(FlowBridgeConfig.Defaults.WisprProcessNames, result.Config.WisprProcessNames);
        Assert.Contains("Wispr Flow Helper (Renderer).exe", result.Config.WisprProcessNames);
        Assert.NotEmpty(result.Warnings);
    }

    // Window class/title fallback patterns are parsed onto the terminal
    [Fact]
    public void Load_TerminalWithWindowClassAndTitle_ParsesPatterns()
    {
        WriteConfig(_appDataDir, """
        {
          "terminals": [
            {
              "name": "MyTerm",
              "processName": "myterm.exe",
              "pasteKey": "Ctrl+Shift+V",
              "windowClass": "MyTermClass",
              "windowTitle": "ubuntu"
            }
          ]
        }
        """);

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        var terminal = Assert.Single(result.Config.Terminals);
        Assert.Equal("MyTermClass", terminal.WindowClass);
        Assert.Equal("ubuntu", terminal.WindowTitle);
        Assert.Empty(result.Warnings);
    }

    // Blank class/title patterns are dropped with a warning; the terminal still loads
    [Fact]
    public void Load_BlankWindowPatterns_IgnoredWithWarning()
    {
        WriteConfig(_appDataDir, """
        {
          "terminals": [
            {
              "name": "MyTerm",
              "processName": "myterm.exe",
              "pasteKey": "Ctrl+Shift+V",
              "windowClass": "  ",
              "windowTitle": ""
            }
          ]
        }
        """);

        var result = ConfigLoader.Load(_appDataDir, _exeDir);

        var terminal = Assert.Single(result.Config.Terminals);
        Assert.Null(terminal.WindowClass);
        Assert.Null(terminal.WindowTitle);
        Assert.NotEmpty(result.Warnings);
    }
}
