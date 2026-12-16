using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CamMgr
{
    public class MainForm : Form
    {
        private const int DEFAULT_WIDTH = 440;

        // UI Controls - Header & Core
        private Panel pnlCam;
        private Label lblCamTitle;
        private ComboBox cboCameras;
        private Button btnRefresh;
        private Button btnResetZero;
        private Button btnPrivacy;

        // Zoom Card
        private Panel pnlZoom;
        private Label lblCurrentZoom;
        private Label lblZoomRange;
        private TrackBar trackZoom;
        private FlowLayoutPanel panelZoomPresets;

        // Toggle & Options Row
        private Button btnToggleMore;
        private Panel pnlOptions;
        private CheckBox chkAlwaysOnTop;
        private CheckBox chkMinimizeToTray;

        // Pan & Tilt Card
        private Panel pnlPanTilt;
        private Label lblPtzHeader;
        private Button btnCenterPanTilt;
        private Label lblPanTitle;
        private Label lblPanVal;
        private TrackBar trackPan;
        private Label lblTiltTitle;
        private Label lblTiltVal;
        private TrackBar trackTilt;

        // Exposure & Focus Card
        private Panel pnlExpFocus;
        private Label lblExpHeader;
        private Label lblExposureVal;
        private CheckBox chkAutoExposure;
        private TrackBar trackExposure;
        private Label lblFocusHeader;
        private Label lblFocusVal;
        private CheckBox chkAutoFocus;
        private TrackBar trackFocus;

        // Status & Tray
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private Timer autoRefreshTimer;

        // State
        private bool isExpanded = false;
        private bool isPrivacyModeActive = false;
        private bool isAutoSizing = true;
        private bool isUpdatingUi = false;
        private List<CameraDevice> cameras = new List<CameraDevice>();
        private CameraDevice selectedCamera = null;
        private AppSettings appSettings;

        public MainForm()
        {
            appSettings = AppSettings.Load();
            InitializeUi();
            LoadCameras();
        }

        private void InitializeUi()
        {
            this.Text = "Webcam Zoom Manager";
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(380, 280);
            this.ClientSize = new Size(DEFAULT_WIDTH, 360);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.BackColor = Color.FromArgb(246, 248, 250);
            this.ForeColor = Color.FromArgb(33, 37, 41);
            this.DoubleBuffered = true;

            // App Icon
            try
            {
                using (Bitmap bmp = CreateIconBitmap(32))
                {
                    this.Icon = Icon.FromHandle(bmp.GetHicon());
                }
            }
            catch { }

            // 1. Camera Selector Row
            pnlCam = new Panel { Height = 34 };
            lblCamTitle = new Label
            {
                Text = "Camera:",
                Location = new Point(0, 6),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            cboCameras = new ComboBox
            {
                Location = new Point(68, 3),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f)
            };
            cboCameras.SelectedIndexChanged += (s, e) => { if (!isUpdatingUi) { OnCameraSelected(); SaveSettings(); } };

            btnRefresh = new Button
            {
                Text = "🔄",
                Width = 36,
                Height = 28,
                FlatStyle = FlatStyle.System
            };
            btnRefresh.Click += (s, e) => LoadCameras();

            pnlCam.Controls.Add(lblCamTitle);
            pnlCam.Controls.Add(cboCameras);
            pnlCam.Controls.Add(btnRefresh);
            this.Controls.Add(pnlCam);

            // 2. Primary Hero Button: Reset Zoom to 0
            btnResetZero = new Button
            {
                Text = "🎯  Reset Zoom to 0",
                Height = 52,
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 13f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnResetZero.FlatAppearance.BorderSize = 0;
            btnResetZero.Click += (s, e) => ResetZoomToZero();
            this.Controls.Add(btnResetZero);

            // 2b. Privacy Mode Button (Points camera straight down)
            btnPrivacy = new Button
            {
                Text = "🙈  Privacy Mode (Point Down)",
                Height = 38,
                BackColor = Color.FromArgb(73, 80, 87),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnPrivacy.FlatAppearance.BorderSize = 0;
            btnPrivacy.Click += (s, e) => TogglePrivacyMode();
            this.Controls.Add(btnPrivacy);

            // 3. Zoom Card
            pnlZoom = new Panel
            {
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            lblCurrentZoom = new Label
            {
                Text = "Current Zoom: 0",
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(13, 110, 253)
            };

            lblZoomRange = new Label
            {
                Text = "(0 - 100)",
                AutoSize = true,
                ForeColor = Color.FromArgb(108, 117, 125),
                Font = new Font("Segoe UI", 8.5f)
            };

            trackZoom = new TrackBar
            {
                Minimum = 0,
                Maximum = 100,
                TickStyle = TickStyle.None,
                Height = 42
            };
            trackZoom.Scroll += (s, e) => { if (!isUpdatingUi) ApplyZoom(trackZoom.Value); };

            panelZoomPresets = new FlowLayoutPanel
            {
                WrapContents = false,
                Height = 32,
                Margin = new Padding(0)
            };

            int[] presets = new int[] { 0, 10, 25, 50, 75, 100 };
            foreach (int val in presets)
            {
                Button btnPreset = new Button
                {
                    Text = val == 0 ? "0 (Min)" : val.ToString(),
                    Width = val == 0 ? 64 : 46,
                    Height = 28,
                    Tag = val,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(243, 244, 246),
                    ForeColor = Color.FromArgb(33, 37, 41),
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                    Margin = new Padding(3, 0, 3, 0),
                    Cursor = Cursors.Hand
                };
                btnPreset.FlatAppearance.BorderColor = Color.FromArgb(220, 224, 230);
                btnPreset.Click += (s, e) => ApplyZoom((int)((Button)s).Tag);
                panelZoomPresets.Controls.Add(btnPreset);
            }

            pnlZoom.Controls.Add(lblCurrentZoom);
            pnlZoom.Controls.Add(lblZoomRange);
            pnlZoom.Controls.Add(trackZoom);
            pnlZoom.Controls.Add(panelZoomPresets);
            this.Controls.Add(pnlZoom);

            // 4. Toggle More Controls Button
            btnToggleMore = new Button
            {
                Text = "▼  More Controls (Pan, Tilt, Focus, Exposure)",
                Height = 32,
                FlatStyle = FlatStyle.System,
                Font = new Font("Segoe UI", 9f)
            };
            btnToggleMore.Click += (s, e) => ToggleMoreControls();
            this.Controls.Add(btnToggleMore);

            // 5. Options Row
            pnlOptions = new Panel { Height = 28 };
            chkAlwaysOnTop = new CheckBox
            {
                Text = "Always on top",
                Location = new Point(0, 3),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f)
            };
            chkAlwaysOnTop.CheckedChanged += (s, e) => { this.TopMost = chkAlwaysOnTop.Checked; SaveSettings(); };

            chkMinimizeToTray = new CheckBox
            {
                Text = "Minimize to tray",
                Location = new Point(130, 3),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f)
            };
            chkMinimizeToTray.CheckedChanged += (s, e) => SaveSettings();

            pnlOptions.Controls.Add(chkAlwaysOnTop);
            pnlOptions.Controls.Add(chkMinimizeToTray);
            this.Controls.Add(pnlOptions);

            // 6. Pan & Tilt Card
            pnlPanTilt = new Panel
            {
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };
            BuildPanTiltControls();
            this.Controls.Add(pnlPanTilt);

            // 7. Exposure & Focus Card
            pnlExpFocus = new Panel
            {
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };
            BuildExpFocusControls();
            this.Controls.Add(pnlExpFocus);

            // Status Bar
            statusStrip = new StatusStrip();
            statusLabel = new ToolStripStatusLabel { Text = "Ready" };
            statusStrip.Items.Add(statusLabel);
            this.Controls.Add(statusStrip);

            // System Tray Menu & Icon
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("🎯 Reset Zoom to 0", null, (s, e) => ResetZoomToZero());
            trayMenu.Items.Add("🙈 Privacy Mode (Point Down)", null, (s, e) => TogglePrivacyMode());
            trayMenu.Items.Add("Center Pan & Tilt", null, (s, e) => CenterPanTilt());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Open Window", null, (s, e) => RestoreFromTray());
            trayMenu.Items.Add("Exit", null, (s, e) => Application.Exit());

            trayIcon = new NotifyIcon
            {
                Text = "Webcam Zoom Manager",
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            try
            {
                using (Bitmap bmp = CreateIconBitmap(16))
                {
                    trayIcon.Icon = Icon.FromHandle(bmp.GetHicon());
                }
            }
            catch { }
            trayIcon.DoubleClick += (s, e) => RestoreFromTray();

            // Auto-refresh timer
            autoRefreshTimer = new Timer { Interval = 3000 };
            autoRefreshTimer.Tick += (s, e) => RefreshHardwareValues();
            autoRefreshTimer.Start();

            this.Resize += MainForm_Resize;
            this.FormClosing += MainForm_FormClosing;

            isAutoSizing = true;
            ApplyLoadedSettings();
            LayoutAllControls();
        }

        private void ApplyLoadedSettings()
        {
            if (appSettings == null) return;
            if (appSettings.Width >= 380 && appSettings.Height >= 280)
            {
                this.Size = new Size(appSettings.Width, appSettings.Height);
                isAutoSizing = false;
            }
            chkAlwaysOnTop.Checked = appSettings.TopMost;
            chkMinimizeToTray.Checked = appSettings.MinimizeToTray;
            this.TopMost = appSettings.TopMost;

            if (appSettings.Expanded)
            {
                ToggleMoreControls();
            }
        }

        private void BuildPanTiltControls()
        {
            lblPtzHeader = new Label
            {
                Text = "Pan & Tilt",
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(13, 110, 253)
            };

            btnCenterPanTilt = new Button
            {
                Text = "Center (0,0)",
                Width = 90,
                Height = 26,
                FlatStyle = FlatStyle.System,
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand
            };
            btnCenterPanTilt.Click += (s, e) => CenterPanTilt();

            lblPanTitle = new Label { Text = "Pan", AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            lblPanVal = new Label { Text = "0", AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(108, 117, 125) };
            trackPan = new TrackBar { Height = 42, Minimum = -130, Maximum = 130, TickStyle = TickStyle.None };
            trackPan.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Pan, trackPan.Value);
                lblPanVal.Text = string.Format("{0} ({1} to {2})", trackPan.Value, trackPan.Minimum, trackPan.Maximum);
            };

            lblTiltTitle = new Label { Text = "Tilt", AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            lblTiltVal = new Label { Text = "0", AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(108, 117, 125) };
            trackTilt = new TrackBar { Height = 42, Minimum = -90, Maximum = 90, TickStyle = TickStyle.None };
            trackTilt.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                int val = trackTilt.Value;
                if (val < -85) val = -85;
                if (val > 85) val = 85;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Tilt, val);
                lblTiltVal.Text = string.Format("{0} ({1} to {2})", trackTilt.Value, trackTilt.Minimum, trackTilt.Maximum);
            };

            pnlPanTilt.Controls.Add(lblPtzHeader);
            pnlPanTilt.Controls.Add(btnCenterPanTilt);
            pnlPanTilt.Controls.Add(lblPanTitle);
            pnlPanTilt.Controls.Add(lblPanVal);
            pnlPanTilt.Controls.Add(trackPan);
            pnlPanTilt.Controls.Add(lblTiltTitle);
            pnlPanTilt.Controls.Add(lblTiltVal);
            pnlPanTilt.Controls.Add(trackTilt);
        }

        private void BuildExpFocusControls()
        {
            lblExpHeader = new Label
            {
                Text = "Exposure",
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(13, 110, 253)
            };

            chkAutoExposure = new CheckBox
            {
                Text = "Auto",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f)
            };
            chkAutoExposure.CheckedChanged += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                CameraControlFlags flags = chkAutoExposure.Checked ? CameraControlFlags.Auto : CameraControlFlags.Manual;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Exposure, trackExposure.Value, flags);
                trackExposure.Enabled = !chkAutoExposure.Checked;
            };

            lblExposureVal = new Label { Text = "-5", AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(108, 117, 125) };
            trackExposure = new TrackBar { Height = 42, Minimum = -13, Maximum = -2, TickStyle = TickStyle.None };
            trackExposure.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Exposure, trackExposure.Value, CameraControlFlags.Manual);
                lblExposureVal.Text = string.Format("{0} ({1} to {2})", trackExposure.Value, trackExposure.Minimum, trackExposure.Maximum);
            };

            lblFocusHeader = new Label
            {
                Text = "Focus",
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(13, 110, 253)
            };

            chkAutoFocus = new CheckBox
            {
                Text = "Auto",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f)
            };
            chkAutoFocus.CheckedChanged += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                CameraControlFlags flags = chkAutoFocus.Checked ? CameraControlFlags.Auto : CameraControlFlags.Manual;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Focus, trackFocus.Value, flags);
                trackFocus.Enabled = !chkAutoFocus.Checked;
            };

            lblFocusVal = new Label { Text = "0", AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(108, 117, 125) };
            trackFocus = new TrackBar { Height = 42, Minimum = 0, Maximum = 100, TickStyle = TickStyle.None };
            trackFocus.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Focus, trackFocus.Value, CameraControlFlags.Manual);
                lblFocusVal.Text = string.Format("{0} ({1} to {2})", trackFocus.Value, trackFocus.Minimum, trackFocus.Maximum);
            };

            pnlExpFocus.Controls.Add(lblExpHeader);
            pnlExpFocus.Controls.Add(chkAutoExposure);
            pnlExpFocus.Controls.Add(lblExposureVal);
            pnlExpFocus.Controls.Add(trackExposure);
            pnlExpFocus.Controls.Add(lblFocusHeader);
            pnlExpFocus.Controls.Add(chkAutoFocus);
            pnlExpFocus.Controls.Add(lblFocusVal);
            pnlExpFocus.Controls.Add(trackFocus);
        }

        private void LayoutAllControls()
        {
            int pad = 14;
            int contentWidth = Math.Max(320, this.ClientSize.Width - (pad * 2));

            // 1. Camera Selector
            pnlCam.Location = new Point(pad, 12);
            pnlCam.Width = contentWidth;
            cboCameras.Width = contentWidth - btnRefresh.Width - 80;
            btnRefresh.Location = new Point(pnlCam.Width - btnRefresh.Width, 1);

            // 2. Big Reset Button
            btnResetZero.Location = new Point(pad, pnlCam.Bottom + 10);
            btnResetZero.Width = contentWidth;

            // 2b. Privacy Mode Button
            btnPrivacy.Location = new Point(pad, btnResetZero.Bottom + 8);
            btnPrivacy.Width = contentWidth;

            // 3. Zoom Card Internals
            lblCurrentZoom.Location = new Point(12, 10);
            lblZoomRange.Location = new Point(contentWidth - lblZoomRange.PreferredWidth - 14, 11);

            trackZoom.Location = new Point(8, lblCurrentZoom.Bottom + 4);
            trackZoom.Width = contentWidth - 16;

            panelZoomPresets.Location = new Point(10, trackZoom.Bottom + 4);
            panelZoomPresets.Width = contentWidth - 20;

            pnlZoom.Location = new Point(pad, btnPrivacy.Bottom + 12);
            pnlZoom.Width = contentWidth;
            pnlZoom.Height = panelZoomPresets.Bottom + 12;

            // 4. Toggle More Controls
            btnToggleMore.Location = new Point(pad, pnlZoom.Bottom + 10);
            btnToggleMore.Width = contentWidth;

            // 5. Options Row
            pnlOptions.Location = new Point(pad, btnToggleMore.Bottom + 8);
            pnlOptions.Width = contentWidth;

            int lastY = pnlOptions.Bottom;

            // 6. Expandable Cards
            if (isExpanded)
            {
                pnlPanTilt.Visible = true;
                pnlExpFocus.Visible = true;

                // Layout Pan & Tilt Card
                pnlPanTilt.Location = new Point(pad, lastY + 10);
                pnlPanTilt.Width = contentWidth;
                LayoutPanTiltCard(contentWidth);

                // Layout Exposure & Focus Card
                pnlExpFocus.Location = new Point(pad, pnlPanTilt.Bottom + 10);
                pnlExpFocus.Width = contentWidth;
                LayoutExpFocusCard(contentWidth);

                lastY = pnlExpFocus.Bottom;
            }
            else
            {
                pnlPanTilt.Visible = false;
                pnlExpFocus.Visible = false;
            }

            if (isAutoSizing)
            {
                int neededHeight = lastY + statusStrip.Height + 14;
                this.ClientSize = new Size(this.ClientSize.Width, neededHeight);
            }
        }

        private void LayoutPanTiltCard(int cardWidth)
        {
            lblPtzHeader.Location = new Point(12, 10);
            btnCenterPanTilt.Location = new Point(cardWidth - btnCenterPanTilt.Width - 12, 8);

            // Pan Row
            lblPanTitle.Location = new Point(12, lblPtzHeader.Bottom + 10);
            lblPanVal.Location = new Point(cardWidth - lblPanVal.PreferredWidth - 14, lblPanTitle.Top);
            trackPan.Location = new Point(8, lblPanTitle.Bottom + 4);
            trackPan.Width = cardWidth - 16;

            // Tilt Row
            lblTiltTitle.Location = new Point(12, trackPan.Bottom + 6);
            lblTiltVal.Location = new Point(cardWidth - lblTiltVal.PreferredWidth - 14, lblTiltTitle.Top);
            trackTilt.Location = new Point(8, lblTiltTitle.Bottom + 4);
            trackTilt.Width = cardWidth - 16;

            pnlPanTilt.Height = trackTilt.Bottom + 12;
        }

        private void LayoutExpFocusCard(int cardWidth)
        {
            // Exposure Row
            lblExpHeader.Location = new Point(12, 10);
            chkAutoExposure.Location = new Point(cardWidth - chkAutoExposure.PreferredSize.Width - 14, 10);
            lblExposureVal.Location = new Point(chkAutoExposure.Left - lblExposureVal.PreferredWidth - 12, 11);
            trackExposure.Location = new Point(8, lblExpHeader.Bottom + 4);
            trackExposure.Width = cardWidth - 16;

            // Focus Row
            lblFocusHeader.Location = new Point(12, trackExposure.Bottom + 8);
            chkAutoFocus.Location = new Point(cardWidth - chkAutoFocus.PreferredSize.Width - 14, lblFocusHeader.Top);
            lblFocusVal.Location = new Point(chkAutoFocus.Left - lblFocusVal.PreferredWidth - 12, lblFocusHeader.Top + 1);
            trackFocus.Location = new Point(8, lblFocusHeader.Bottom + 4);
            trackFocus.Width = cardWidth - 16;

            pnlExpFocus.Height = trackFocus.Bottom + 12;
        }

        private void ToggleMoreControls()
        {
            isExpanded = !isExpanded;
            btnToggleMore.Text = isExpanded ? "▲  Fewer Controls" : "▼  More Controls (Pan, Tilt, Focus, Exposure)";

            isAutoSizing = true;
            LayoutAllControls();
        }

        private Bitmap CreateIconBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (SolidBrush brush = new SolidBrush(Color.FromArgb(13, 110, 253)))
                {
                    g.FillEllipse(brush, 1, 1, size - 2, size - 2);
                }

                using (Pen pen = new Pen(Color.White, Math.Max(1.5f, size / 9f)))
                {
                    int center = size / 2;
                    int r = size / 4;
                    g.DrawEllipse(pen, center - r, center - r, r * 2, r * 2);
                    g.DrawLine(pen, center, 2, center, size - 3);
                    g.DrawLine(pen, 2, center, size - 3, center);
                }
            }
            return bmp;
        }

        private void LoadCameras()
        {
            isUpdatingUi = true;
            cboCameras.Items.Clear();

            cameras = WebcamController.GetCameras();

            int selectedIndex = -1;
            string savedCam = appSettings != null ? appSettings.Camera : "";

            for (int i = 0; i < cameras.Count; i++)
            {
                var cam = cameras[i];
                cboCameras.Items.Add(cam);

                if (!string.IsNullOrEmpty(savedCam) && cam.Name.Equals(savedCam, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = i;
                }
                else if (selectedIndex == -1 && cam.SupportsZoom)
                {
                    selectedIndex = i;
                }
            }

            if (selectedIndex >= 0 && selectedIndex < cboCameras.Items.Count)
            {
                cboCameras.SelectedIndex = selectedIndex;
            }
            else if (cboCameras.Items.Count > 0)
            {
                cboCameras.SelectedIndex = 0;
            }

            isUpdatingUi = false;
            OnCameraSelected();
        }

        private void OnCameraSelected()
        {
            selectedCamera = cboCameras.SelectedItem as CameraDevice;
            if (selectedCamera == null)
            {
                btnResetZero.Enabled = false;
                trackZoom.Enabled = false;
                panelZoomPresets.Enabled = false;
                lblCurrentZoom.Text = "Current Zoom: --";
                statusLabel.Text = "No camera selected.";
                return;
            }

            if (!selectedCamera.SupportsZoom)
            {
                btnResetZero.Enabled = false;
                trackZoom.Enabled = false;
                panelZoomPresets.Enabled = false;
                lblCurrentZoom.Text = "No zoom control";
                lblZoomRange.Text = "";
                statusLabel.Text = "Selected camera does not expose IAMCameraControl Zoom.";
                return;
            }

            btnResetZero.Enabled = true;
            trackZoom.Enabled = true;
            panelZoomPresets.Enabled = true;

            CameraPropertyInfo z = selectedCamera.Properties["Zoom"];
            trackZoom.Minimum = z.Min;
            trackZoom.Maximum = z.Max;
            lblZoomRange.Text = string.Format("({0} - {1})", z.Min, z.Max);

            // Configure expandable controls if available
            if (selectedCamera.Properties.ContainsKey("Pan"))
            {
                CameraPropertyInfo p = selectedCamera.Properties["Pan"];
                trackPan.Minimum = p.Min;
                trackPan.Maximum = p.Max;
            }
            if (selectedCamera.Properties.ContainsKey("Tilt"))
            {
                CameraPropertyInfo t = selectedCamera.Properties["Tilt"];
                trackTilt.Minimum = t.Min;
                trackTilt.Maximum = t.Max;
            }
            if (selectedCamera.Properties.ContainsKey("Exposure"))
            {
                CameraPropertyInfo exp = selectedCamera.Properties["Exposure"];
                trackExposure.Minimum = exp.Min;
                trackExposure.Maximum = exp.Max;
            }
            if (selectedCamera.Properties.ContainsKey("Focus"))
            {
                CameraPropertyInfo foc = selectedCamera.Properties["Focus"];
                trackFocus.Minimum = foc.Min;
                trackFocus.Maximum = foc.Max;
            }

            LayoutAllControls();
            RefreshHardwareValues();
            statusLabel.Text = "Ready. Camera: " + selectedCamera.Name;
        }

        public void ResetZoomToZero()
        {
            if (selectedCamera == null)
            {
                statusLabel.Text = "Error: No camera selected.";
                return;
            }

            string msg;
            bool ok = WebcamController.ResetZoomToZero(selectedCamera, out msg);
            statusLabel.Text = msg;

            if (ok)
            {
                RefreshHardwareValues();
                FlashButtonSuccess();
            }
        }

        public void TogglePrivacyMode()
        {
            if (selectedCamera == null)
            {
                statusLabel.Text = "Error: No camera selected.";
                return;
            }

            string msg;
            if (!isPrivacyModeActive)
            {
                bool ok = WebcamController.SetPrivacyMode(selectedCamera, out msg);
                statusLabel.Text = msg;
                if (ok)
                {
                    isPrivacyModeActive = true;
                    UpdatePrivacyButtonUi(true);
                }
            }
            else
            {
                bool ok = WebcamController.RestoreFromPrivacyMode(selectedCamera, out msg);
                statusLabel.Text = msg;
                if (ok)
                {
                    isPrivacyModeActive = false;
                    UpdatePrivacyButtonUi(false);
                }
            }

            RefreshHardwareValues();
        }

        private void UpdatePrivacyButtonUi(bool inPrivacy)
        {
            if (inPrivacy)
            {
                btnPrivacy.Text = "👀  Resume View (Tilt Up)";
                btnPrivacy.BackColor = Color.FromArgb(25, 135, 84); // Success green
            }
            else
            {
                btnPrivacy.Text = "🙈  Privacy Mode (Point Down)";
                btnPrivacy.BackColor = Color.FromArgb(73, 80, 87); // Sleek dark slate
            }
        }

        public void CenterPanTilt()
        {
            if (selectedCamera == null) return;
            string msg;
            WebcamController.CenterPanTilt(selectedCamera, out msg);
            statusLabel.Text = msg;
            RefreshHardwareValues();
        }

        public void ApplyZoom(int value)
        {
            if (selectedCamera == null || !selectedCamera.SupportsZoom) return;

            CameraPropertyInfo z = selectedCamera.Properties["Zoom"];
            if (value < z.Min) value = z.Min;
            if (value > z.Max) value = z.Max;

            bool ok = WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Zoom, value);
            if (ok)
            {
                statusLabel.Text = string.Format("Zoom set to {0} at {1:T}", value, DateTime.Now);
                RefreshHardwareValues();
            }
        }

        private void RefreshHardwareValues()
        {
            if (selectedCamera == null || !selectedCamera.SupportsZoom) return;

            isUpdatingUi = true;

            // Zoom
            int curZoom;
            CameraControlFlags zFlags;
            if (WebcamController.GetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Zoom, out curZoom, out zFlags))
            {
                lblCurrentZoom.Text = string.Format("Current Zoom: {0}", curZoom);
                if (curZoom >= trackZoom.Minimum && curZoom <= trackZoom.Maximum)
                {
                    trackZoom.Value = curZoom;
                }
            }

            // Pan & Tilt
            int curPan, curTilt;
            CameraControlFlags pFlags, tFlags;
            if (WebcamController.GetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Pan, out curPan, out pFlags))
            {
                lblPanVal.Text = string.Format("{0} ({1} to {2})", curPan, trackPan.Minimum, trackPan.Maximum);
                if (curPan >= trackPan.Minimum && curPan <= trackPan.Maximum) trackPan.Value = curPan;
            }
            if (WebcamController.GetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Tilt, out curTilt, out tFlags))
            {
                lblTiltVal.Text = string.Format("{0} ({1} to {2})", curTilt, trackTilt.Minimum, trackTilt.Maximum);
                if (curTilt >= trackTilt.Minimum && curTilt <= trackTilt.Maximum) trackTilt.Value = curTilt;

                // Sync privacy mode button with hardware tilt angle (-70 or lower is pointing down)
                bool isDown = curTilt <= -70;
                if (isDown != isPrivacyModeActive)
                {
                    isPrivacyModeActive = isDown;
                    UpdatePrivacyButtonUi(isDown);
                }
            }

            // Exposure
            int curExp;
            CameraControlFlags expFlags;
            if (WebcamController.GetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Exposure, out curExp, out expFlags))
            {
                lblExposureVal.Text = string.Format("{0} ({1} to {2})", curExp, trackExposure.Minimum, trackExposure.Maximum);
                if (curExp >= trackExposure.Minimum && curExp <= trackExposure.Maximum) trackExposure.Value = curExp;
                chkAutoExposure.Checked = (expFlags & CameraControlFlags.Auto) != 0;
                trackExposure.Enabled = !chkAutoExposure.Checked;
            }

            // Focus
            int curFocus;
            CameraControlFlags focFlags;
            if (WebcamController.GetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Focus, out curFocus, out focFlags))
            {
                lblFocusVal.Text = string.Format("{0} ({1} to {2})", curFocus, trackFocus.Minimum, trackFocus.Maximum);
                if (curFocus >= trackFocus.Minimum && curFocus <= trackFocus.Maximum) trackFocus.Value = curFocus;
                chkAutoFocus.Checked = (focFlags & CameraControlFlags.Auto) != 0;
                trackFocus.Enabled = !chkAutoFocus.Checked;
            }

            isUpdatingUi = false;
        }

        private void FlashButtonSuccess()
        {
            Color orig = btnResetZero.BackColor;
            btnResetZero.BackColor = Color.FromArgb(25, 135, 84); // Success green
            Timer t = new Timer { Interval = 600 };
            t.Tick += (s, e) =>
            {
                btnResetZero.BackColor = orig;
                t.Stop();
                t.Dispose();
            };
            t.Start();
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (chkMinimizeToTray.Checked && this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                trayIcon.ShowBalloonTip(1500, "Webcam Zoom Manager", "Running in tray. Right-click to Reset Zoom anytime.", ToolTipIcon.Info);
                return;
            }

            // User resized via drag handle
            isAutoSizing = false;
            LayoutAllControls();
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.BringToFront();
            this.Activate();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (chkMinimizeToTray.Checked && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                return;
            }

            autoRefreshTimer.Stop();
            trayIcon.Visible = false;
        }

        private void SaveSettings()
        {
            if (appSettings == null) return;
            appSettings.Camera = selectedCamera != null ? selectedCamera.Name : "";
            appSettings.TopMost = chkAlwaysOnTop.Checked;
            appSettings.MinimizeToTray = chkMinimizeToTray.Checked;
            appSettings.Width = this.Width;
            appSettings.Height = this.Height;
            appSettings.Expanded = isExpanded;
            appSettings.Save();
        }
    }
}
