# DesktopPeek

A lightweight Windows 11 system tray utility that hides desktop icons (`SysListView32` / `FolderView`) like a screensaver so animated wallpapers (such as Lively Wallpaper or Wallpaper Engine) remain clean, while letting you reveal and use your desktop icons on demand.

## Features

- **Clean Desktop by Default:** Automatically hides desktop icons on startup and keeps them hidden even when animated wallpaper hosts recreate `WorkerW`.
- **Instant Triggers:**
  - **Desktop Right-Click:** Toggles desktop icons on/off when clicking on the desktop or wallpaper surface.
  - **`Ctrl + Shift` Tap:** Quickly toggles desktop icons without interfering with `Ctrl+Shift+<key>` shortcuts.
  - **`Ctrl + Alt + D` & Middle-Click:** Additional global hotkey and optional double-click/middle-click toggles.
- **Screensaver Auto-Hide:** Automatically re-hides desktop icons after configurable idle time (default `15s`: `10s / 15s / 30s / 60s / Off`).
- **Taskbar Auto-Hide Support:** Enables Windows 11 taskbar auto-hide (`ABS_AUTOHIDE`) so the bottom bar stays out of the way until hovered or opened with the `Windows` key.
- **Safe Exit & Startup:** Registers in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` and always restores icon visibility on exit.

## Project Structure

- `src/DesktopPeek.Core` — Pure C# state machine (`DesktopVisibilityController`), `AppConfig`, `DesktopWindowClassifier`, and `HotkeyParser`.
- `tests/DesktopPeek.Core.Tests` — xUnit unit tests (18 tests).
- `src/DesktopPeek.App` — WinForms tray app, Win32 desktop surface interop (`Win32DesktopSurface`), low-level mouse/keyboard hooks (`DesktopMouseHook`, `DesktopKeyboardHook`), and startup manager.

## Build & Test

```powershell
dotnet test -c Release
dotnet publish src\DesktopPeek.App\DesktopPeek.App.csproj -c Release -r win-x64 --no-self-contained -o publish
```
