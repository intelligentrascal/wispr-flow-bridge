# Wispr Flow Bridge - Specification

> Generated via the to-spec process from the conversation that led to this project.
> Date: 2026-08-06 · Status: Draft for review

---

## Problem Statement

Wispr Flow is an AI voice-dictation app (Electron-based) that inserts transcribed text at the cursor using Windows text-injection APIs. Its **direct paste does not work into WSL terminal windows** - WSL handles input from Windows differently, so the injected text never reaches the shell. This is a documented limitation of Wispr Flow, not a misconfiguration.

The user runs coding agents (Claude Code, Codex, OpenCode, etc.) **inside WSL via terminal emulators** such as Alacritty and WezTerm on Windows. Today they must either:

1. Type prompts manually, or
2. Dictate in Wispr Flow, then press the manual `Shift+Alt+Z` "paste last transcript" shortcut and hope focus is correct.

Both break the "hold a hotkey, speak, text appears at the cursor" flow that makes voice-driven coding pleasant. The user wants Wispr Flow to work as expected in these terminals without manual paste steps.

## Solution

A small, always-running **Windows system-tray application** ("Flow Bridge") that bridges the gap between Wispr Flow and WSL terminals:

1. Wispr Flow places its transcript on the **Windows clipboard** (it does this even when its own injection fails).
2. Flow Bridge watches the clipboard for changes.
3. When the clipboard content is **owned by a Wispr Flow process** and the **foreground window is a known terminal emulator**, Flow Bridge sends that terminal's **native paste keybinding** (e.g. `Ctrl+Shift+V` in Alacritty) via the Windows `SendInput` API.
4. The terminal - a native Windows app - reads the Windows clipboard itself and forwards the text into its own PTY, which **does** reach the WSL shell reliably.

The result: dictation behaves as expected in WSL terminals, with no manual paste step. A fallback global hotkey (`Ctrl+Alt+V`) pastes the current clipboard into the focused terminal regardless of source.

## User Stories

1. As a developer using Wispr Flow with Alacritty running WSL, I want dictated text to appear in my terminal automatically, so that I can voice-type prompts to coding agents without a manual paste step.
2. As a developer using Wispr Flow with WezTerm running WSL, I want dictated text to appear in my terminal automatically, so that the same voice workflow works across terminal emulators.
3. As a developer using Wispr Flow with Windows Terminal running WSL, I want dictated text to appear in my terminal automatically, so that I am not forced to switch terminals to dictate.
4. As a user who copies things to the clipboard normally (not via Wispr Flow), I want normal clipboard content NOT to be auto-pasted into my terminal, so that my regular copy/paste flow is untouched.
5. As a user who pastes a Wispr transcript into a non-terminal app, I want no auto-paste to occur, so that Flow Bridge never fights with normal applications.
6. As a user whose terminal runs as Administrator, I want Flow Bridge to detect or document the elevation requirement, so that Windows privilege separation does not silently block injection.
7. As a user, I want a fallback global hotkey to paste the current clipboard into the focused terminal, so that I can still paste when auto-detection is uncertain or disabled.
8. As a user, I want Flow Bridge to start with Windows and live quietly in the system tray, so that it is always available without visible UI.
9. As a user, I want a configuration file that lists which terminal executables to recognize and which paste keybinding each uses, so that I can add my own terminal without recompiling.
10. As a user, I want Flow Bridge to be fully local with no telemetry or network access, so that my dictated text never leaves my machine.
11. As a user of a terminal not in the default list, I want to add its window title/class match rule in config, so that the tool works with any terminal emulator.
12. As a user, I want a small delay/grace period between clipboard change and paste (configurable), so that focus changes after dictation are handled correctly.
13. As a user, I want an option to disable auto-paste entirely and rely only on the hotkey, so that I can choose my own interaction model.
14. As a user who dictates into a WSL shell where bracketed paste is enabled, I want the terminal's native paste path used, so that multi-line text and special characters are inserted correctly.
15. As a developer contributing to this project, I want the decision logic (should-paste / which-keys) to be pure and unit-testable without Win32 calls, so that the core behavior is verifiable in CI.
16. As a user, I want the app to ignore clipboard changes that are not text (images, files), so that pasting a screenshot never triggers a terminal paste.
17. As a user with multiple Wispr Flow processes (Electron main + helpers), I want ownership detection to recognize the app regardless of which process set the clipboard, so that auto-paste is reliable.
18. As a user, I want a visible tray indicator when a paste was suppressed or failed, so that I know when the bridge did not act.
19. As a user, I want the app to handle the case where no terminal is focused by doing nothing, so that dictation into a browser or editor is unaffected.
20. As a contributor, I want clear documentation of the architecture seams, so that new components follow the existing structure.

