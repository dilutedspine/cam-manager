using System;
using System.Collections.Generic;

namespace CamMgr
{
    public enum CliAction
    {
        None,
        Reset,
        Privacy,
        Resume
    }

    // Pure decision logic with no COM / UI dependencies, so it can be unit tested without hardware.
    public static class CameraLogic
    {
        // OBSBOT Tiny firmware reports Tilt -90..90 but silently ignores +/-90; +/-85 reaches the physical stops.
        public const int TiltSafeLimit = 85;

        // Any tilt at or below this angle counts as "pointing down" (privacy mode).
        public const int PrivacyTiltThreshold = -70;

        public static bool IsPrivacyTilt(int tilt)
        {
            return tilt <= PrivacyTiltThreshold;
        }

        // Tilt to send for Privacy Mode: -TiltSafeLimit, unless the camera's reported minimum is higher.
        public static int GetPrivacyTiltTarget(int reportedMin)
        {
            return Math.Max(-TiltSafeLimit, reportedMin);
        }

        // Zoom to send for "Reset Zoom to 0": 0, clamped into the camera's reported range.
        public static int GetZoomResetTarget(int min, int max)
        {
            return Clamp(0, min, max);
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        // Intersects a reported range with a clamp range. If they don't overlap (or collapse to a
        // single point), the reported range is used unchanged so the slider stays usable.
        public static void ClampRange(int min, int max, int clampMin, int clampMax, out int outMin, out int outMax)
        {
            outMin = Math.Max(min, clampMin);
            outMax = Math.Min(max, clampMax);
            if (outMin >= outMax)
            {
                outMin = min;
                outMax = max;
            }
        }

        public static string FormatSliderValue(int value, int min, int max)
        {
            return string.Format("{0} ({1} to {2})", value, min, max);
        }

        // First recognised argument wins. Accepts -x, --x and /x forms, case-insensitive.
        public static CliAction ParseCliAction(string[] args)
        {
            if (args == null) return CliAction.None;

            foreach (string arg in args)
            {
                if (arg == null) continue;
                string a = arg.ToLowerInvariant().Trim().Trim('-', '/');
                switch (a)
                {
                    case "reset":
                    case "0":
                    case "r":
                    case "zero":
                        return CliAction.Reset;
                    case "privacy":
                    case "down":
                    case "sleep":
                    case "mute":
                    case "p":
                        return CliAction.Privacy;
                    case "resume":
                    case "up":
                    case "wake":
                    case "unmute":
                        return CliAction.Resume;
                }
            }
            return CliAction.None;
        }

        // Camera for CLI actions: the saved camera by name if present, otherwise the first camera
        // that supports Zoom or Tilt. Returns null if none qualifies.
        public static CameraDevice SelectCliCamera(IList<CameraDevice> cameras, string savedName)
        {
            if (cameras == null) return null;

            if (!string.IsNullOrEmpty(savedName))
            {
                foreach (CameraDevice cam in cameras)
                {
                    if (cam.Name != null && cam.Name.Equals(savedName, StringComparison.OrdinalIgnoreCase)) return cam;
                }
            }

            foreach (CameraDevice cam in cameras)
            {
                if (cam.SupportsZoom || cam.SupportsTilt) return cam;
            }
            return null;
        }

        // Camera for the GUI picker: the saved camera if present, else the first with Zoom, else the first.
        // Returns -1 for an empty list.
        public static int SelectGuiCameraIndex(IList<CameraDevice> cameras, string savedName)
        {
            if (cameras == null || cameras.Count == 0) return -1;

            if (!string.IsNullOrEmpty(savedName))
            {
                for (int i = 0; i < cameras.Count; i++)
                {
                    if (cameras[i].Name != null && cameras[i].Name.Equals(savedName, StringComparison.OrdinalIgnoreCase)) return i;
                }
            }

            for (int i = 0; i < cameras.Count; i++)
            {
                if (cameras[i].SupportsZoom) return i;
            }
            return 0;
        }
    }
}
