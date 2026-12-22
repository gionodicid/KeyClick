# KeyClick

Plays mechanical-keyboard sounds while you type, on Mac and Windows.

## Mac

Requirements: macOS 26+, Swift 6.2+.

```bash
git clone https://github.com/gionodicid/KeyClick.git
cd KeyClick
scripts/build-app.sh --open
```

Allow **Accessibility** access when asked (System Settings → Privacy & Security → Accessibility).

To install into Applications instead:

```bash
scripts/build-app.sh --install
```

## Windows

Requirements: Windows 10/11 x64, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/gionodicid/KeyClick.git
cd KeyClick\windows
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Run
```

If SmartScreen appears, click **More info → Run anyway**. To install instead:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Install
```

Look for the keyboard icon in the system tray.