## Implementation Decisions

### 1. Technology: C# / .NET 8, WinForms-style tray app, no external dependencies

- .NET 8 SDK is available on the developer machine; the BCL + Windows P/Invoke covers everything needed.
- Target `net8.0-windows` with `UseWindowsForms=true` for the tray icon (NotifyIcon) and message pump.
- No NuGet packages beyond what ships with the framework; fewer supply-chain risks for an open-source utility.

### 2. Clipboard change detection: `AddClipboardFormatListener`

- Register the app's message-only window as a clipboard format listener; receive `WM_CLIPBOARDUPDATE` messages.
- Alternative (polling) rejected: wasteful and slower.
- On each event, read clipboard text; ignore non-text formats.

### 3. Source detection: `GetClipboardOwner`

- The Win32 function `GetClipboardOwner()` returns a window handle; `GetWindowThreadProcessId` resolves the owning process.
- Compare the owning process's executable name against the Wispr Flow process name(s) (default `Wispr Flow.exe`, configurable).
- **Open question - RESOLVED (verified on hardware, Aug 2026):** `GetClipboardOwner` reliably returns a Wispr Flow process for transcript clipboard writes. Verified with Wispr Flow 1.6.447: during a failed paste into Alacritty, the owner resolves to `Wispr Flow Helper.exe` (the Electron helper process, covered by the default `wisprProcessNames`). No fallback mode was needed. **However, the SPEC's load-bearing assumption needed a correction: the transcript is on the clipboard only transiently (~0.5s).** Wispr uses a *delayed clipboard manager*: it writes the transcript, synthesizes plain `Ctrl+V` (not a terminal's native paste binding - which is why the paste fails into Alacritty), then **restores the previous clipboard content** (owner becomes NULL). Flow Bridge therefore snapshots at event time and must act within the window; the restore event is rejected by the decision core (NULL owner ≠ Wispr). Keep `gracePeriodMs` well below the ~500ms restore delay (default 150ms is safe).

### 4. Terminal detection: `GetForegroundWindow` + window metadata

- `GetForegroundWindow()` → `GetWindowThreadProcessId` → process executable name.
- Match against configurable terminal list: `alacritty.exe`, `WezTerm.exe`, `WindowsTerminal.exe`, `ghostty.exe`, plus config overrides.
- Also expose matching by window class/title as a config fallback (some terminals host child windows).

### 5. Paste: `SendInput` with per-terminal keybinding

- Default keybinding map: Alacritty/WezTerm/Ghostty → `Ctrl+Shift+V`; Windows Terminal → `Ctrl+Shift+V`; configurable per terminal.
- `SendInput` synthesizes the same keystrokes a human would press; the terminal handles the paste natively (reads Windows clipboard → writes to PTY → reaches WSL).
- Rejected alternative: direct `WM_PASTE` / clipboard write - terminals do not all handle `WM_PASTE`; native keybinding is the portable path.
- **Elevation:** document that Flow Bridge must match the terminal's integrity level (Admin vs non-Admin). A runtime check can warn in the tray.

### 6. Decision core: pure, testable

- The heart of the app is a pure function: `ShouldPaste(clipboardOwner, foregroundWindow, config) → PasteDecision` where `PasteDecision` is `{ ShouldPaste: bool, Keybinding: KeyCombo | null, Reason: enum }`.
- All Win32 access goes through small interfaces (`IClipboardInfo`, `IWindowInfo`, `IInputSender`) so the decision core is unit-testable without the OS.
- This is the **single highest testing seam** per the to-spec process - external behavior (the decision) tested without any Windows calls.

### 7. Configuration: `flow-bridge.json`

- Loaded from `%APPDATA%\FlowBridge\flow-bridge.json`, falling back to next-to-exe.
- Schema: `{ "terminals": [{ "name", "processName", "pasteKey" }], "wisprProcessNames": [...], "autoPaste": bool, "gracePeriodMs": int, "hotkey": "Ctrl+Alt+V", "suppressNotifications": bool }`.
- `gracePeriodMs` semantics: **foreground-wait loop** - after a Wispr Flow clipboard event, poll the foreground window until a known terminal is focused, giving up after this budget. A fixed delay is insufficient because Wispr Flow's own window is typically still foreground at the moment the transcript lands.
- Example config committed as `flow-bridge.example.json`; never a machine-specific default.

