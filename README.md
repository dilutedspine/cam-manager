# Webcam Zoom Manager (`CamMgr.exe`)

A compact, visual Windows application designed to instantly reset your webcam zoom back to **0** and toggle **Privacy Mode (tilt straight down)** using the exact same DirectShow `IAMCameraControl` invocations as **SeriousWebcamSettings**, with a modular architecture built for long-term expansion.

---

## 🎯 What You See When You Launch

Double-click [`CamMgr.exe`](file:///c:/Users/wesle/projects/cam-mgr/CamMgr.exe) to open the visual window:

- **🎯 One-Click "Reset Zoom to 0" Button**: Prominent, high-contrast button that flashes green on success.
- **🙈 One-Click "Privacy Mode (Point Down)" Button**: Points the camera straight down at the desk (`Tilt = -90°`) and centers pan. Flips to `👀 Resume View (Tilt Up)` when in privacy mode.
- **Visual Zoom Slider**: Live feedback of current zoom level with instant slider and preset buttons (`0`, `10`, `25`, `50`, `75`, `100`).
- **Expandable Controls**: Click `▼ More Controls` to expand the window and reveal visual sliders for **Pan & Tilt** (with a `Center (0,0)` button), **Exposure** (with Auto toggle), and **Focus** (with Auto toggle).
- **Free Resizing**: Grab any window edge or the bottom-right grip to freely resize the window.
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
