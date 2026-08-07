# Configuration

Flow Bridge reads `flow-bridge.json` from:

1. `%APPDATA%\FlowBridge\flow-bridge.json` (preferred)
2. The directory containing `FlowBridge.exe` (fallback)

If neither exists, built-in defaults are used.

> **Status:** the config system and decision core landed with #3; clipboard observation and source detection landed with #4 — `ClipboardObserver` registers a clipboard format listener (`AddClipboardFormatListener`) and emits typed snapshots (owner process + text presence) that the decision core consumes. Foreground-window observation landed with #5 — `Win32WindowInfo` resolves the foreground window to process/class/title and matches it against the terminal list, with class/title fallback patterns for child-window hosts. The paste engine landed with #6 (`PasteKeySequence` + `Win32InputSender`). The end-to-end auto-paste loop lands in #7; until then Flow Bridge runs with its built-in defaults.

## Example

```json
{
  "autoPaste": true,
  "gracePeriodMs": 150,
  "suppressNotifications": false,
  "hotkey": "Ctrl+Alt+V",
  "wisprProcessNames": ["Wispr Flow.exe", "Wispr Flow Helper.exe", "Wispr Flow Helper (Renderer).exe", "Wispr Flow Helper (GPU).exe", "Wispr Flow Helper (Utility).exe"],
  "terminals": [
    { "name": "Alacritty", "processName": "alacritty.exe", "pasteKey": "Ctrl+Shift+V" },
    { "name": "WezTerm", "processName": "wezterm-gui.exe", "pasteKey": "Ctrl+Shift+V", "windowClass": "org.wezfurlong.wezterm" },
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
| `wisprProcessNames` | string[] | main + Electron helpers (see below) | Process names whose clipboard writes are treated as dictation. Matching is case-insensitive and ignores the `.exe` extension. |
| `terminals` | TerminalConfig[] | see above | Known terminals. `pasteKey` uses modifier names `Ctrl`, `Alt`, `Shift`, `Win` separated by `+`, followed by a single key. |

### TerminalConfig

| Field | Type | Description |
|---|---|---|
| `name` | string | Display name (tray/tooltip). |
| `processName` | string | Executable name to match against the foreground window's process. |
| `pasteKey` | string | Keybinding to send for paste, e.g. `Ctrl+Shift+V`. |
| `windowClass` | string (optional) | Fallback window-class substring pattern, e.g. `org.wezfurlong.wezterm`. Case-insensitive. |
| `windowTitle` | string (optional) | Fallback window-title substring pattern, e.g. `ubuntu` to match a WSL title. Case-insensitive. |

> **Note:** matching is primarily by process executable name of the foreground window. If your terminal hosts its input in a **child window owned by a different process** (so the foreground process is e.g. `conhost.exe` rather than the terminal itself), add a `windowClass` and/or `windowTitle` pattern to the terminal entry — the fallback matches when no terminal matches by process name. Both patterns are case-insensitive substring matches; a terminal without patterns never matches via this path.

## Wispr Flow processes (Electron multi-process)

Wispr Flow is an Electron app, so clipboard writes can originate from the main process *or* one of its helper processes (`Renderer`, `GPU`, `Utility`). The default `wisprProcessNames` covers the standard set, but if your install uses different names (check Task Manager → Details while Wispr Flow is running), list them explicitly — matching is exact per entry. An owner process that is not in the list is ignored.

## Adding a terminal

1. Find the terminal's executable name (Task Manager → Details, or `Get-Process | Where-Object MainWindowTitle -ne ''`).
2. Determine its paste keybinding (usually `Ctrl+Shift+V`).
3. Add an entry to the `terminals` array in your config.
4. If the foreground window is owned by a different process than the terminal (e.g. a conhost-style host window), find its window class and/or title (spy++ or a `GetForegroundWindow`/`GetClassName` snippet) and add `windowClass` / `windowTitle` fallback patterns to the entry.
5. Restart Flow Bridge.
