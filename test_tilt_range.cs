using System;
using System.Threading;

namespace CamTest
{
    class Program
    {
        static void Main()
        {
            var cameras = CamMgr.WebcamController.GetCameras();
            foreach (var cam in cameras)
            {
                if (cam.Name.Contains("OBSBOT"))
                {
                    Console.WriteLine("Camera: " + cam.Name);

                    int cur;
                    CamMgr.CameraControlFlags f;
                    CamMgr.WebcamController.GetCameraControl(cam.MonikerString, CamMgr.CameraControlProperty.Tilt, out cur, out f);
                    Console.WriteLine("Starting Tilt: " + cur);

                    int[] testTilts = new int[] { -90, -45, -20, 0, 20, 45, 90 };
                    foreach (int target in testTilts)
                    {
                        Console.WriteLine("\n--- Testing Target Tilt: " + target + " ---");
                        bool ok = CamMgr.WebcamController.SetCameraControl(cam.MonikerString, CamMgr.CameraControlProperty.Tilt, target);
                        Console.WriteLine("Set hr ok: " + ok);
                        Thread.Sleep(2000);
                        CamMgr.WebcamController.GetCameraControl(cam.MonikerString, CamMgr.CameraControlProperty.Tilt, out cur, out f);
                        Console.WriteLine("Tilt after 2s: " + cur);
                    }
                }
            }
        }
    }
}
