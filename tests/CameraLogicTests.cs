using System.Collections.Generic;

namespace CamMgr.Tests
{
    internal static class Cams
    {
        public static CameraDevice Make(string name, params string[] supported)
        {
            var cam = new CameraDevice { Name = name, MonikerString = "@device:test:" + name };
            foreach (string prop in supported)
            {
                cam.Properties[prop] = new CameraPropertyInfo { Name = prop, IsSupported = true, Min = -100, Max = 100 };
            }
            return cam;
        }
    }

    [TestFixture]
    public class TiltTests
    {
        [Test]
        public void PrivacyTarget_ObsbotReportedMinus90_SendsMinus85()
        {
            // OBSBOT firmware silently ignores -90 but -85 reaches the physical stop.
            Assert.AreEqual(-85, CameraLogic.GetPrivacyTiltTarget(-90));
        }

        [Test]
        public void PrivacyTarget_CameraWithShallowerRange_UsesReportedMin()
        {
            Assert.AreEqual(-30, CameraLogic.GetPrivacyTiltTarget(-30));
        }

        [Test]
        public void PrivacyTarget_ExactlyMinus85_SendsMinus85()
        {
            Assert.AreEqual(-85, CameraLogic.GetPrivacyTiltTarget(-85));
        }

        [Test]
        public void IsPrivacyTilt_Thresholds()
        {
            Assert.IsTrue(CameraLogic.IsPrivacyTilt(-84), "physical stop");
            Assert.IsTrue(CameraLogic.IsPrivacyTilt(-70), "threshold is inclusive");
            Assert.IsFalse(CameraLogic.IsPrivacyTilt(-69));
            Assert.IsFalse(CameraLogic.IsPrivacyTilt(0));
            Assert.IsFalse(CameraLogic.IsPrivacyTilt(45));
        }

        [Test]
        public void PrivacyTarget_IsDetectedAsPrivacy()
        {
            // Whatever we send for privacy mode must register as privacy mode when read back.
            Assert.IsTrue(CameraLogic.IsPrivacyTilt(CameraLogic.GetPrivacyTiltTarget(-90)));
        }
    }

    [TestFixture]
    public class ZoomTests
    {
        [Test]
        public void ResetTarget_NormalRange_IsZero()
        {
            Assert.AreEqual(0, CameraLogic.GetZoomResetTarget(0, 100));
        }

        [Test]
        public void ResetTarget_MinAboveZero_IsMin()
        {
            Assert.AreEqual(100, CameraLogic.GetZoomResetTarget(100, 500));
        }

        [Test]
        public void ResetTarget_MaxBelowZero_IsMax()
        {
            Assert.AreEqual(-10, CameraLogic.GetZoomResetTarget(-50, -10));
        }
    }

    [TestFixture]
    public class RangeTests
    {
        [Test]
        public void ClampRange_ObsbotTilt_ClampedToSafeLimit()
        {
            int min, max;
            CameraLogic.ClampRange(-90, 90, -CameraLogic.TiltSafeLimit, CameraLogic.TiltSafeLimit, out min, out max);
            Assert.AreEqual(-85, min);
            Assert.AreEqual(85, max);
        }

        [Test]
        public void ClampRange_RangeInsideClamp_Unchanged()
        {
            int min, max;
            CameraLogic.ClampRange(-30, 30, -85, 85, out min, out max);
            Assert.AreEqual(-30, min);
            Assert.AreEqual(30, max);
        }

        [Test]
        public void ClampRange_NoClamp_Unchanged()
        {
            int min, max;
            CameraLogic.ClampRange(-130, 130, int.MinValue, int.MaxValue, out min, out max);
            Assert.AreEqual(-130, min);
            Assert.AreEqual(130, max);
        }

        [Test]
        public void ClampRange_NoOverlap_FallsBackToReported()
        {
            int min, max;
            CameraLogic.ClampRange(100, 200, -85, 85, out min, out max);
            Assert.AreEqual(100, min);
            Assert.AreEqual(200, max);
        }

        [Test]
        public void ClampRange_CollapsesToPoint_FallsBackToReported()
        {
            int min, max;
            CameraLogic.ClampRange(85, 120, -85, 85, out min, out max);
            Assert.AreEqual(85, min);
            Assert.AreEqual(120, max);
        }

        [Test]
        public void Clamp_Basics()
        {
            Assert.AreEqual(5, CameraLogic.Clamp(5, 0, 10));
            Assert.AreEqual(0, CameraLogic.Clamp(-5, 0, 10));
            Assert.AreEqual(10, CameraLogic.Clamp(15, 0, 10));
        }

        [Test]
        public void FormatSliderValue_Format()
        {
            Assert.AreEqual("-84 (-85 to 85)", CameraLogic.FormatSliderValue(-84, -85, 85));
        }
    }

    [TestFixture]
    public class CliParsingTests
    {
        [Test]
        public void NoArgs_IsNone()
        {
            Assert.AreEqual(CliAction.None, CameraLogic.ParseCliAction(new string[0]));
            Assert.AreEqual(CliAction.None, CameraLogic.ParseCliAction(null));
        }

