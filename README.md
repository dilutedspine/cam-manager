# Cam Manager

A small Windows app for motorized (pan/tilt/zoom) webcams. Reset zoom to 0 with one click, tilt the camera down for privacy, and adjust pan, tilt, exposure and focus. It talks to the camera through DirectShow without opening the video stream, so it works mid-call while Teams, Zoom, Discord or OBS is using the camera.

<img src="cammgr.jpg" alt="CamMgr window" width="360">

Download `CamMgr.exe` from [Releases](https://github.com/dilutedspine/cam-manager/releases). No installer; just run it.

Built for the OBSBOT Tiny 2 Lite, but works with any webcam that exposes DirectShow camera controls.

Inspired by [SeriousWebcamSettings](https://github.com/PatBQc/SeriousWebcamSettings) by PatBQc, a full-featured webcam settings app. CamMgr is a stripped-down take focused on a few one-click actions.

## Features

- **Reset Zoom to 0**: one click; the button flashes green on success.
- **Privacy Mode**: tilts the camera straight down. Click again (Resume View) to tilt back to 0°. The button tracks the camera, so any tilt of -70° or lower shows as privacy mode.
- **Zoom slider** with presets (0, 10, 25, 50, 75, 100).
- **More Controls**: pan and tilt with a Center button, plus exposure and focus with Auto toggles. Controls the camera doesn't support are disabled.
- **Tray icon**: right-click for Reset Zoom, Privacy Mode and Center without opening the window.
- Window size, selected camera and options are remembered.

### Why -85° instead of -90°?

The OBSBOT reports a tilt range of -90 to 90, but its firmware ignores ±90 (it reports success and doesn't move). Sending -85 takes it to its physical stop at about -84°. The Tilt slider is limited to ±85 for the same reason.

## Command line

Run actions without opening the window, e.g. from a Stream Deck, shortcut or script:

```cmd
CamMgr.exe --reset      :: zoom to 0
CamMgr.exe --privacy    :: tilt down
CamMgr.exe --resume     :: tilt back to 0
```

These use the camera last selected in the app, or the first camera with zoom or tilt if none is saved. The result is printed and written to `%APPDATA%\CamMgr\last_reset.log`. Exit codes: `0` success, `1` no camera found, `2` action failed.

`ResetZoom.bat` runs `--reset`, and `CreateDesktopShortcut.ps1` puts a Reset Zoom shortcut on your desktop.

## Settings

Stored in `%APPDATA%\CamMgr\settings.json`. No admin rights needed.

## Building

No .NET SDK or Visual Studio required. `build.bat` compiles `src\*.cs` into `CamMgr.exe` with the C# compiler that ships with Windows (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).

That compiler only supports C# 5, so avoid `$"..."` strings, `nameof`, `?.`, expression-bodied members and local functions. Warnings fail the build.

## Tests

```cmd
test.bat          :: build and run all tests
test.bat Tilt     :: run tests whose name contains "Tilt"
```

Tests are in `tests\` and use a small built-in runner, so there are no NuGet packages. Logic that doesn't need hardware lives in `src\CameraLogic.cs` so it can be tested. Tests never move the camera or touch your real settings file.

## CI

GitHub Actions (`.github/workflows/build.yml`) runs on every push to `main`, every pull request, and weekly:

1. **security**: scans the full git history for leaked secrets (gitleaks) and runs CodeQL on the C# code and the workflow files. Results show up under the repo's **Security > Code scanning** tab. Any finding fails the pipeline.
2. **build**: builds, runs the tests, and uploads `CamMgr.exe` as an artifact. Only runs if security passes.
3. **release**: pushing a tag like `v1.0.0` publishes a GitHub Release with `CamMgr.exe`, a zip, and SHA-256 checksums.

Dependabot (`.github/dependabot.yml`) opens monthly PRs to keep the actions up to date.
