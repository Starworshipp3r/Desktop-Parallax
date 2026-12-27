# Development notes

Use a Windows x64 .NET 10 SDK on PATH or extract the SDK into `.tools\dotnet` in the checkout. The build script prefers the local copy. Exit the app first if you're running the executable in the output folder.

## Checks

Run these commands from the repository root. The first test is independent of the current wallpaper. The image checks read the current wallpaper and exercise the decoder without changing Windows settings.

```powershell
.\scripts\Use-DotNet.ps1
dotnet run --project tests -c Release
dotnet run --project tests -c Release -- --image --portrait
```

For a live test, exit Desktop Parallax and run the following from an interactive Windows session with a local wallpaper.

```powershell
dotnet run --project tests -c Release -- --live
```

This temporarily attaches a layer behind the icons, drives synthetic motion, simulates wallpaper changes, rebuilds the layer, and opens a settings window. It saves a local test image under `artifacts`. Synthetic update counts do not measure displayed FPS. Check actual slideshow transitions, fullscreen behavior, and cursor movement separately.

## How it works

- `Shell.cs` validates Explorer ownership and bounds before attaching to a WorkerW behind the icon host. It can ask Progman for a wallpaper layer using the undocumented 0x052C message.
- `Wallpaper.cs` reads IDesktopWallpaper and decodes the local source at the size required for the effective zoom. It can fall back to the Windows wallpaper cache.
- `Engine.cs` responds to settings broadcasts and checks for missed wallpaper changes once a minute. It distinguishes Explorer's temporary slideshow window from a replacement desktop host.
- `Surface.cs` applies a scale and translation to a WPF visual. `Motion.cs` handles easing across desktop boundaries. `Coverage.cs` estimates visibility from window bounds.
- `Startup.cs` manages one optional current-user Run entry. Turn it off before relocating a build.

The project targets `net10.0-windows`. Keep runtime notices with distributed binaries. Do not include local configuration, personal wallpapers, logs, the SDK, or test output in a release.
