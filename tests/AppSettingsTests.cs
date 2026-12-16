using System;
using System.IO;

namespace CamMgr.Tests
{
    // Uses a private temp directory; never touches the real %APPDATA%\CamMgr\settings.json.
    [TestFixture]
    public class AppSettingsTests : IDisposable
    {
        private readonly string dir;
        private readonly string path;

        public AppSettingsTests()
        {
            dir = Path.Combine(Path.GetTempPath(), "CamMgr.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            path = Path.Combine(dir, "settings.json");
        }

        public void Dispose()
        {
            try { Directory.Delete(dir, true); } catch { }
        }

        [Test]
        public void MissingFile_ReturnsDefaults()
        {
            AppSettings s = AppSettings.Load(path);
            Assert.AreEqual("", s.Camera);
            Assert.AreEqual(0, s.Width, "0 = auto-size");
            Assert.AreEqual(0, s.Height, "0 = auto-size");
            Assert.IsFalse(s.TopMost);
            Assert.IsFalse(s.MinimizeToTray);
            Assert.IsFalse(s.Expanded);
        }

        [Test]
        public void RoundTrip_AllFields()
        {
            var s = new AppSettings { Camera = "OBSBOT Tiny 2 Lite StreamCamera", TopMost = true, MinimizeToTray = true, Width = 512, Height = 640, Expanded = true };
            s.Save(path);

            AppSettings r = AppSettings.Load(path);
            Assert.AreEqual(s.Camera, r.Camera);
            Assert.IsTrue(r.TopMost);
            Assert.IsTrue(r.MinimizeToTray);
            Assert.AreEqual(512, r.Width);
            Assert.AreEqual(640, r.Height);
            Assert.IsTrue(r.Expanded);
        }

        [Test]
        public void RoundTrip_CameraNameWithQuotesAndBackslashes()
        {
            var s = new AppSettings { Camera = "Weird \"Cam\" C:\\path\\x\\" };
            s.Save(path);
            Assert.AreEqual(s.Camera, AppSettings.Load(path).Camera);
        }

        [Test]
        public void ParsesExistingFileFormat()
        {
            File.WriteAllText(path, "{\n  \"camera\": \"OBSBOT Tiny 2 Lite StreamCamera\",\n  \"topMost\": true,\n  \"minimizeToTray\": false,\n  \"width\": 456,\n  \"height\": 403,\n  \"expanded\": false\n}\n");
            AppSettings r = AppSettings.Load(path);
            Assert.AreEqual("OBSBOT Tiny 2 Lite StreamCamera", r.Camera);
            Assert.IsTrue(r.TopMost);
            Assert.AreEqual(456, r.Width);
            Assert.AreEqual(403, r.Height);
        }

        [Test]
        public void ParsesCompactJsonAndBoolCase()
        {
            File.WriteAllText(path, "{\"camera\":\"A\",\"topMost\":TRUE,\"width\":500}");
            AppSettings r = AppSettings.Load(path);
            Assert.AreEqual("A", r.Camera);
            Assert.IsTrue(r.TopMost);
            Assert.AreEqual(500, r.Width);
            Assert.AreEqual(0, r.Height, "missing key -> default");
        }

        [Test]
        public void NegativeInt_Parses()
        {
            File.WriteAllText(path, "{ \"width\": -5 }");
            Assert.AreEqual(-5, AppSettings.Load(path).Width);
        }

        [Test]
        public void OverflowingInt_FallsBackToDefault()
        {
            File.WriteAllText(path, "{ \"height\": 99999999999 }");
            Assert.AreEqual(0, AppSettings.Load(path).Height);
        }

        [Test]
        public void GarbageFile_ReturnsDefaults()
        {
            File.WriteAllText(path, "not json at all");
            AppSettings r = AppSettings.Load(path);
            Assert.AreEqual("", r.Camera);
            Assert.AreEqual(0, r.Width);
        }

        [Test]
        public void NullCamera_SavesAsEmpty()
        {
            new AppSettings { Camera = null }.Save(path);
            Assert.AreEqual("", AppSettings.Load(path).Camera);
        }
    }
}
