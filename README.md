# Desktop Parallax

Move your mouse across the desktop and your wallpaper drifts slightly in the opposite direction. Your icons stay put. When the pointer crosses a window, the wallpaper coasts to a stop and picks up smoothly on the other side.

Inspired by the wallpaper motion in Smart Launcher on Android. Built for Windows with C#, WPF, and Win32.

## Get started

1. [Download Desktop Parallax for Windows x64](https://github.com/Starworshipp3r/Desktop-Parallax/releases/latest/download/DesktopParallax-win-x64.zip) or read the [release notes](https://github.com/Starworshipp3r/Desktop-Parallax/releases/latest).
2. Extract the ZIP somewhere you want to keep it and run **DesktopParallax.exe**. It includes the .NET runtime. There's no installer or administrator prompt required by the app.
3. Move the pointer over your wallpaper. Double-click the overlapping rectangles in the system tray to open Settings. If you don't see the icon, check the hidden icons menu.

The executable is unsigned. Windows may display a warning when you first open it.

## Keep your Windows slideshow

Pick a wallpaper or slideshow in Windows as usual. Windows still controls the folder, timing, and shuffle. Desktop Parallax reads the original local image when available and draws a separate layer behind the icons. It never edits your pictures or changes your wallpaper settings.

Select **Use colored tray icon** in Settings for rounded mint and blue frames. Clear it to return to the monochrome outline that follows your taskbar theme. Switching takes effect immediately.

Right-click the tray icon to **Pause animation**, disable the effect, or **Exit**. Closing Settings leaves the app running. Startup is optional and off by default.

## Tune the motion

![Desktop Parallax settings showing an example with 10 pixels of movement on each axis](docs/settings.png)

For a subtle effect, try **10 px** on each axis, **140 ms** smoothing, and **100%** minimum zoom. Higher smoothing makes the wallpaper take longer to catch up. The app adds just enough zoom to keep the edges covered, even at 100%.

Choose a frame limit of 30, 60, or 120 FPS. By default, the app pauses movement when other windows cover the desktop or a fullscreen app is active.

## Compatibility

- Tested on Windows 10 Pro 22H2 x64. Windows 11 is unverified. The app relies on undocumented Explorer window behavior that can change between Windows builds.
- Only the primary display moves. Span uses Fill on that display. Transparent windows and some games can confuse automatic pausing.
- Smaller source images can appear softer when enlarged. Large originals can briefly increase memory use during loading.

## Privacy and removal

No telemetry, account, or internet connection is required to run the app. Preferences and occasional error logs stay in `%LOCALAPPDATA%\Desktop Parallax`. Logs can contain local file paths, so review them before sharing.

To remove the app, turn off **Start with Windows**, choose **Exit**, then delete the extracted folder. You can also delete the preferences folder above.

<details>
<summary>Build from source (optional)</summary>

On Windows x64, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the repository root, run this in PowerShell.

```powershell
.\scripts\Build.ps1
```

The script runs the motion checks and publishes a self-contained executable to `artifacts\release\DesktopParallax.exe`. The first build may download runtime packs. See [development notes](docs/Development.md) for more tests and implementation details.

</details>

## License

[MIT](LICENSE). Developed with AI assistance from OpenAI Codex.
