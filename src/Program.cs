using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CamMgr
{
    static class Program
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int dwProcessId);
        const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        static void Main(string[] args)
        {
            string cliAction = null;
            if (args != null && args.Length > 0)
            {
                foreach (string arg in args)
                {
                    string a = arg.ToLowerInvariant().Trim('-', '/');
                    if (a == "reset" || a == "0" || a == "r" || a == "zero")
                    {
                        cliAction = "reset";
                        break;
                    }
                    if (a == "privacy" || a == "down" || a == "sleep" || a == "mute" || a == "p")
                    {
                        cliAction = "privacy";
                        break;
                    }
                    if (a == "resume" || a == "up" || a == "wake" || a == "unmute")
                    {
                        cliAction = "resume";
                        break;
                    }
                }
            }

            if (!string.IsNullOrEmpty(cliAction))
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                try
                {
                    var stdOut = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
                    Console.SetOut(stdOut);
                }
                catch { }

                var cameras = WebcamController.GetCameras();
                CameraDevice targetCamera = null;

                // Load saved camera from AppSettings in AppData
                AppSettings settings = AppSettings.Load();
                string savedCam = settings.Camera;

                if (!string.IsNullOrEmpty(savedCam))
                {
                    foreach (var cam in cameras)
                    {
                        if (cam.Name.Equals(savedCam, StringComparison.OrdinalIgnoreCase))
                        {
                            targetCamera = cam;
                            break;
                        }
                    }
                }

                if (targetCamera == null)
                {
                    foreach (var cam in cameras)
                    {
                        if (cam.SupportsZoom || cam.Properties.ContainsKey("Tilt"))
                        {
                            targetCamera = cam;
                            break;
                        }
                    }
                }

                if (targetCamera == null)
                {
                    Console.WriteLine("[WebcamZoomManager] Error: No suitable webcam was found.");
                    Environment.ExitCode = 1;
                    return;
                }

                string msg = "";
                bool ok = false;

                if (cliAction == "reset")
                {
                    ok = WebcamController.ResetZoomToZero(targetCamera, out msg);
                }
                else if (cliAction == "privacy")
                {
                    ok = WebcamController.SetPrivacyMode(targetCamera, out msg);
                }
                else if (cliAction == "resume")
                {
                    ok = WebcamController.RestoreFromPrivacyMode(targetCamera, out msg);
                }

                try { File.WriteAllText(AppSettings.LogFilePath, DateTime.Now.ToString("o") + " " + msg + "\n"); } catch { }
                Console.WriteLine("[WebcamZoomManager] " + msg);
                Environment.ExitCode = ok ? 0 : 2;
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
