using System;

namespace CamMgr.Tests
{
    // Hardware-independent checks: these must pass on CI runners (no cameras) and on dev machines.
    // Nothing here ever calls Set*, so no camera is moved.
    [TestFixture]
    public class WebcamControllerTests
    {
        [Test]
        public void GetCameras_DoesNotThrow()
        {
            // On CI this enumerates zero devices; locally it lists real cameras (read-only).
            var cams = WebcamController.GetCameras();
            Assert.IsTrue(cams != null);
            Console.WriteLine("        (enumerated " + cams.Count + " camera(s))");
        }

        [Test]
        public void CreateFilter_EmptyMoniker_ReturnsNull()
        {
            Assert.IsNull(WebcamController.CreateFilter(""));
            Assert.IsNull(WebcamController.CreateFilter(null));
        }

        [Test]
        public void Actions_NullCamera_FailGracefully()
        {
            string msg;
            Assert.IsFalse(WebcamController.ResetZoomToZero(null, out msg));
            Assert.AreEqual("No camera selected.", msg);
            Assert.IsFalse(WebcamController.SetPrivacyMode(null, out msg));
            Assert.IsFalse(WebcamController.RestoreFromPrivacyMode(null, out msg));
            Assert.IsFalse(WebcamController.CenterPanTilt(null, out msg));
        }

        [Test]
        public void ResetZoom_CameraWithoutZoom_FailsWithoutTouchingHardware()
        {
            string msg;
            Assert.IsFalse(WebcamController.ResetZoomToZero(Cams.Make("OBS Virtual Camera"), out msg));
            Assert.AreEqual("Camera does not support hardware zoom.", msg);
        }

        [Test]
        public void Privacy_CameraWithoutTilt_FailsWithoutTouchingHardware()
        {
            string msg;
            Assert.IsFalse(WebcamController.SetPrivacyMode(Cams.Make("OBS Virtual Camera", "Zoom"), out msg));
            Assert.IsTrue(msg.Contains("Tilt"), msg);
        }
    }
}
