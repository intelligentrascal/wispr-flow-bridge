# Configuration

Flow Bridge reads `flow-bridge.json` from:

1. `%APPDATA%\FlowBridge\flow-bridge.json` (preferred)
2. The directory containing `FlowBridge.exe` (fallback)

If neither exists, built-in defaults are used.

> **Status:** the auto-paste loop landed with #7; the fallback hotkey, tray notifications, elevation warning, and auto-start landed with #8; packaging (self-contained release zips) and the multi-resolution icon landed with #9. The load-bearing SPEC assumption (Wispr leaves its transcript on the clipboard after a failed injection) was **verified on real hardware with a caveat**: the transcript is on the clipboard only transiently (~0.5s, owned by `Wispr Flow Helper.exe`), then Wispr **restores the previous clipboard content**. Flow Bridge must catch the event within that window; the restore event is rejected by the decision core because its owner is not Wispr. Keep `gracePeriodMs` well below the restore delay (default 150ms is safe).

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
| `gracePeriodMs` | int | `150` | Foreground-wait budget: after a Wispr clipboard event, poll the foreground window until a known terminal is focused, giving up after this budget (Wispr's own window is usually still foreground when the transcript lands). A fixed delay is insufficient. **Keep it well below ~500ms** - Wispr restores the previous clipboard content ~0.5s after its own paste, and the terminal reads the clipboard at paste time, so a budget near/above the restore delay could paste stale content. |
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

> **Note:** matching is primarily by process executable name of the foreground window. If your terminal hosts its input in a **child window owned by a different process** (so the foreground process is e.g. `conhost.exe` rather than the terminal itself), add a `windowClass` and/or `windowTitle` pattern to the terminal entry - the fallback matches when no terminal matches by process name. Both patterns are case-insensitive substring matches; a terminal without patterns never matches via this path.

## Notifications, hotkey, auto-start

- **Fallback hotkey** - the configured `hotkey` (default `Ctrl+Alt+V`) pastes the *current* clipboard into the focused known terminal regardless of clipboard source, and still works when `autoPaste=false`. If the combo is already taken by another app, Flow Bridge shows a one-time tray warning and continues without the hotkey.
- **Tray notifications** - when the bridge was expected to act but couldn't (auto-paste disabled, or no known terminal focused), a tray balloon explains why. Successful pastes and normal copy/paste events stay silent. Set `suppressNotifications: true` to silence everything.
- **Elevation warning** - if Flow Bridge and the focused terminal run at different integrity levels (one elevated, one not), Windows may block the synthesized paste (UIPI). Flow Bridge warns in the tray (at most once per minute). Run both at the same level: either both normally or both as Administrator.
- **Start with Windows** - the tray menu's "Start with Windows" toggle registers/removes the per-user HKCU Run entry (no administrator rights required).

## Wispr Flow processes (Electron multi-process)

Wispr Flow is an Electron app, so clipboard writes can originate from the main process *or* one of its helper processes (`Renderer`, `GPU`, `Utility`). The default `wisprProcessNames` covers the standard set, but if your install uses different names (check Task Manager → Details while Wispr Flow is running), list them explicitly - matching is exact per entry. An owner process that is not in the list is ignored.

## Adding a terminal

1. Find the terminal's executable name (Task Manager → Details, or `Get-Process | Where-Object MainWindowTitle -ne ''`).
2. Determine its paste keybinding (usually `Ctrl+Shift+V`).
3. Add an entry to the `terminals` array in your config.
4. If the foreground window is owned by a different process than the terminal (e.g. a conhost-style host window), find its window class and/or title (spy++ or a `GetForegroundWindow`/`GetClassName` snippet) and add `windowClass` / `windowTitle` fallback patterns to the entry.
5. Restart Flow Bridge.
