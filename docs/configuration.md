# Configuration

Flow Bridge reads `flow-bridge.json` from:

1. `%APPDATA%\FlowBridge\flow-bridge.json` (preferred)
2. The directory containing `FlowBridge.exe` (fallback)

If neither exists, built-in defaults are used.

> **Status:** the config system is **not implemented yet** in the v0.1 tray-only build — this page documents the target schema. Support lands with the config system ticket (tracked in [GitHub Issues](https://github.com/intelligentrascal/wispr-flow-bridge/issues)); until then Flow Bridge runs with its built-in defaults and ignores this file.

## Example

```json
{
  "autoPaste": true,
  "gracePeriodMs": 150,
  "suppressNotifications": false,
  "hotkey": "Ctrl+Alt+V",
  "wisprProcessNames": ["Wispr Flow.exe"],
  "terminals": [
    { "name": "Alacritty", "processName": "alacritty.exe", "pasteKey": "Ctrl+Shift+V" },
    { "name": "WezTerm", "processName": "WezTerm.exe", "pasteKey": "Ctrl+Shift+V" },
    { "name": "Windows Terminal", "processName": "WindowsTerminal.exe", "pasteKey": "Ctrl+Shift+V" },
    { "name": "Ghostty", "processName": "ghostty.exe", "pasteKey": "Ctrl+Shift+V" }
  ]
}
```

## Schema

| Field | Type | Default | Description |
|---|---|---|---|
| `autoPaste` | bool | `true` | Auto-paste Wispr Flow transcripts into focused terminals. Set `false` to rely on the hotkey only. |
| `gracePeriodMs` | int | `150` | Minimum delay between clipboard change and paste attempt. Gives the terminal time to take focus after dictation. |
| `suppressNotifications` | bool | `false` | Hide tray notifications for suppressed/failed pastes. |
| `hotkey` | string | `Ctrl+Alt+V` | Global fallback hotkey: paste current clipboard into focused terminal. |
| `wisprProcessNames` | string[] | `["Wispr Flow.exe"]` | Process names whose clipboard writes are treated as dictation. |
| `terminals` | TerminalConfig[] | see above | Known terminals. `pasteKey` uses modifier names `Ctrl`, `Alt`, `Shift`, `Win` separated by `+`, followed by a single key. |

### TerminalConfig

| Field | Type | Description |
|---|---|---|
| `name` | string | Display name (tray/tooltip). |
| `processName` | string | Executable name to match against the foreground window's process. |
| `pasteKey` | string | Keybinding to send for paste, e.g. `Ctrl+Shift+V`. |

> **Note:** matching is by process executable name of the foreground window. If your terminal hosts its input in a child window with a different process, add the child's process name as an additional entry.

## Adding a terminal

1. Find the terminal's executable name (Task Manager → Details, or `Get-Process | Where-Object MainWindowTitle -ne ''`).
2. Determine its paste keybinding (usually `Ctrl+Shift+V`).
3. Add an entry to the `terminals` array in your config.
4. Restart Flow Bridge.
