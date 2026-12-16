using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace CamMgr
{
    public enum PropertyCategory
    {
        CameraControl,
        VideoProcAmp
    }

    public class CameraPropertyInfo
    {
        public string Name { get; set; }
        public PropertyCategory Category { get; set; }
        public int PropertyId { get; set; }
        public bool IsSupported { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
        public int Step { get; set; }
        public int DefaultValue { get; set; }
        public int CurrentValue { get; set; }
        public bool IsAuto { get; set; }
        public bool CanAuto { get; set; }
        public bool CanManual { get; set; }
    }

    public class CameraDevice
    {
        public string Name { get; set; }
        public string MonikerString { get; set; }
        public Dictionary<string, CameraPropertyInfo> Properties { get; private set; }

        public bool SupportsZoom
        {
            get { return Properties.ContainsKey("Zoom") && Properties["Zoom"].IsSupported; }
        }

        public bool SupportsTilt
        {
            get { return Properties.ContainsKey("Tilt") && Properties["Tilt"].IsSupported; }
        }

        public CameraDevice()
        {
            Properties = new Dictionary<string, CameraPropertyInfo>(StringComparer.OrdinalIgnoreCase);
        }

        public override string ToString()
        {
            return Name + (SupportsZoom ? "" : " (No Zoom Control)");
        }
    }

    public static class WebcamController
    {
        private static readonly Guid CLSID_SystemDeviceEnum = new Guid("62BE5D10-60EB-11d0-BD3B-00A0C911CE86");
        private static readonly Guid CLSID_VideoInputDeviceCategory = new Guid("860BB310-5D01-11D0-BD3B-00A0C911CE86");
        private static readonly Guid IID_IBaseFilter = new Guid("56A86895-0AD4-11CE-B03A-0020AF0BA770");

        public static List<CameraDevice> GetCameras()
        {
            var cameras = new List<CameraDevice>();

            Type srvType = Type.GetTypeFromCLSID(CLSID_SystemDeviceEnum);
            if (srvType == null) return cameras;

            object devEnumObj = null;
            IEnumMoniker enumMoniker = null;

            try
            {
                try
                {
                    devEnumObj = Activator.CreateInstance(srvType);
                }
                catch (COMException)
                {
                    // DirectShow device enumerator not registered (e.g. minimal Windows Server images)
                    return cameras;
                }
                ICreateDevEnum devEnum = devEnumObj as ICreateDevEnum;
                if (devEnum == null) return cameras;

                Guid category = CLSID_VideoInputDeviceCategory;
                int hr = devEnum.CreateClassEnumerator(ref category, out enumMoniker, 0);
                if (hr != 0 || enumMoniker == null) return cameras;

                IMoniker[] monikers = new IMoniker[1];
                while (enumMoniker.Next(1, monikers, IntPtr.Zero) == 0 && monikers[0] != null)
                {
                    IMoniker moniker = monikers[0];
                    string name = "Webcam";
                    string monikerStr = "";

                    try
                    {
                        moniker.GetDisplayName(null, null, out monikerStr);

                        object bagObj = null;
                        try
                        {
                            Guid bagGuid = typeof(IPropertyBag).GUID;
                            moniker.BindToStorage(null, null, ref bagGuid, out bagObj);
                            IPropertyBag bag = bagObj as IPropertyBag;
                            if (bag != null)
                            {
                                object val = "";
                                if (bag.Read("FriendlyName", ref val, IntPtr.Zero) == 0 && val != null)
                                {
                                    name = val.ToString();
                                }
                            }
                        }
                        finally
                        {
                            if (bagObj != null) Marshal.ReleaseComObject(bagObj);
                        }
                    }
                    catch { }

                    var device = new CameraDevice
                    {
                        Name = name,
                        MonikerString = monikerStr
                    };

                    // Query all supported hardware properties
                    object filterObj = null;
                    try
                    {
                        Guid filterIid = IID_IBaseFilter;
                        moniker.BindToObject(null, null, ref filterIid, out filterObj);

                        // 1. IAMCameraControl (Pan, Tilt, Roll, Zoom, Exposure, Iris, Focus)
                        IAMCameraControl camControl = filterObj as IAMCameraControl;
                        if (camControl != null)
                        {
                            foreach (CameraControlProperty prop in Enum.GetValues(typeof(CameraControlProperty)))
                            {
                                int min, max, step, defVal;
                                CameraControlFlags caps;
                                if (camControl.GetRange(prop, out min, out max, out step, out defVal, out caps) == 0)
                                {
                                    int cur;
                                    CameraControlFlags curFlags;
                                    camControl.Get(prop, out cur, out curFlags);

                                    device.Properties[prop.ToString()] = new CameraPropertyInfo
                                    {
                                        Name = prop.ToString(),
                                        Category = PropertyCategory.CameraControl,
                                        PropertyId = (int)prop,
                                        IsSupported = true,
                                        Min = min,
                                        Max = max,
                                        Step = step,
                                        DefaultValue = defVal,
                                        CurrentValue = cur,
                                        IsAuto = (curFlags & CameraControlFlags.Auto) != 0,
                                        CanAuto = (caps & CameraControlFlags.Auto) != 0,
                                        CanManual = (caps & CameraControlFlags.Manual) != 0
                                    };
                                }
                            }
                        }

                        // 2. IAMVideoProcAmp (Brightness, Contrast, Saturation, Sharpness, etc.)
                        IAMVideoProcAmp procAmp = filterObj as IAMVideoProcAmp;
                        if (procAmp != null)
                        {
                            foreach (VideoProcAmpProperty prop in Enum.GetValues(typeof(VideoProcAmpProperty)))
                            {
                                int min, max, step, defVal;
                                VideoProcAmpFlags caps;
                                if (procAmp.GetRange(prop, out min, out max, out step, out defVal, out caps) == 0)
                                {
                                    int cur;
                                    VideoProcAmpFlags curFlags;
                                    procAmp.Get(prop, out cur, out curFlags);

                                    device.Properties[prop.ToString()] = new CameraPropertyInfo
                                    {
                                        Name = prop.ToString(),
                                        Category = PropertyCategory.VideoProcAmp,
                                        PropertyId = (int)prop,
                                        IsSupported = true,
                                        Min = min,
                                        Max = max,
                                        Step = step,
                                        DefaultValue = defVal,
                                        CurrentValue = cur,
                                        IsAuto = (curFlags & VideoProcAmpFlags.Auto) != 0,
                                        CanAuto = (caps & VideoProcAmpFlags.Auto) != 0,
                                        CanManual = (caps & VideoProcAmpFlags.Manual) != 0
                                    };
                                }
                            }
                        }
                    }
                    catch { }
                    finally
                    {
                        if (filterObj != null) Marshal.ReleaseComObject(filterObj);
                        Marshal.ReleaseComObject(moniker);
                    }

                    cameras.Add(device);
                }
            }
            finally
            {
                if (enumMoniker != null) Marshal.ReleaseComObject(enumMoniker);
                if (devEnumObj != null) Marshal.ReleaseComObject(devEnumObj);
            }

            return cameras;
        }

        public static object CreateFilter(string monikerString)
        {
            if (string.IsNullOrEmpty(monikerString)) return null;

            IBindCtx bindCtx = null;
            IMoniker moniker = null;
            object filterObj = null;
            int eaten = 0;

            if (NativeMethods.CreateBindCtx(0, out bindCtx) == 0)
            {
                if (NativeMethods.MkParseDisplayName(bindCtx, monikerString, ref eaten, out moniker) == 0)
                {
                    Guid filterId = IID_IBaseFilter;
                    moniker.BindToObject(null, null, ref filterId, out filterObj);
                    Marshal.ReleaseComObject(moniker);
                }
                Marshal.ReleaseComObject(bindCtx);
            }

            return filterObj;
        }

        // CameraControl Get / Set
        public static bool GetCameraControl(string monikerString, CameraControlProperty prop, out int curVal, out CameraControlFlags flags)
        {
            curVal = 0;
            flags = CameraControlFlags.None;
            object filter = CreateFilter(monikerString);
            if (filter == null) return false;
            try
            {
                IAMCameraControl cam = filter as IAMCameraControl;
                if (cam == null) return false;
                return (cam.Get(prop, out curVal, out flags) >= 0);
            }
            finally
            {
                Marshal.ReleaseComObject(filter);
            }
        }

        public static bool SetCameraControl(string monikerString, CameraControlProperty prop, int value, CameraControlFlags flags = CameraControlFlags.Manual)
        {
            object filter = CreateFilter(monikerString);
            if (filter == null) return false;
            try
            {
                IAMCameraControl cam = filter as IAMCameraControl;
                if (cam == null) return false;
                return (cam.Set(prop, value, flags) >= 0);
            }
            finally
            {
                Marshal.ReleaseComObject(filter);
            }
        }

        // VideoProcAmp Get / Set
        public static bool GetVideoProcAmp(string monikerString, VideoProcAmpProperty prop, out int curVal, out VideoProcAmpFlags flags)
        {
            curVal = 0;
            flags = VideoProcAmpFlags.None;
            object filter = CreateFilter(monikerString);
            if (filter == null) return false;
            try
            {
                IAMVideoProcAmp proc = filter as IAMVideoProcAmp;
                if (proc == null) return false;
                return (proc.Get(prop, out curVal, out flags) >= 0);
            }
            finally
            {
                Marshal.ReleaseComObject(filter);
            }
        }

        public static bool SetVideoProcAmp(string monikerString, VideoProcAmpProperty prop, int value, VideoProcAmpFlags flags = VideoProcAmpFlags.Manual)
        {
            object filter = CreateFilter(monikerString);
            if (filter == null) return false;
            try
            {
                IAMVideoProcAmp proc = filter as IAMVideoProcAmp;
                if (proc == null) return false;
                return (proc.Set(prop, value, flags) >= 0);
            }
            finally
            {
                Marshal.ReleaseComObject(filter);
            }
        }

        // Dedicated helper: Reset Zoom to 0
        public static bool ResetZoomToZero(CameraDevice camera, out string statusMessage)
        {
            if (camera == null)
            {
                statusMessage = "No camera selected.";
                return false;
            }

            if (!camera.SupportsZoom)
            {
                statusMessage = "Camera does not support hardware zoom.";
                return false;
            }

            CameraPropertyInfo zoomInfo = camera.Properties["Zoom"];
            int targetZoom = CameraLogic.GetZoomResetTarget(zoomInfo.Min, zoomInfo.Max);

            bool success = SetCameraControl(camera.MonikerString, CameraControlProperty.Zoom, targetZoom, CameraControlFlags.Manual);
            if (success)
            {
                zoomInfo.CurrentValue = targetZoom;
                statusMessage = string.Format("Successfully reset {0} zoom to {1}.", camera.Name, targetZoom);
                return true;
            }
            else
            {
                statusMessage = string.Format("Failed to set zoom on {0}.", camera.Name);
                return false;
            }
        }

        // Dedicated helper: Center Pan & Tilt
        public static bool CenterPanTilt(CameraDevice camera, out string statusMessage)
        {
            if (camera == null)
            {
                statusMessage = "No camera selected.";
                return false;
            }

            bool panOk = SetCameraControl(camera.MonikerString, CameraControlProperty.Pan, 0, CameraControlFlags.Manual);
            bool tiltOk = SetCameraControl(camera.MonikerString, CameraControlProperty.Tilt, 0, CameraControlFlags.Manual);

            if (panOk || tiltOk)
            {
                statusMessage = "Centered Pan & Tilt to (0, 0).";
                return true;
            }
            else
            {
                statusMessage = "Pan/Tilt not supported on this camera.";
                return false;
            }
        }

        // Dedicated helper: Privacy Mode (Point camera straight down)
        public static bool SetPrivacyMode(CameraDevice camera, out string statusMessage)
        {
            if (camera == null)
            {
                statusMessage = "No camera selected.";
                return false;
            }

            if (!camera.SupportsTilt)
            {
                statusMessage = "Camera does not support motorized Tilt for privacy mode.";
                return false;
            }

            // Note: OBSBOT Tiny firmware reports Min=-90 in DirectShow, but its physical stop is -84°.
            // The camera firmware silently ignores -90 as out-of-range, but -85 drives it to its full downward limit.
            int minTilt = CameraLogic.GetPrivacyTiltTarget(camera.Properties["Tilt"].Min);

            bool tiltOk = SetCameraControl(camera.MonikerString, CameraControlProperty.Tilt, minTilt, CameraControlFlags.Manual);

            if (tiltOk)
            {
                statusMessage = "Privacy Mode: Camera tilted straight down.";
                return true;
            }
            else
            {
                statusMessage = "Failed to activate Privacy Mode.";
                return false;
            }
        }

        // Dedicated helper: Restore from Privacy Mode (Tilt back to center 0)
        public static bool RestoreFromPrivacyMode(CameraDevice camera, out string statusMessage)
        {
            if (camera == null)
            {
                statusMessage = "No camera selected.";
                return false;
            }

            bool tiltOk = SetCameraControl(camera.MonikerString, CameraControlProperty.Tilt, 0, CameraControlFlags.Manual);
            if (tiltOk)
            {
                statusMessage = "Restored camera tilt to forward view (0°).";
                return true;
            }
            else
            {
                statusMessage = "Failed to restore camera tilt.";
                return false;
            }
        }
    }
}
