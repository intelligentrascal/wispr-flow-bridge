# Wispr Flow Bridge

Make [Wispr Flow](https://wisprflow.ai) work as expected in **WSL terminals** — Alacritty, WezTerm, Windows Terminal, Ghostty, and other terminal emulators that Wispr Flow's built-in text injection can't reach.

Wispr Flow (an Electron app) injects text using Windows text-injection APIs. WSL terminal windows don't receive that injection — a documented limitation. This small tray app bridges the gap: it watches the Windows clipboard, detects transcripts produced by Wispr Flow, and triggers the focused terminal's **native paste** keybinding, which reliably reaches WSL.

> **Status (v0.4):** the end-to-end auto-paste loop is live — a Wispr transcript on the clipboard is source-confirmed, the foreground is polled within the grace budget until a known terminal gains focus, and the terminal's native paste keybinding is synthesized. The load-bearing assumption (Wispr leaves its transcript on the clipboard after a failed injection) was verified on real hardware, with a documented timing caveat: the transcript stays on the clipboard only ~0.5s before Wispr restores the previous content (see [docs/configuration.md](docs/configuration.md)).

## How it works

```
Wispr Flow dictation
        │  (transcript copied to Windows clipboard)
        ▼
Flow Bridge (tray app, always running)
        │  clipboard change detected via AddClipboardFormatListener
        │  source = Wispr Flow?  (checked via GetClipboardOwner)
        │  foreground window = known terminal?
        ▼
Terminal's native paste (Ctrl+Shift+V via SendInput)
        │  terminal reads the Windows clipboard itself
        ▼
WSL shell / coding agent receives the text ✓
```

## Features

- **Auto-paste** — when Wispr Flow places a transcript on the clipboard and a known terminal has focus, Flow Bridge sends the terminal's native paste shortcut automatically
- **Source detection** — only pastes clipboard content owned by a Wispr Flow process (main or any Electron helper), so your normal copy/paste flow is untouched
- **Terminal detection** — matches the foreground window against a configurable list (Alacritty, WezTerm, Windows Terminal, Ghostty, and more), with optional window class/title fallback patterns for terminals that host input in a child window
- **Fallback hotkey** — `Ctrl+Alt+V` pastes the current clipboard into the focused terminal regardless of source
- **Config file** — terminal list, paste keybindings, and behavior are configurable via a JSON config file
- **Runs quietly in the system tray** — starts with Windows, no window, no noise

## Install

> ⚠️ **Elevation note:** if your terminal runs as Administrator, Flow Bridge must also run as Administrator — Windows blocks input injection across privilege levels.

### Option A — Release zip (recommended)

1. Download the latest `FlowBridge-<version>.zip` from the [Releases](../../releases) page.
2. Extract it anywhere you like — no admin rights are needed to install.
3. Run `FlowBridge.exe`. It lives in the system tray (near the clock).

The release zip is **self-contained**: it bundles the .NET 8 runtime, so there are no prerequisites beyond Windows 10/11 and Wispr Flow (installed and running). Run Flow Bridge as Administrator only if your terminals run elevated (see the elevation note above).

### Option B — From source

Prerequisites: Windows 10/11, the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or the [.NET 8 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) to run a framework-dependent build), and Wispr Flow.

```powershell
git clone https://github.com/intelligentrascal/wispr-flow-bridge.git
cd wispr-flow-bridge
dotnet build -c Release
.\src\FlowBridge\bin\Release\net8.0-windows\FlowBridge.exe
```

### First run

Flow Bridge starts with sensible built-in defaults (Wispr process names; Alacritty, WezTerm, Windows Terminal, and Ghostty as known terminals). To customize:

1. Copy `flow-bridge.example.json` (shipped inside the release zip, or in the repo root) to `%APPDATA%\FlowBridge\flow-bridge.json` — or place `flow-bridge.json` next to `FlowBridge.exe`.
2. Edit the terminal list, paste keybindings, fallback hotkey, or `gracePeriodMs` as needed. See [docs/configuration.md](docs/configuration.md) for the full schema.

Then dictate into Wispr Flow with a known terminal focused — the transcript should appear automatically.

## Configuration

Flow Bridge looks for `flow-bridge.json` in the following order:

1. `%APPDATA%\FlowBridge\flow-bridge.json`
2. Next to the executable

See [docs/configuration.md](docs/configuration.md) for the full schema and examples.

## Development

```powershell
dotnet build                 # Build
dotnet test                  # Run tests
dotnet run --project src/FlowBridge
```

See [CONTRIBUTING.md](CONTRIBUTING.md) and the [spec](SPEC.md) for architecture, testing seams, and contribution guidelines.

## Security & privacy

- **No telemetry, no network calls.** Flow Bridge is fully local.
- **No secrets are stored or transmitted.** The app reads nothing beyond clipboard ownership metadata and the foreground window identity.
- **Open source, MIT licensed.** See [LICENSE](LICENSE).

## License

[MIT](LICENSE)

## Related

- [Wispr Flow: Using Flow with Linux, WSL, and Terminal Applications](https://docs.wisprflow.ai/articles/6478598909-Using-Flow-with-Linux,-WSL,-and-Terminal-Applications) — the documented limitation this project addresses
