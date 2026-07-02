# Mjolnir

Alt+C+click a taskbar app button to center that app's window(s) on the monitor where you clicked. The activation shortcut is configurable from the tray menu.

## Get Mjolnir

Download and run **`Mjolnir.exe`** in this folder.

No installer required. You also need the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64) installed.

### Requirements

- **OS:** Windows 10 or 11 (64-bit)
- **Display:** Multi-monitor setups supported; centers on the monitor whose taskbar you clicked

### Build from source

Requires [**.NET 8 SDK**](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows x64.

From the repository root:

```powershell
dotnet publish src/Mjolnir/Mjolnir.csproj -c Release -r win-x64 -o . --self-contained false -p:PublishSingleFile=true -p:DebugSymbols=false
dotnet clean Mjolnir.sln
```

That rebuilds `Mjolnir.exe` at the repo root and removes intermediate `bin/` / `obj/` output.

## Usage

1. Run `Mjolnir.exe` — a tray icon appears.
2. Hold your configured shortcut keys (default: **Alt** and **C**), then **left-click** a running app's taskbar button.
3. All windows in that taskbar group are centered on that monitor's work area.

Normal taskbar clicks without the shortcut are unchanged.

## Tray menu

- **Settings...** — change the activation shortcut (Ctrl / Alt / Shift + optional key)
- **Run at startup** — adds/removes a current-user Run registry entry
- **Exit** — stops the app and removes the mouse hook

Double-click the tray icon to open Settings.

Settings are saved to `%AppData%\Mjolnir\settings.json`.

## How it works

- Global low-level mouse hook detects your configured shortcut + left-click on taskbar app buttons (not the system tray icon area).
- UI Automation identifies the taskbar button under the cursor.
- Windows are resolved by App User Model ID (grouped buttons return all matching windows).
- Each window is restored if minimized/maximized, then positioned at the center of the clicked monitor's work area. Multiple windows get a small cascade offset.

## Limitations

- **Windows 11 taskbar index**: relies on UI Automation; major taskbar updates may require code changes.
- **Grouped buttons**: uses AppUserModelId matching; edge cases (shared processes, elevation splits) may miss a window.
- **Pinned, not running**: nothing to move.
- **Thumbnail preview clicks**: not supported in v1 — use the main taskbar button.

## License

MIT