### 8. Security & privacy posture

- Fully local: zero network calls, zero telemetry.
- No secrets stored or transmitted; the app reads only clipboard ownership metadata and window identity.
- Never logs clipboard content; only non-content events (`paste triggered`, `suppressed`, `source detected`).

## Testing Decisions

- **What makes a good test:** only external behavior of the decision core and component contracts - not Win32 internals. The decision core is the one seam worth exhaustive coverage.
- **Decision core tests (highest priority):**
  - Wispr-owned clipboard + focused Alacritty → paste with `Ctrl+Shift+V`.
  - Non-Wispr clipboard + focused Alacritty → no paste.
  - Wispr clipboard + focused browser → no paste.
  - Non-text clipboard format → no paste.
  - Unknown terminal in config → no paste (with `Reason: UnknownTerminal`).
  - `autoPaste=false` → no paste; hotkey still works.
  - Grace period: no known terminal gains focus within the `gracePeriodMs` budget after the clipboard event → no paste.
- **Component contract tests:**
  - ConfigLoader: parses valid config, rejects invalid, falls back to defaults on missing file, never crashes on malformed JSON.
  - Keybinding map: resolves per-terminal key combo, falls back to default for unlisted terminals.
  - HotkeyManager: registers/unregisters the global hotkey without conflict errors.
- **Manual/integration tests (documented, not automated):**
  - Real Wispr Flow dictation into Alacritty+WSL (the definitive end-to-end check).
  - Administrator vs non-Administrator terminal pairing.
  - Multi-line dictation with special characters through bracketed paste.
- **Prior art:** none in this repo (greenfield). The pattern of interface-wrapped Win32 + pure decision core is standard for Windows utility testing; the WinForms tray + clipboard-listener pattern is well-documented in .NET samples.

## Out of Scope

- **Modifying Wispr Flow itself** - it is closed-source; we only work with its observable behavior (clipboard output).
- **Linux/macOS support** - this is a Windows-only bridge for a Windows limitation.
- **Replacing Wispr Flow** - transcription, formatting, and hotkey-to-record remain Wispr Flow's job.
- **Web/browser-based terminals** (e.g. daintree, xterm.js apps) - they have their own input model and are out of scope for v1.
- **Auto-submitting the prompt** (pressing Enter) - the user reviews text before sending; auto-submit is a dangerous behavior for a coding-agent prompt and is explicitly excluded.
- **Clipboard history, transcription storage, or any persistence of dictated content.**
- **Multi-monitor focus heuristics** beyond standard `GetForegroundWindow`.

## Further Notes

- **Load-bearing assumption - verified (with a caveat):** Wispr Flow *does* place its transcript on the Windows clipboard after a failed auto-paste - but only transiently (~0.5s), then restores the previous content (owner NULL). Verified on hardware with Wispr Flow 1.6.447 (dictate into Alacritty+WSL, capture clipboard with a ~5ms poller). The end-to-end loop (issue #7) was built around this and verified live: dictate → transcript on clipboard → bridge pastes the terminal's native keybinding → text appears. The restore event is ignored by the decision core.
- **Auto-start with Windows:** Flow Bridge registers itself via the HKCU `Run` registry key - per-user scope, no admin required. Uninstall removes the key. (User Story 8.)
- The manual Wispr Flow workaround (`Shift+Alt+Z`) remains available and unaffected; Flow Bridge is additive.
- Alacritty's default paste binding is `Ctrl+Shift+V`; WezTerm's default is `Ctrl+Shift+V`; Windows Terminal's is `Ctrl+Shift+V`. All three are consistent, which simplifies the default map - but per-terminal override stays in config.
- Claude Code has a known paste-collapsing behavior (`[Pasted text #1 +N lines]`); users may want to press `Ctrl+G` to open the prompt in `$EDITOR` after dictation. Document this in the README, don't try to solve it in v1.
- The tray indicator and "suppress/failure" feedback (User Story 18) is a nice-to-have; confirm scope before building.
- Elevation mismatch (User Story 6) needs a decision: auto-warn, auto-restart elevated (requires UAC prompt), or just document. Default for v1: warn + document.
