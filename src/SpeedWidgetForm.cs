using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetSpeedMeter
{
    public class SpeedWidgetForm : Form
    {
        private const string GitHubUrl = "https://github.com/grafigrow/NetSpeedMeter";

        private NetworkMonitor monitor;
        private AppSettings settings;
        private NotifyIcon notifyIcon;
        private ContextMenuStrip contextMenu;
        private ToolTip toolTip;

        private double currentDownSpeed;
        private double currentUpSpeed;
        private DailyRecord currentRecord;

        private Point dragStartCursor;
        private Point dragStartLocation;
        private bool isDragging;

        private HistoryForm historyFormInstance;
        private MidnightReportForm activeMidnightPopup;
        private uint taskbarCreatedMessage;
        private Timer fullscreenCheckTimer;
        private bool isHiddenByFullscreen;

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOPMOST | NativeMethods.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public SpeedWidgetForm(NetworkMonitor netMonitor, AppSettings appSettings)
        {
            monitor = netMonitor;
            settings = appSettings;

            InitializeWidget();
            SetupTrayIcon();

            monitor.StatsUpdated += OnStatsUpdated;
            monitor.MidnightRollover += OnMidnightRollover;

            taskbarCreatedMessage = NativeMethods.RegisterWindowMessage("TaskbarCreated");

            fullscreenCheckTimer = new Timer();
            fullscreenCheckTimer.Interval = 1000;
            fullscreenCheckTimer.Tick += (s, e) => CheckFullscreen();
            fullscreenCheckTimer.Start();

            try
            {
                SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
                SystemEvents.SessionSwitch += OnSessionSwitch;
                SystemEvents.PowerModeChanged += OnPowerModeChanged;
            }
            catch { }
        }

        public static Icon LoadAppIcon()
        {
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (File.Exists(iconPath))
                {
                    return new Icon(iconPath);
                }
            }
            catch { }

            try
            {
                Icon embedded = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (embedded != null) return embedded;
            }
            catch { }

            return SystemIcons.Application;
        }

        private float GetDpiScale()
        {
            IntPtr hwnd = IsHandleCreated ? Handle : IntPtr.Zero;
            return Math.Max(1.0f, NativeMethods.GetWindowDpiScale(hwnd));
        }

        private int S(float basePx, float scale)
        {
            return (int)Math.Round(basePx * scale);
        }

        private void InitializeWidget()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(24, 24, 28);
            Opacity = settings.WidgetOpacity >= 0.25 ? settings.WidgetOpacity : 0.95;
            DoubleBuffered = true;

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            // Force handle creation so DPI scale reflects actual monitor
            IntPtr unused = Handle;
            UpdateDimensions();

            if (settings.WidgetX >= 0 && settings.WidgetY >= 0)
            {
                Location = new Point(settings.WidgetX, settings.WidgetY);
            }
            else
            {
                ResetTaskbarPosition();
            }

            EnsureVisibleOnScreen();

            toolTip = new ToolTip();
            toolTip.AutoPopDelay = 5000;
            toolTip.InitialDelay = 500;
            toolTip.ReshowDelay = 200;
            toolTip.BackColor = Color.FromArgb(28, 28, 34);
            toolTip.ForeColor = Color.White;
            toolTip.SetToolTip(this, "NetSpeedMeter (Taskbar Speed Monitor)\n• Drag: Move anywhere or snap to taskbar\n• Right-Click: Options & Settings\n• Double-Click: Daily Usage Report");

            MouseDown += SpeedWidget_MouseDown;
            MouseMove += SpeedWidget_MouseMove;
            MouseUp += SpeedWidget_MouseUp;
            MouseEnter += (s, e) => EnsureTopmostZOrder();
            MouseDoubleClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) OpenDailyReport();
            };

            BuildContextMenu();
        }

        private void UpdateDimensions()
        {
            float scale = GetDpiScale();
            if (settings.IsHorizontalLayout)
            {
                Size = new Size(S(172, scale), S(28, scale));
            }
            else
            {
                Size = new Size(S(106, scale), S(40, scale));
            }

            Cursor = settings.IsLocked ? Cursors.Default : Cursors.SizeAll;
            Invalidate();
        }

        private void EnsureVisibleOnScreen()
        {
            Screen screen = Screen.FromPoint(Location);
            Rectangle bounds = screen.Bounds;

            int x = Math.Max(bounds.Left, Math.Min(Location.X, bounds.Right - Width));
            int y = Math.Max(bounds.Top, Math.Min(Location.Y, bounds.Bottom - Height));
            Location = new Point(x, y);
        }

        public void ResetTaskbarPosition()
        {
            float scale = GetDpiScale();
            NativeMethods.RECT tbRect;
            uint edge;
            if (NativeMethods.GetTaskbarPosition(out tbRect, out edge))
            {
                int x = tbRect.Right - Width - S(240, scale);
                int y = tbRect.Top + Math.Max(2, (tbRect.Height - Height) / 2);

                if (edge == NativeMethods.ABE_TOP)
                {
                    y = tbRect.Top + Math.Max(2, (tbRect.Height - Height) / 2);
                }
                else if (edge == NativeMethods.ABE_LEFT || edge == NativeMethods.ABE_RIGHT)
                {
                    x = tbRect.Left + Math.Max(2, (tbRect.Width - Width) / 2);
                    y = tbRect.Bottom - Height - S(120, scale);
                }

                Location = new Point(x, y);
            }
            else
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(wa.Right - Width - S(140, scale), wa.Bottom - Height - S(6, scale));
            }

            EnsureVisibleOnScreen();
            SaveWidgetPosition();
            EnsureTopmostZOrder();
            Invalidate();
        }

        private void SaveWidgetPosition()
        {
            settings.WidgetX = Location.X;
            settings.WidgetY = Location.Y;
            DataManager.SaveSettings(settings);
        }

        public void EnsureTopmostZOrder()
        {
            if (!IsHandleCreated || IsDisposed) return;
            if (settings.IsWidgetVisible && !isHiddenByFullscreen)
            {
                if (!NativeMethods.IsWindowVisible(Handle))
                {
                    NativeMethods.ShowWindow(Handle, 4); // SW_SHOWNOACTIVATE
                }
                NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
            }
        }

        private void CheckFullscreen()
        {
            if (settings.AutoHideInFullscreen && settings.IsWidgetVisible)
            {
                bool isFs = NativeMethods.IsForegroundWindowFullscreen();
                if (isFs && !isHiddenByFullscreen)
                {
                    isHiddenByFullscreen = true;
                    NativeMethods.ShowWindow(Handle, 0); // SW_HIDE
                    return;
                }
                else if (!isFs && isHiddenByFullscreen)
                {
                    isHiddenByFullscreen = false;
                    NativeMethods.ShowWindow(Handle, 4); // SW_SHOWNOACTIVATE
                }
            }
            else if (isHiddenByFullscreen)
            {
                isHiddenByFullscreen = false;
                NativeMethods.ShowWindow(Handle, 4); // SW_SHOWNOACTIVATE
            }

            EnsureTopmostZOrder();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible && settings.IsWidgetVisible && !isHiddenByFullscreen)
            {
                BeginInvoke(new Action(() =>
                {
                    if (settings.IsWidgetVisible && !isHiddenByFullscreen)
                    {
                        Show();
                        EnsureTopmostZOrder();
                    }
                }));
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_SHOWWINDOW = 0x0018;
            const int WM_SYSCOMMAND = 0x0112;
            const int SC_MINIMIZE = 0xF020;

            if (m.Msg == (int)taskbarCreatedMessage && taskbarCreatedMessage != 0)
            {
                SetupTrayIcon();
                ResetTaskbarPosition();
                EnsureTopmostZOrder();
            }
            else if (m.Msg == NativeMethods.WM_DPICHANGED)
            {
                BeginInvoke(new Action(() =>
                {
                    UpdateDimensions();
                    EnsureVisibleOnScreen();
                    EnsureTopmostZOrder();
                }));
            }
            else if (m.Msg == WM_SHOWWINDOW)
            {
                if (m.WParam == IntPtr.Zero && settings.IsWidgetVisible && !isHiddenByFullscreen)
                {
                    m.Result = IntPtr.Zero;
                    BeginInvoke(new Action(() => EnsureTopmostZOrder()));
                    return;
                }
            }
            else if (m.Msg == WM_SYSCOMMAND && (m.WParam.ToInt32() & 0xFFF0) == SC_MINIMIZE)
            {
                m.Result = IntPtr.Zero;
                return;
            }

            base.WndProc(ref m);
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            BeginInvoke(new Action(() =>
            {
                UpdateDimensions();
                EnsureVisibleOnScreen();
                EnsureTopmostZOrder();
            }));
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                BeginInvoke(new Action(() =>
                {
                    monitor.ResetBaseline();
                    EnsureTopmostZOrder();
                }));
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                BeginInvoke(new Action(() =>
                {
                    monitor.ResetBaseline();
                    EnsureVisibleOnScreen();
                    EnsureTopmostZOrder();
                }));
            }
        }

        private void SetupTrayIcon()
        {
            if (notifyIcon == null)
            {
                notifyIcon = new NotifyIcon();
                notifyIcon.MouseClick += (s, e) =>
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        ToggleVisibility();
                    }
                };
                notifyIcon.MouseDoubleClick += (s, e) =>
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        OpenDailyReport();
                    }
                };
            }

            notifyIcon.Icon = LoadAppIcon();
            notifyIcon.Text = "NetSpeedMeter - Real-Time Speed & Usage";
            notifyIcon.Visible = true;
            notifyIcon.ContextMenuStrip = contextMenu;
        }

        public void ToggleVisibility()
        {
            SetWidgetVisible(!settings.IsWidgetVisible);
        }

        public void SetWidgetVisible(bool visible)
        {
            settings.IsWidgetVisible = visible;
            DataManager.SaveSettings(settings);

            if (visible)
            {
                Show();
                EnsureTopmostZOrder();
                BringToFront();
            }
            else
            {
                Hide();
            }

            BuildContextMenu();
        }

        private void BuildContextMenu()
        {
            if (contextMenu != null)
            {
                contextMenu.Dispose();
            }

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = new Font("Segoe UI", 9.25f);
            menu.BackColor = Color.FromArgb(32, 32, 38);
            menu.ForeColor = Color.FromArgb(235, 235, 245);
            menu.ShowImageMargin = false;

            ToolStripMenuItem itemToggle = new ToolStripMenuItem(
                settings.IsWidgetVisible ? "Turn OFF Speed Meter (Hide)" : "Turn ON Speed Meter (Show)");
            itemToggle.Click += (s, e) => ToggleVisibility();
            menu.Items.Add(itemToggle);

            ToolStripMenuItem itemPause = new ToolStripMenuItem(
                monitor.IsPaused ? "Resume Monitoring" : "Pause Monitoring");
            itemPause.Click += (s, e) =>
            {
                monitor.IsPaused = !monitor.IsPaused;
                settings.IsPaused = monitor.IsPaused;
                DataManager.SaveSettings(settings);
                BuildContextMenu();
            };
            menu.Items.Add(itemPause);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemLayout = new ToolStripMenuItem("Layout Style");
            ToolStripMenuItem subStacked = new ToolStripMenuItem("Two-Line Stacked (Compact)", null, (s, e) =>
            {
                settings.IsHorizontalLayout = false;
                DataManager.SaveSettings(settings);
                UpdateDimensions();
                EnsureVisibleOnScreen();
                BuildContextMenu();
            });
            subStacked.Checked = !settings.IsHorizontalLayout;

            ToolStripMenuItem subHoriz = new ToolStripMenuItem("Single-Line Horizontal", null, (s, e) =>
            {
                settings.IsHorizontalLayout = true;
                DataManager.SaveSettings(settings);
                UpdateDimensions();
                EnsureVisibleOnScreen();
                BuildContextMenu();
            });
            subHoriz.Checked = settings.IsHorizontalLayout;

            itemLayout.DropDownItems.Add(subStacked);
            itemLayout.DropDownItems.Add(subHoriz);
            menu.Items.Add(itemLayout);

            ToolStripMenuItem itemSnap = new ToolStripMenuItem("Snap to Taskbar", null, (s, e) => ResetTaskbarPosition());
            menu.Items.Add(itemSnap);

            ToolStripMenuItem itemLock = new ToolStripMenuItem(settings.IsLocked ? "Unlock Widget Position" : "Lock Widget Position");
            itemLock.Click += (s, e) =>
            {
                settings.IsLocked = !settings.IsLocked;
                DataManager.SaveSettings(settings);
                UpdateDimensions();
                BuildContextMenu();
            };
            menu.Items.Add(itemLock);

            ToolStripMenuItem itemOpacity = new ToolStripMenuItem("Opacity");
            double[] opacities = new double[] { 1.0, 0.95, 0.85, 0.70, 0.50 };
            foreach (double op in opacities)
            {
                string label = string.Format("{0}%", (int)(op * 100));
                ToolStripMenuItem opItem = new ToolStripMenuItem(label, null, (s, e) =>
                {
                    settings.WidgetOpacity = op;
                    Opacity = op;
                    DataManager.SaveSettings(settings);
                    BuildContextMenu();
                });
                opItem.Checked = Math.Abs(settings.WidgetOpacity - op) < 0.02;
                itemOpacity.DropDownItems.Add(opItem);
            }
            menu.Items.Add(itemOpacity);

            ToolStripMenuItem itemAdapters = new ToolStripMenuItem("Network Adapter");
            ToolStripMenuItem autoAdapter = new ToolStripMenuItem("Auto-Detect Active (Recommended)", null, (s, e) =>
            {
                monitor.SelectedAdapterId = "";
                settings.SelectedAdapterId = "";
                monitor.ResetBaseline();
                DataManager.SaveSettings(settings);
                BuildContextMenu();
            });
            autoAdapter.Checked = string.IsNullOrEmpty(settings.SelectedAdapterId);
            itemAdapters.DropDownItems.Add(autoAdapter);
            itemAdapters.DropDownItems.Add(new ToolStripSeparator());

            List<KeyValuePair<string, string>> availableAdapters = NetworkMonitor.GetAvailableAdapters();
            foreach (var kvp in availableAdapters)
            {
                string id = kvp.Key;
                string name = kvp.Value;
                ToolStripMenuItem adItem = new ToolStripMenuItem(name, null, (s, e) =>
                {
                    monitor.SelectedAdapterId = id;
                    settings.SelectedAdapterId = id;
                    monitor.ResetBaseline();
                    DataManager.SaveSettings(settings);
                    BuildContextMenu();
                });
                adItem.Checked = (settings.SelectedAdapterId == id);
                itemAdapters.DropDownItems.Add(adItem);
            }
            menu.Items.Add(itemAdapters);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemReport = new ToolStripMenuItem("Daily Usage Report & History...", null, (s, e) => OpenDailyReport());
            itemReport.Font = new Font(menu.Font, FontStyle.Bold);
            menu.Items.Add(itemReport);

            ToolStripMenuItem itemTestMidnight = new ToolStripMenuItem("Test Midnight Pop-up (12 AM Preview)", null, (s, e) =>
            {
                monitor.TriggerTestMidnight();
            });
            menu.Items.Add(itemTestMidnight);

            ToolStripMenuItem itemStartup = new ToolStripMenuItem("Start with Windows");
            itemStartup.Checked = settings.StartWithWindows;
            itemStartup.Click += (s, e) =>
            {
                settings.StartWithWindows = !settings.StartWithWindows;
                StartupHelper.SetStartup(settings.StartWithWindows, Application.ExecutablePath);
                DataManager.SaveSettings(settings);
                BuildContextMenu();
            };
            menu.Items.Add(itemStartup);

            ToolStripMenuItem itemFs = new ToolStripMenuItem("Auto-Hide during Fullscreen Games/Videos");
            itemFs.Checked = settings.AutoHideInFullscreen;
            itemFs.Click += (s, e) =>
            {
                settings.AutoHideInFullscreen = !settings.AutoHideInFullscreen;
                if (!settings.AutoHideInFullscreen && isHiddenByFullscreen)
                {
                    isHiddenByFullscreen = false;
                    NativeMethods.ShowWindow(Handle, 4);
                    EnsureTopmostZOrder();
                }
                DataManager.SaveSettings(settings);
                BuildContextMenu();
            };
            menu.Items.Add(itemFs);

            ToolStripMenuItem itemResetToday = new ToolStripMenuItem("Reset Today's Counters", null, (s, e) =>
            {
                if (MessageBox.Show("Reset download/upload counters for today?", "Reset Counters", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    monitor.ResetTodayCounters();
                }
            });
            menu.Items.Add(itemResetToday);

            ToolStripMenuItem itemFolder = new ToolStripMenuItem("Open Data Folder", null, (s, e) =>
            {
                try { Process.Start(DataManager.GetDataDirectory()); } catch { }
            });
            menu.Items.Add(itemFolder);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemAbout = new ToolStripMenuItem("About NetSpeedMeter...", null, (s, e) => ShowAboutDialog());
            menu.Items.Add(itemAbout);

            ToolStripMenuItem itemExit = new ToolStripMenuItem("Exit NetSpeedMeter", null, (s, e) =>
            {
                if (notifyIcon != null) notifyIcon.Visible = false;
                monitor.Stop();
                Application.Exit();
            });
            menu.Items.Add(itemExit);

            contextMenu = menu;
            ContextMenuStrip = menu;
            if (notifyIcon != null) notifyIcon.ContextMenuStrip = menu;
        }

        private void ShowAboutDialog()
        {
            string version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            DialogResult res = MessageBox.Show(
                string.Format(
                    "NetSpeedMeter v{0}\n" +
                    "Real-Time Windows 10/11 Taskbar Speed & Data Tracker\n\n" +
                    "• Zero-dependency native .NET Framework 4.x app\n" +
                    "• Per-Monitor High-DPI aware\n" +
                    "• Data folder: {1}\n\n" +
                    "Click OK to visit the GitHub repository & check for updates:\n{2}",
                    version, DataManager.GetDataDirectory(), GitHubUrl),
                "About NetSpeedMeter",
                MessageBoxButtons.OKCancel,
                MessageBoxIcon.Information);

            if (res == DialogResult.OK)
            {
                try { Process.Start(GitHubUrl); } catch { }
            }
        }

        private void SpeedWidget_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !settings.IsLocked)
            {
                isDragging = true;
                dragStartCursor = Cursor.Position;
                dragStartLocation = Location;
            }
        }

        private void SpeedWidget_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                float scale = GetDpiScale();
                Point currentCursor = Cursor.Position;
                int deltaX = currentCursor.X - dragStartCursor.X;
                int deltaY = currentCursor.Y - dragStartCursor.Y;

                int targetX = dragStartLocation.X + deltaX;
                int targetY = dragStartLocation.Y + deltaY;

                NativeMethods.RECT tbRect;
                uint edge;
                if (settings.SnapToTaskbar && NativeMethods.GetTaskbarPosition(out tbRect, out edge))
                {
                    if (Math.Abs(targetY - tbRect.Top) < S(25, scale))
                    {
                        targetY = tbRect.Top + Math.Max(2, (tbRect.Height - Height) / 2);
                    }
                }

                Location = new Point(targetX, targetY);
            }
        }

        private void SpeedWidget_MouseUp(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                isDragging = false;
                UpdateDimensions();
                EnsureVisibleOnScreen();
                SaveWidgetPosition();
                EnsureTopmostZOrder();
            }
        }

        private void OnStatsUpdated(double downSpeed, double upSpeed, DailyRecord dayRecord)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => OnStatsUpdated(downSpeed, upSpeed, dayRecord)));
                return;
            }

            currentDownSpeed = downSpeed;
            currentUpSpeed = upSpeed;
            currentRecord = dayRecord;

            if (notifyIcon != null)
            {
                string trayTip = string.Format("NetSpeedMeter\nDL: {0} | UL: {1}\nToday: {2}",
                    UnitFormatter.FormatSpeed(downSpeed),
                    UnitFormatter.FormatSpeed(upSpeed),
                    dayRecord != null ? UnitFormatter.FormatBytes(dayRecord.TotalBytes) : "0 B");

                if (trayTip.Length >= 128) trayTip = trayTip.Substring(0, 127);
                try { notifyIcon.Text = trayTip; } catch { }
            }

            EnsureTopmostZOrder();
            Invalidate();
        }

        private void OnMidnightRollover(DailyRecord completedRecord)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => OnMidnightRollover(completedRecord)));
                return;
            }

            if (settings.ShowMidnightPopup)
            {
                if (activeMidnightPopup != null && !activeMidnightPopup.IsDisposed)
                {
                    activeMidnightPopup.Close();
                }

                activeMidnightPopup = new MidnightReportForm(completedRecord, OpenDailyReport, settings.AutoClosePopupSeconds);
                activeMidnightPopup.Show();
            }
        }

        public void OpenDailyReport()
        {
            if (historyFormInstance == null || historyFormInstance.IsDisposed)
            {
                historyFormInstance = new HistoryForm(monitor);
            }
            historyFormInstance.Show();
            historyFormInstance.BringToFront();
            historyFormInstance.Activate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float scale = Math.Max(1.0f, g.DpiX / 96f);
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath path = CreateRoundedRectangle(rect, S(6, scale)))
            {
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(24, 24, 28)))
                {
                    g.FillPath(bgBrush, path);
                }
                using (Pen borderPen = new Pen(Color.FromArgb(50, 50, 60), Math.Max(1f, scale)))
                {
                    g.DrawPath(borderPen, path);
                }
            }

            Color downColor = Color.FromArgb(0, 229, 255); // Cyan
            Color upColor = Color.FromArgb(255, 145, 0);   // Amber

            string downStr = UnitFormatter.FormatSpeed(currentDownSpeed);
            string upStr = UnitFormatter.FormatSpeed(currentUpSpeed);

            if (settings.IsHorizontalLayout)
            {
                using (Font font = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                {
                    float arrowSz = 7.5f * scale;
                    float arrowY = (Height - arrowSz) / 2f;
                    float textY = (Height - font.GetHeight(g)) / 2f;

                    DrawArrow(g, 7f * scale, arrowY, arrowSz, arrowSz, false, downColor);
                    using (SolidBrush downBrush = new SolidBrush(downColor))
                    {
                        g.DrawString(downStr, font, downBrush, new PointF(18f * scale, textY));
                    }

                    float halfX = Width / 2f + 2f * scale;
                    DrawArrow(g, halfX, arrowY, arrowSz, arrowSz, true, upColor);
                    using (SolidBrush upBrush = new SolidBrush(upColor))
                    {
                        g.DrawString(upStr, font, upBrush, new PointF(halfX + 11f * scale, textY));
                    }
                }
            }
            else
            {
                using (Font font = new Font("Segoe UI", 8.25f, FontStyle.Bold))
                {
                    float arrowSz = 7f * scale;
                    float rowH = Height / 2f;
                    float textH = font.GetHeight(g);

                    float topTextY = (rowH - textH) / 2f + 1f * scale;
                    float topArrowY = (rowH - arrowSz) / 2f + 1f * scale;

                    float botTextY = rowH + (rowH - textH) / 2f - 1f * scale;
                    float botArrowY = rowH + (rowH - arrowSz) / 2f - 1f * scale;

                    DrawArrow(g, 7f * scale, topArrowY, arrowSz, arrowSz, false, downColor);
                    using (SolidBrush downBrush = new SolidBrush(downColor))
                    {
                        g.DrawString(downStr, font, downBrush, new PointF(18f * scale, topTextY));
                    }

                    DrawArrow(g, 7f * scale, botArrowY, arrowSz, arrowSz, true, upColor);
                    using (SolidBrush upBrush = new SolidBrush(upColor))
                    {
                        g.DrawString(upStr, font, upBrush, new PointF(18f * scale, botTextY));
                    }
                }
            }
        }

        private void DrawArrow(Graphics g, float x, float y, float w, float h, bool isUp, Color color)
        {
            using (SolidBrush brush = new SolidBrush(color))
            {
                PointF[] pts;
                if (isUp)
                {
                    pts = new PointF[]
                    {
                        new PointF(x + w / 2f, y),
                        new PointF(x + w, y + h),
                        new PointF(x, y + h)
                    };
                }
                else
                {
                    pts = new PointF[]
                    {
                        new PointF(x, y),
                        new PointF(x + w, y),
                        new PointF(x + w / 2f, y + h)
                    };
                }
                g.FillPolygon(brush, pts);
            }
        }

        private GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Max(2, radius * 2);
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                    SystemEvents.SessionSwitch -= OnSessionSwitch;
                    SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                }
                catch { }

                if (notifyIcon != null)
                {
                    notifyIcon.Visible = false;
                    notifyIcon.Dispose();
                    notifyIcon = null;
                }
                if (contextMenu != null)
                {
                    contextMenu.Dispose();
                    contextMenu = null;
                }
                if (toolTip != null)
                {
                    toolTip.Dispose();
                    toolTip = null;
                }
                if (fullscreenCheckTimer != null)
                {
                    fullscreenCheckTimer.Stop();
                    fullscreenCheckTimer.Dispose();
                    fullscreenCheckTimer = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
