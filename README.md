# Mjolnir

Alt+C+click a taskbar app button to center that app's window(s) on the monitor where you clicked.

## Usage

1. Run `Mjolnir.exe` — a tray icon appears.
2. Hold **Alt** and **C**, then **left-click** a running app's taskbar button.
3. All windows in that taskbar group are centered on that monitor's work area.

Normal taskbar clicks without Alt+C are unchanged.

## Build

Requires [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet publish src/Mjolnir/Mjolnir.csproj -c Release -r win-x64 --self-contained false
```

Output: `src/Mjolnir/bin/Release/net8.0-windows/win-x64/publish/Mjolnir.exe`

## Tray menu

- **Run at startup** — adds/removes a current-user Run registry entry
- **Exit** — stops the app and removes the mouse hook

## How it works

- Global low-level mouse hook detects Alt+C+left-click on taskbar app buttons (not the system tray icon area).
- UI Automation identifies the taskbar button under the cursor.
- Windows are resolved by App User Model ID (grouped buttons return all matching windows).
- Each window is restored if minimized/maximized, then positioned at the center of the clicked monitor's work area. Multiple windows get a small cascade offset.

## Limitations

- **Windows 11 taskbar index**: relies on UI Automation; major taskbar updates may require code changes.
- **Grouped buttons**: uses AppUserModelId matching; edge cases (shared processes, elevation splits) may miss a window.
- **Pinned, not running**: nothing to move.
- **Thumbnail preview clicks**: not supported in v1 — use the main taskbar button.
- **Alt+C chord**: must be held at click time; not configurable in v1.

## License

MIT