        [Test]
        public void Reset_AllAliasesAndPrefixes()
        {
            foreach (string a in new[] { "--reset", "-reset", "/reset", "reset", "--RESET", "-r", "/0", "--zero" })
            {
                Assert.AreEqual(CliAction.Reset, CameraLogic.ParseCliAction(new[] { a }), a);
            }
        }

        [Test]
        public void Privacy_AllAliases()
        {
            foreach (string a in new[] { "--privacy", "-p", "/down", "--sleep", "--mute", "Privacy" })
            {
                Assert.AreEqual(CliAction.Privacy, CameraLogic.ParseCliAction(new[] { a }), a);
            }
        }

        [Test]
        public void Resume_AllAliases()
        {
            foreach (string a in new[] { "--resume", "/up", "--wake", "--unmute" })
            {
                Assert.AreEqual(CliAction.Resume, CameraLogic.ParseCliAction(new[] { a }), a);
            }
        }

        [Test]
        public void UnknownArgs_AreIgnored_FirstKnownWins()
        {
            Assert.AreEqual(CliAction.None, CameraLogic.ParseCliAction(new[] { "--verbose", "foo" }));
            Assert.AreEqual(CliAction.Privacy, CameraLogic.ParseCliAction(new[] { "--verbose", "--privacy", "--reset" }));
        }

        [Test]
        public void NullAndWhitespaceArgs_DoNotThrow()
        {
            Assert.AreEqual(CliAction.Reset, CameraLogic.ParseCliAction(new[] { null, "  --reset  " }));
        }
    }

    [TestFixture]
    public class CameraSelectionTests
    {
        private readonly CameraDevice sparko = Cams.Make("SparkoCam Virtual Webcam");
        private readonly CameraDevice obsVirtual = Cams.Make("OBS Virtual Camera");
        private readonly CameraDevice obsbot = Cams.Make("OBSBOT Tiny 2 Lite StreamCamera", "Zoom", "Pan", "Tilt");
        private readonly CameraDevice tiltOnly = Cams.Make("Tilt Only Cam", "Tilt");

        [Test]
        public void Cli_SavedCameraWins_EvenWithoutControls()
        {
            var list = new List<CameraDevice> { obsbot, obsVirtual };
            Assert.AreSame(obsVirtual, CameraLogic.SelectCliCamera(list, "obs virtual camera"));
        }

        [Test]
        public void Cli_NoSaved_SkipsVirtualCams()
        {
            var list = new List<CameraDevice> { sparko, obsVirtual, obsbot };
            Assert.AreSame(obsbot, CameraLogic.SelectCliCamera(list, ""));
        }

        [Test]
        public void Cli_SavedMissing_FallsBack()
        {
            var list = new List<CameraDevice> { sparko, obsbot };
            Assert.AreSame(obsbot, CameraLogic.SelectCliCamera(list, "Unplugged Cam"));
        }

        [Test]
        public void Cli_TiltOnlyCamera_Qualifies()
        {
            var list = new List<CameraDevice> { sparko, tiltOnly };
            Assert.AreSame(tiltOnly, CameraLogic.SelectCliCamera(list, null));
        }

        [Test]
        public void Cli_OnlyVirtualCams_ReturnsNull()
        {
            Assert.IsNull(CameraLogic.SelectCliCamera(new List<CameraDevice> { sparko, obsVirtual }, ""));
            Assert.IsNull(CameraLogic.SelectCliCamera(new List<CameraDevice>(), ""));
            Assert.IsNull(CameraLogic.SelectCliCamera(null, ""));
        }

        [Test]
        public void Gui_SavedCameraWins()
        {
            var list = new List<CameraDevice> { obsbot, sparko };
            Assert.AreEqual(1, CameraLogic.SelectGuiCameraIndex(list, "SparkoCam Virtual Webcam"));
        }

        [Test]
        public void Gui_NoSaved_FirstZoomCamera()
        {
            var list = new List<CameraDevice> { sparko, tiltOnly, obsbot };
            Assert.AreEqual(2, CameraLogic.SelectGuiCameraIndex(list, ""));
        }

        [Test]
        public void Gui_NoZoomCameras_FirstCamera()
        {
            var list = new List<CameraDevice> { sparko, obsVirtual };
            Assert.AreEqual(0, CameraLogic.SelectGuiCameraIndex(list, "missing"));
        }

        [Test]
        public void Gui_Empty_MinusOne()
        {
            Assert.AreEqual(-1, CameraLogic.SelectGuiCameraIndex(new List<CameraDevice>(), ""));
        }
    }

    [TestFixture]
    public class CameraDeviceTests
    {
        [Test]
        public void Supports_ReflectsProperties()
        {
            var cam = Cams.Make("X", "Zoom");
            Assert.IsTrue(cam.SupportsZoom);
            Assert.IsFalse(cam.SupportsTilt);
            Assert.AreEqual("X", cam.ToString());
        }

        [Test]
        public void ToString_MarksNoZoom()
        {
            Assert.AreEqual("Y (No Zoom Control)", Cams.Make("Y").ToString());
        }

        [Test]
        public void Properties_AreCaseInsensitive()
        {
            var cam = Cams.Make("Z", "Tilt");
            Assert.IsTrue(cam.Properties.ContainsKey("tilt"));
        }
    }
}
