# KeyClick for Windows

The Windows port of KeyClick: a tray app that plays a mechanical-keyboard sound while you type anywhere on Windows. It is a separate C# WinForms project and shares no code with the macOS Swift app, only the sound profiles and menu layout.

## Features
- **Tray icon**: filled = sounds on, outline = off; left or right click opens the menu
- **Key sounds** toggle (`Ctrl+Alt+K`), five synthesized sounds (`Ctrl+Alt+1`–`5`): Clicky, Thock, Typewriter, Soft, Bubble
- Every key clicks, including held-down repeats and modifiers; Space / Return / Backspace / Tab get a deeper "big key" sound
- **Mouse & trackpad clicks** toggle (`Ctrl+Alt+M`) for left, right, middle and X-button clicks
- Volume slider, **Start with Windows** (on by default after the first launch), **Quit** (`Ctrl+Alt+Q`)

Each sound is synthesized at launch (same formulas as the macOS version), so the app ships no audio or icon assets and uses no NuGet packages. Settings live in `HKCU\Software\KeyClick`, autostart in the current user's `Run` registry key.

## Differences from macOS
- macOS **Secure Input** (password fields hiding keystrokes) has no reliable Windows equivalent, so the lock icon and its menu note are omitted.
- macOS menu key equivalents (⌘K, ⌘1…) only work while the menu is open; Windows uses real global hotkeys (`Ctrl+Alt+…`). If another app already owns a combination, that shortcut is silently unavailable; the menu items still work.
- Volume is stored as 25–100 to match the macOS slider range.

## Requirements
- Windows 10/11, x64
- .NET 8 SDK to build (the published exe is self-contained and needs no runtime installed)

## Build and run
```powershell
cd windows
.\build.ps1              # build build\KeyClick.exe (self-contained, single file)
.\build.ps1 -Run         # build and launch
.\build.ps1 -Install     # copy to %LOCALAPPDATA%\Programs\KeyClick and launch
```
If PowerShell blocks scripts, run `powershell -ExecutionPolicy Bypass -File .\build.ps1`.

On first launch Windows may show a SmartScreen prompt because the exe is unsigned; choose "More info" → "Run anyway".
