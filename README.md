# Webcam Zoom Manager (`CamMgr.exe`)

A compact, visual Windows application designed to instantly reset your webcam zoom back to **0** and toggle **Privacy Mode (tilt straight down)** using the exact same DirectShow `IAMCameraControl` invocations as **SeriousWebcamSettings**, with a modular architecture built for long-term expansion.

---

## 🎯 What You See When You Launch

Double-click [`CamMgr.exe`](file:///c:/Users/wesle/projects/cam-mgr/CamMgr.exe) to open the visual window:

- **🎯 One-Click "Reset Zoom to 0" Button**: Prominent, high-contrast button that flashes green on success.
- **🙈 One-Click "Privacy Mode (Point Down)" Button**: Tilts the camera straight down at the desk (pan is left unchanged). Flips to `👀 Resume View (Tilt Up)` when in privacy mode, which returns tilt to `0°`. The button stays in sync with the hardware: any tilt of `-70°` or lower counts as privacy mode. Disabled for cameras without motorized tilt.
  - *Why `-85°` and not `-90°`?* The OBSBOT Tiny 2 Lite reports a tilt range of `-90..90`, but its firmware silently ignores `±90` (it returns success and doesn't move). `-85` drives the gimbal to its physical stop (about `-84°`). The manual Tilt slider is clamped to `±85` for the same reason.
- **Visual Zoom Slider**: Live feedback of current zoom level with instant slider and preset buttons (`0`, `10`, `25`, `50`, `75`, `100`).
- **Expandable Controls**: Click `▼ More Controls` to expand the window and reveal visual sliders for **Pan & Tilt** (with a `Center (0,0)` button), **Exposure** (with Auto toggle), and **Focus** (with Auto toggle). Controls the selected camera doesn't support are disabled and labeled *Not supported*.
- **Free Resizing**: The window auto-fits its content until you drag an edge; after that it keeps your size (toggling More Controls returns it to auto-fit). Window size, expanded state, selected camera and options are saved automatically.
- **No Video Stream Locking**: Only sets the hardware registers via DirectShow; it **never locks or hijacks the video stream**, so you can adjust settings live during Teams, Zoom, Discord, or OBS calls.
- **System Tray Icon**: Right-click the tray icon to hit **Reset Zoom to 0** or **Privacy Mode** from anywhere without bringing the window up.

---

## ⚙️ Configuration & Settings

Settings are stored in the standard Windows user profile directory:
`%APPDATA%\CamMgr\settings.json` (e.g. `C:\Users\<user>\AppData\Roaming\CamMgr\settings.json`)

- **No Privilege Escalation Required**: Full standard user access, no UAC prompts or Administrator rights needed.
- **Clean Workspace**: No loose configuration files in the executable or project directory.

---

## 🚀 Instant Shortcuts & Command Line

You can trigger actions silently without opening the GUI (ideal for Stream Deck, batch files, or hotkeys):

- **Reset Zoom to 0**:
  ```cmd
  CamMgr.exe --reset
  ```
- **Privacy Mode (Point Down)**:
  ```cmd
  CamMgr.exe --privacy
  ```
- **Resume View (Tilt Up)**:
  ```cmd
  CamMgr.exe --resume
  ```

CLI actions target the camera saved in `settings.json` (the one last selected in the GUI). If none is saved, they use the first camera that supports Zoom or Tilt. The result is printed to the console and written to `%APPDATA%\CamMgr\last_reset.log`. Exit code: `0` success, `1` no camera found, `2` action failed.

---

## 🛠️ Building

No .NET SDK or Visual Studio is needed. `build.bat` compiles `src\*.cs` into `CamMgr.exe` with the C# 5 compiler that ships with Windows (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`):

```cmd
build.bat
```

The source must stay **C# 5 compatible**: no `$"..."` interpolation, `nameof`, `?.`, expression-bodied members, or local functions. Warnings are treated as errors.

## 🧪 Tests

```cmd
test.bat            :: rebuilds CamMgr.exe, then builds and runs all tests
test.bat Tilt       :: only tests whose "Fixture.Method" name contains "Tilt"
```

Tests live in `tests\` and use a tiny built-in runner (`tests\TestFramework.cs`: `[TestFixture]`, `[Test]`, `Assert`), so there are no NuGet or SDK dependencies. Pure decision logic (CLI parsing, camera selection, tilt/zoom targets, slider clamping) lives in `src\CameraLogic.cs` so it can be tested without hardware. Tests never move the camera, and settings tests use a temp folder, not your real `settings.json`.

## 🔁 CI (GitHub Actions)

`.github/workflows/build.yml` runs on every push to `main`, on pull requests, and on demand:

1. Builds with `build.bat` on `windows-latest` (same `csc.exe` toolchain, so C# 5 is enforced).
2. Runs `test.bat`.
3. Uploads a `CamMgr` artifact (`CamMgr.exe`, README, `ResetZoom.bat`, `CreateDesktopShortcut.ps1`).

Pushing a tag such as `v1.0.0` also publishes a GitHub Release with `CamMgr-v1.0.0.zip` attached.
