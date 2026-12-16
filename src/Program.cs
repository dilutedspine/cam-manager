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
            CliAction cliAction = CameraLogic.ParseCliAction(args);

            if (cliAction != CliAction.None)
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                try
                {
                    var stdOut = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
                    Console.SetOut(stdOut);
                }
                catch { }

                var cameras = WebcamController.GetCameras();

                // Saved camera from AppSettings in AppData, else first camera with Zoom or Tilt
                AppSettings settings = AppSettings.Load();
                CameraDevice targetCamera = CameraLogic.SelectCliCamera(cameras, settings.Camera);

                if (targetCamera == null)
                {
                    Console.WriteLine("[WebcamZoomManager] Error: No suitable webcam was found.");
                    Environment.ExitCode = 1;
                    return;
                }

                string msg = "";
                bool ok = false;

                if (cliAction == CliAction.Reset)
                {
                    ok = WebcamController.ResetZoomToZero(targetCamera, out msg);
                }
                else if (cliAction == CliAction.Privacy)
                {
                    ok = WebcamController.SetPrivacyMode(targetCamera, out msg);
                }
                else if (cliAction == CliAction.Resume)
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
