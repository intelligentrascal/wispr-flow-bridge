# Contributing to Wispr Flow Bridge

Thanks for wanting to contribute! This project is small by design - a focused Windows utility that makes Wispr Flow work in WSL terminals. Please read the [spec](SPEC.md) first to understand the architecture and testing seams.

> The component layout below is the **target architecture** - pieces land incrementally, tracked in [GitHub Issues](https://github.com/intelligentrascal/wispr-flow-bridge/issues). The current build (v0.5) has the full auto-paste loop plus the fallback hotkey, tray notifications, elevation warning, and Start-with-Windows toggle: clipboard observation with Wispr source detection, foreground-window observation, the decision core, and the SendInput paste engine wired end to end. v0.5 adds packaging (release workflow publishing self-contained zips on tag push) and the multi-resolution application icon.

## Development setup

- Windows 10/11
- .NET 8 SDK (`dotnet --version` → 8.x)
- No other dependencies required - the app uses only the Windows API via P/Invoke and the standard BCL.

```powershell
dotnet build
dotnet test
dotnet run --project src/FlowBridge
```

### Regenerating the application icon

The app icon (`assets/FlowBridge.ico`, multi-resolution 16-256 px) is built from **pre-rendered PNGs** in `assets/icon-frames/`, never hand-edited.

To change the icon design:

1. Find a new icon via [better-icons](https://www.npmjs.com/package/better-icons): `npx better-icons search <query>`
2. Render it at each size using Inkscape: `inkscape --export-type=png --export-filename=assets/icon-frames/bridge-SIZE.png --export-width=SIZE --export-height=SIZE input.svg`
3. Regenerate the ICO: `dotnet run --project tools/FlowBridge.IconGenerator`
4. Commit the updated PNGs and `.ico`

The tool is deterministic - the test suite asserts that regenerating produces byte-identical output to the committed `.ico`.

## Architecture at a glance

```
FlowBridge.exe (tray app)
├── ClipboardObserver - AddClipboardFormatListener → clipboard change events
├── Win32ClipboardInfo - GetClipboardOwner → source process name
├── ClipboardInterop   - P/Invoke declarations behind the IClipboardInfo seam
├── WindowDetector     - GetForegroundWindow → is this a known terminal?
│   (Win32WindowInfo: process/class/title resolution behind the IWindowInfo seam)
├── PasteEngine        - SendInput → terminal's native paste keybinding
├── HotkeyManager      - global hotkey fallback (Ctrl+Alt+V)
└── ConfigLoader       - flow-bridge.json parsing/validation
```

Keep concerns separated like this - each component is unit-testable in isolation and the seams are already defined.

## Testing

The single most important testing seam is the **decision core**: "given a clipboard event, a clipboard owner, and a foreground window, should we paste, and with what keystrokes?" This is pure logic with no Win32 calls - test it thoroughly.

Windows API calls (`SendInput`, `GetClipboardOwner`, `GetForegroundWindow`) are thin wrappers behind interfaces so they can be mocked.

## Pull request checklist

- [ ] `dotnet build` passes with no warnings
- [ ] `dotnet test` passes
- [ ] New behavior is covered at the decision-core seam
- [ ] No secrets, tokens, or machine-specific paths in any committed file
- [ ] README/docs updated if behavior or config changed

## Security notes

- This project is open source and fully local. Never introduce telemetry, analytics, or network calls.
- Never commit `.env`, `*.local`, credentials, or anything under the machine's home directory.
- Config defaults must never encode machine-specific paths (e.g. `C:\Users\<you>`).

## License

By contributing you agree your contributions are licensed under the [MIT License](LICENSE).
