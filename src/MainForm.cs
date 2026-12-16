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
        private const int VALUE_LABEL_WIDTH = 170;

        // OBSBOT Tiny firmware reports Tilt -90..90 but silently ignores +/-90; +/-85 reaches the physical stops.
        // The Tilt slider range is clamped to this so the value shown is always the value actually sent.
        private const int TILT_SAFE_LIMIT = 85;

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
        private ToolStripMenuItem trayPrivacyItem;
        private Timer autoRefreshTimer;

        // State
        private bool isExpanded = false;
        private bool isPrivacyModeActive = false;
        private bool isAutoSizing = true;      // true = window height follows content
        private bool isUserResizing = false;   // true while the user drags a window edge
        private Size sizeAtResizeBegin;
        private bool isInitializing = true;    // suppresses SaveSettings until startup is complete
        private bool isUpdatingUi = false;
        private List<CameraDevice> cameras = new List<CameraDevice>();
        private CameraDevice selectedCamera = null;
        private AppSettings appSettings;

        public MainForm()
        {
            appSettings = AppSettings.Load();
            InitializeUi();
            LoadCameras();
            isInitializing = false;

            // Persist the auto-selected camera so CLI actions (--reset/--privacy) target the same device.
            if (string.IsNullOrEmpty(appSettings.Camera) && selectedCamera != null)
            {
                SaveSettings();
            }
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
            trayPrivacyItem = new ToolStripMenuItem("🙈 Privacy Mode (Point Down)", null, (s, e) => TogglePrivacyMode());
            trayMenu.Items.Add(trayPrivacyItem);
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
            this.ResizeBegin += MainForm_ResizeBegin;
            this.ResizeEnd += MainForm_ResizeEnd;
            this.FormClosing += MainForm_FormClosing;

            isAutoSizing = true;
            ApplyLoadedSettings();
            LayoutAllControls();
        }

        private void ApplyLoadedSettings()
        {
            if (appSettings == null) return;

            chkAlwaysOnTop.Checked = appSettings.TopMost;
            chkMinimizeToTray.Checked = appSettings.MinimizeToTray;
            this.TopMost = appSettings.TopMost;

            isExpanded = appSettings.Expanded;
            UpdateToggleMoreText();

            // Width and height are restored independently; a height of 0 means "auto-size to content".
            int width = appSettings.Width >= this.MinimumSize.Width ? appSettings.Width : this.Width;
            int height = this.Height;
            if (appSettings.Height >= this.MinimumSize.Height)
            {
                height = appSettings.Height;
                isAutoSizing = false; // must be set before resizing so layout doesn't override the saved height
            }
            this.Size = new Size(width, height);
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
            lblPanVal = CreateValueLabel("0");
            trackPan = new TrackBar { Height = 42, Minimum = -130, Maximum = 130, TickStyle = TickStyle.None };
            trackPan.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Pan, trackPan.Value);
                lblPanVal.Text = FormatSliderValue(trackPan.Value, trackPan);
            };

            lblTiltTitle = new Label { Text = "Tilt", AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            lblTiltVal = CreateValueLabel("0");
            trackTilt = new TrackBar { Height = 42, Minimum = -TILT_SAFE_LIMIT, Maximum = TILT_SAFE_LIMIT, TickStyle = TickStyle.None };
            trackTilt.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                // Slider range is already clamped to +/-TILT_SAFE_LIMIT in ConfigureSlider
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Tilt, trackTilt.Value);
                lblTiltVal.Text = FormatSliderValue(trackTilt.Value, trackTilt);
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

            lblExposureVal = CreateValueLabel("-5");
            trackExposure = new TrackBar { Height = 42, Minimum = -13, Maximum = -2, TickStyle = TickStyle.None };
            trackExposure.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Exposure, trackExposure.Value, CameraControlFlags.Manual);
                lblExposureVal.Text = FormatSliderValue(trackExposure.Value, trackExposure);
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

            lblFocusVal = CreateValueLabel("0");
            trackFocus = new TrackBar { Height = 42, Minimum = 0, Maximum = 100, TickStyle = TickStyle.None };
            trackFocus.Scroll += (s, e) =>
            {
                if (isUpdatingUi || selectedCamera == null) return;
                WebcamController.SetCameraControl(selectedCamera.MonikerString, CameraControlProperty.Focus, trackFocus.Value, CameraControlFlags.Manual);
                lblFocusVal.Text = FormatSliderValue(trackFocus.Value, trackFocus);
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

            // Never fight the user's drag, and never resize a maximized/minimized window.
            if (isAutoSizing && !isUserResizing && this.WindowState == FormWindowState.Normal)
            {
                int neededHeight = lastY + statusStrip.Height + 14;
                if (this.ClientSize.Height != neededHeight)
                {
                    // Re-enters LayoutAllControls via Resize; harmless because the height then matches.
                    this.ClientSize = new Size(this.ClientSize.Width, neededHeight);
                }
            }
        }

        private void LayoutPanTiltCard(int cardWidth)
        {
            lblPtzHeader.Location = new Point(12, 10);
            btnCenterPanTilt.Location = new Point(cardWidth - btnCenterPanTilt.Width - 12, 8);

            // Pan Row
            lblPanTitle.Location = new Point(12, lblPtzHeader.Bottom + 10);
            lblPanVal.Location = new Point(cardWidth - lblPanVal.Width - 14, lblPanTitle.Top);
            trackPan.Location = new Point(8, lblPanTitle.Bottom + 4);
            trackPan.Width = cardWidth - 16;

            // Tilt Row
            lblTiltTitle.Location = new Point(12, trackPan.Bottom + 6);
            lblTiltVal.Location = new Point(cardWidth - lblTiltVal.Width - 14, lblTiltTitle.Top);
            trackTilt.Location = new Point(8, lblTiltTitle.Bottom + 4);
            trackTilt.Width = cardWidth - 16;

            pnlPanTilt.Height = trackTilt.Bottom + 12;
        }

        private void LayoutExpFocusCard(int cardWidth)
        {
            // Exposure Row
            lblExpHeader.Location = new Point(12, 10);
            chkAutoExposure.Location = new Point(cardWidth - chkAutoExposure.PreferredSize.Width - 14, 10);
            lblExposureVal.Location = new Point(chkAutoExposure.Left - lblExposureVal.Width - 12, 11);
            trackExposure.Location = new Point(8, lblExpHeader.Bottom + 4);
            trackExposure.Width = cardWidth - 16;

            // Focus Row
            lblFocusHeader.Location = new Point(12, trackExposure.Bottom + 8);
            chkAutoFocus.Location = new Point(cardWidth - chkAutoFocus.PreferredSize.Width - 14, lblFocusHeader.Top);
            lblFocusVal.Location = new Point(chkAutoFocus.Left - lblFocusVal.Width - 12, lblFocusHeader.Top + 1);
            trackFocus.Location = new Point(8, lblFocusHeader.Bottom + 4);
            trackFocus.Width = cardWidth - 16;

            pnlExpFocus.Height = trackFocus.Bottom + 12;
        }

        private void ToggleMoreControls()
        {
            isExpanded = !isExpanded;
            UpdateToggleMoreText();

            isAutoSizing = true;
            LayoutAllControls();
            SaveSettings();
        }

        private void UpdateToggleMoreText()
        {
            btnToggleMore.Text = isExpanded ? "▲  Fewer Controls" : "▼  More Controls (Pan, Tilt, Focus, Exposure)";
        }

        private Label CreateValueLabel(string text)
        {
            // Fixed width + right alignment so changing text never overflows the card edge.
            return new Label
            {
                Text = text,
                AutoSize = false,
                Width = VALUE_LABEL_WIDTH,
                Height = 18,
                TextAlign = ContentAlignment.TopRight,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(108, 117, 125)
            };
        }

        private static string FormatSliderValue(int value, TrackBar track)
        {
            return string.Format("{0} ({1} to {2})", value, track.Minimum, track.Maximum);
        }

        private CameraPropertyInfo GetSupportedProperty(string name)
        {
            if (selectedCamera == null) return null;
            CameraPropertyInfo info;
            if (selectedCamera.Properties.TryGetValue(name, out info) && info.IsSupported) return info;
            return null;
        }

        // Sets a slider's range from the camera's reported range (optionally clamped), or disables it if unsupported.
        private void ConfigureSlider(TrackBar track, Label valueLabel, CameraPropertyInfo info, int clampMin, int clampMax)
        {
            if (info == null)
            {
                track.Enabled = false;
                valueLabel.Text = "Not supported";
                return;
            }

            int min = Math.Max(info.Min, clampMin);
            int max = Math.Min(info.Max, clampMax);
            if (min >= max)
            {
                min = info.Min;
                max = info.Max;
            }

            track.SetRange(min, max);
            track.Enabled = true;
            valueLabel.Text = FormatSliderValue(info.CurrentValue, track);
        }

        private static void SetTrackValueIfInRange(TrackBar track, int value)
        {
            if (value >= track.Minimum && value <= track.Maximum) track.Value = value;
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

            // Each control is enabled independently based on what the camera actually supports,
            // so e.g. a tilt-only camera still gets Privacy Mode and Pan/Tilt controls.
            CameraPropertyInfo zoom = GetSupportedProperty("Zoom");
            CameraPropertyInfo pan = GetSupportedProperty("Pan");
            CameraPropertyInfo tilt = GetSupportedProperty("Tilt");
            CameraPropertyInfo exposure = GetSupportedProperty("Exposure");
            CameraPropertyInfo focus = GetSupportedProperty("Focus");

            isUpdatingUi = true;

            // Zoom
            btnResetZero.Enabled = zoom != null;
            trackZoom.Enabled = zoom != null;
            panelZoomPresets.Enabled = zoom != null;
            if (zoom != null)
            {
                trackZoom.SetRange(zoom.Min, zoom.Max);
                lblCurrentZoom.Text = string.Format("Current Zoom: {0}", zoom.CurrentValue);
                lblZoomRange.Text = string.Format("({0} - {1})", zoom.Min, zoom.Max);
            }
            else
            {
                lblCurrentZoom.Text = selectedCamera == null ? "Current Zoom: --" : "No zoom control";
                lblZoomRange.Text = "";
            }

            // Privacy Mode needs motorized tilt
            btnPrivacy.Enabled = tilt != null;
            trayPrivacyItem.Enabled = tilt != null;
            if (tilt == null && isPrivacyModeActive)
            {
                isPrivacyModeActive = false;
                UpdatePrivacyButtonUi(false);
            }

            // Expandable controls
            ConfigureSlider(trackPan, lblPanVal, pan, int.MinValue, int.MaxValue);
            ConfigureSlider(trackTilt, lblTiltVal, tilt, -TILT_SAFE_LIMIT, TILT_SAFE_LIMIT);
            btnCenterPanTilt.Enabled = pan != null || tilt != null;

            ConfigureSlider(trackExposure, lblExposureVal, exposure, int.MinValue, int.MaxValue);
            chkAutoExposure.Enabled = exposure != null && exposure.CanAuto;
            if (exposure == null) chkAutoExposure.Checked = false;

            ConfigureSlider(trackFocus, lblFocusVal, focus, int.MinValue, int.MaxValue);
            chkAutoFocus.Enabled = focus != null && focus.CanAuto;
            if (focus == null) chkAutoFocus.Checked = false;

            isUpdatingUi = false;

            LayoutAllControls();

            if (selectedCamera == null)
            {
                statusLabel.Text = "No camera selected.";
                return;
            }

            RefreshHardwareValues();

            if (zoom == null && pan == null && tilt == null && exposure == null && focus == null)
            {
                statusLabel.Text = "Selected camera exposes no hardware controls (virtual camera?).";
            }
            else if (zoom == null)
            {
                statusLabel.Text = "Selected camera does not expose IAMCameraControl Zoom.";
            }
            else
            {
                statusLabel.Text = "Ready. Camera: " + selectedCamera.Name;
            }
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
                trayPrivacyItem.Text = "👀 Resume View (Tilt Up)";
            }
            else
            {
                btnPrivacy.Text = "🙈  Privacy Mode (Point Down)";
                btnPrivacy.BackColor = Color.FromArgb(73, 80, 87); // Sleek dark slate
                trayPrivacyItem.Text = "🙈 Privacy Mode (Point Down)";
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
            if (selectedCamera == null) return;

            isUpdatingUi = true;
            try
            {
                int val;
                CameraControlFlags flags;

                // Zoom
                if (ReadSupportedControl("Zoom", CameraControlProperty.Zoom, out val, out flags))
                {
                    lblCurrentZoom.Text = string.Format("Current Zoom: {0}", val);
                    SetTrackValueIfInRange(trackZoom, val);
                }

                // Pan & Tilt
                if (ReadSupportedControl("Pan", CameraControlProperty.Pan, out val, out flags))
                {
                    lblPanVal.Text = FormatSliderValue(val, trackPan);
                    SetTrackValueIfInRange(trackPan, val);
                }
                if (ReadSupportedControl("Tilt", CameraControlProperty.Tilt, out val, out flags))
                {
                    lblTiltVal.Text = FormatSliderValue(val, trackTilt);
                    SetTrackValueIfInRange(trackTilt, val);

                    // Sync privacy mode button with hardware tilt angle (-70 or lower is pointing down)
                    bool isDown = val <= -70;
                    if (isDown != isPrivacyModeActive)
                    {
                        isPrivacyModeActive = isDown;
                        UpdatePrivacyButtonUi(isDown);
                    }
                }

                // Exposure
                if (ReadSupportedControl("Exposure", CameraControlProperty.Exposure, out val, out flags))
                {
                    lblExposureVal.Text = FormatSliderValue(val, trackExposure);
                    SetTrackValueIfInRange(trackExposure, val);
                    chkAutoExposure.Checked = (flags & CameraControlFlags.Auto) != 0;
                    trackExposure.Enabled = !chkAutoExposure.Checked;
                }

                // Focus
                if (ReadSupportedControl("Focus", CameraControlProperty.Focus, out val, out flags))
                {
                    lblFocusVal.Text = FormatSliderValue(val, trackFocus);
                    SetTrackValueIfInRange(trackFocus, val);
                    chkAutoFocus.Checked = (flags & CameraControlFlags.Auto) != 0;
                    trackFocus.Enabled = !chkAutoFocus.Checked;
                }
            }
            finally
            {
                isUpdatingUi = false;
            }
        }

        // Only queries the hardware for properties the camera reported as supported (avoids pointless COM binds).
        private bool ReadSupportedControl(string name, CameraControlProperty prop, out int value, out CameraControlFlags flags)
        {
            value = 0;
            flags = CameraControlFlags.None;
            if (GetSupportedProperty(name) == null) return false;
            return WebcamController.GetCameraControl(selectedCamera.MonikerString, prop, out value, out flags);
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
            if (this.WindowState == FormWindowState.Minimized)
            {
                if (chkMinimizeToTray.Checked)
                {
                    this.Hide();
                    trayIcon.ShowBalloonTip(1500, "Webcam Zoom Manager", "Running in tray. Right-click to Reset Zoom anytime.", ToolTipIcon.Info);
                }
                return;
            }

            // Fires for user drags, maximize/restore and our own auto-size; just re-flow the controls.
            // Whether the user took over sizing is decided in ResizeEnd.
            LayoutAllControls();
        }

        private void MainForm_ResizeBegin(object sender, EventArgs e)
        {
            // ResizeBegin also fires when the window is merely moved; ResizeEnd compares sizes to tell them apart.
            isUserResizing = true;
            sizeAtResizeBegin = this.Size;
        }

        private void MainForm_ResizeEnd(object sender, EventArgs e)
        {
            isUserResizing = false;
            if (this.Size != sizeAtResizeBegin)
            {
                // User dragged an edge: stop auto-sizing and remember their size.
                isAutoSizing = false;
                SaveSettings();
            }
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
            SaveSettings();

            if (chkMinimizeToTray.Checked && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                return;
            }

            autoRefreshTimer.Stop();
            trayIcon.Visible = false;
            trayIcon.Dispose();
        }

        private void SaveSettings()
        {
            // During startup, applying loaded settings fires CheckedChanged etc. before a camera is selected;
            // saving then would wipe the stored camera.
            if (appSettings == null || isInitializing) return;

            if (selectedCamera != null) appSettings.Camera = selectedCamera.Name;
            appSettings.TopMost = chkAlwaysOnTop.Checked;
            appSettings.MinimizeToTray = chkMinimizeToTray.Checked;

            // Save the normal (non-maximized/minimized) size; height 0 means "auto-size to content".
            Size normalSize = this.WindowState == FormWindowState.Normal ? this.Size : this.RestoreBounds.Size;
            appSettings.Width = normalSize.Width;
            appSettings.Height = isAutoSizing ? 0 : normalSize.Height;
            appSettings.Expanded = isExpanded;
            appSettings.Save();
        }
    }
}
