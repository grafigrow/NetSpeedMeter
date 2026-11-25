using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NetSpeedMeter
{
    public class MidnightReportForm : Form
    {
        private DailyRecord record;
        private Action onOpenHistory;
        private Timer autoCloseTimer;
        private int secondsRemaining;
        private float uiScale = 1.0f;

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

        public MidnightReportForm(DailyRecord dailyRecord, Action openHistoryAction, int autoCloseSeconds = 0)
        {
            record = dailyRecord;
            onOpenHistory = openHistoryAction;
            secondsRemaining = autoCloseSeconds;

            InitializeComponent();
        }

        private int S(float basePx)
        {
            return (int)Math.Round(basePx * uiScale);
        }

        private void InitializeComponent()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(24, 24, 28);
            DoubleBuffered = true;

            IntPtr unused = Handle;
            uiScale = Math.Max(1.0f, NativeMethods.GetWindowDpiScale(Handle));

            Size = new Size(S(430), S(268));
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - S(16), wa.Bottom - Height - S(16));

            Button btnClose = new Button();
            btnClose.Text = "X";
            btnClose.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnClose.ForeColor = Color.FromArgb(160, 160, 175);
            btnClose.BackColor = Color.Transparent;
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.Size = new Size(S(28), S(28));
            btnClose.Location = new Point(Width - S(36), S(12));
            btnClose.Cursor = Cursors.Hand;
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 45, 55);
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);

            Button btnHistory = new Button();
            btnHistory.Text = "View Full History";
            btnHistory.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnHistory.ForeColor = Color.White;
            btnHistory.BackColor = Color.FromArgb(40, 75, 160);
            btnHistory.FlatStyle = FlatStyle.Flat;
            btnHistory.Size = new Size(S(165), S(36));
            btnHistory.Location = new Point(S(20), Height - S(50));
            btnHistory.Cursor = Cursors.Hand;
            btnHistory.FlatAppearance.BorderSize = 0;
            btnHistory.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 95, 195);
            btnHistory.Click += (s, e) =>
            {
                Close();
                if (onOpenHistory != null) onOpenHistory();
            };
            Controls.Add(btnHistory);

            Button btnDismiss = new Button();
            btnDismiss.Text = secondsRemaining > 0 ? string.Format("Dismiss ({0}s)", secondsRemaining) : "Dismiss";
            btnDismiss.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            btnDismiss.ForeColor = Color.FromArgb(200, 200, 210);
            btnDismiss.BackColor = Color.FromArgb(35, 35, 42);
            btnDismiss.FlatStyle = FlatStyle.Flat;
            btnDismiss.Size = new Size(S(115), S(36));
            btnDismiss.Location = new Point(Width - S(135), Height - S(50));
            btnDismiss.Cursor = Cursors.Hand;
            btnDismiss.FlatAppearance.BorderSize = 0;
            btnDismiss.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 50, 60);
            btnDismiss.Click += (s, e) => Close();
            Controls.Add(btnDismiss);

            if (secondsRemaining > 0)
            {
                autoCloseTimer = new Timer();
                autoCloseTimer.Interval = 1000;
                autoCloseTimer.Tick += (s, e) =>
                {
                    secondsRemaining--;
                    if (secondsRemaining <= 0)
                    {
                        autoCloseTimer.Stop();
                        Close();
                    }
                    else
                    {
                        btnDismiss.Text = string.Format("Dismiss ({0}s)", secondsRemaining);
                    }
                };
                autoCloseTimer.Start();
            }

            MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    NativeMethods.ReleaseCapture();
                    NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, NativeMethods.HT_CAPTION, 0);
                }
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Max(1.0f, g.DpiX / 96f);

            using (GraphicsPath path = CreateRoundedRectangle(new Rectangle(0, 0, Width - 1, Height - 1), (int)(10 * scale)))
            {
                using (Pen pen = new Pen(Color.FromArgb(60, 60, 75), 1.5f * scale))
                {
                    g.DrawPath(pen, path);
                }
            }

            using (Font titleFont = new Font("Segoe UI", 12f, FontStyle.Bold))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(240, 240, 245)))
            {
                g.DrawString("Daily Network Usage Summary", titleFont, brush, new PointF(20f * scale, 16f * scale));
            }

            string dateDesc = record != null && !string.IsNullOrEmpty(record.DateString)
                ? "Report for " + record.DateString
                : "Yesterday's Total Data Usage";
            using (Font subFont = new Font("Segoe UI", 9f, FontStyle.Regular))
            using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(145, 145, 165)))
            {
                g.DrawString(dateDesc, subFont, subBrush, new PointF(20f * scale, 42f * scale));
            }

            long downBytes = record != null ? record.DownloadBytes : 0;
            long upBytes = record != null ? record.UploadBytes : 0;
            long totalBytes = record != null ? record.TotalBytes : 0;
            double peakDown = record != null ? record.PeakDownloadSpeed : 0;
            double peakUp = record != null ? record.PeakUploadSpeed : 0;

            int cardY = (int)(72 * scale);
            int cardW = (int)(122 * scale);
            int cardH = (int)(122 * scale);
            int gap = (int)(12 * scale);
            int startX = (int)(20 * scale);

            DrawMetricCard(g, scale, new Rectangle(startX, cardY, cardW, cardH),
                "DOWNLOAD",
                UnitFormatter.FormatBytes(downBytes),
                Color.FromArgb(0, 229, 255),
                "Peak: " + UnitFormatter.FormatSpeed(peakDown));

            DrawMetricCard(g, scale, new Rectangle(startX + cardW + gap, cardY, cardW, cardH),
                "UPLOAD",
                UnitFormatter.FormatBytes(upBytes),
                Color.FromArgb(255, 145, 0),
                "Peak: " + UnitFormatter.FormatSpeed(peakUp));

            DrawMetricCard(g, scale, new Rectangle(startX + (cardW + gap) * 2, cardY, cardW, cardH),
                "TOTAL DATA",
                UnitFormatter.FormatBytes(totalBytes),
                Color.FromArgb(52, 211, 153),
                "Combined");
        }

        private void DrawMetricCard(Graphics g, float scale, Rectangle rect, string label, string value, Color valColor, string note)
        {
            using (GraphicsPath path = CreateRoundedRectangle(rect, (int)(8 * scale)))
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(32, 32, 38)))
                {
                    g.FillPath(bg, path);
                }
                using (Pen border = new Pen(Color.FromArgb(48, 48, 58), Math.Max(1f, scale)))
                {
                    g.DrawPath(border, path);
                }
            }

            using (Font lblFont = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (SolidBrush lblBrush = new SolidBrush(Color.FromArgb(140, 140, 160)))
            {
                g.DrawString(label, lblFont, lblBrush, new PointF(rect.X + 12f * scale, rect.Y + 12f * scale));
            }

            using (Font valFont = new Font("Segoe UI", 12.5f, FontStyle.Bold))
            using (SolidBrush valBrush = new SolidBrush(valColor))
            {
                g.DrawString(value, valFont, valBrush, new PointF(rect.X + 10f * scale, rect.Y + 38f * scale));
            }

            using (Font noteFont = new Font("Segoe UI", 8.25f, FontStyle.Regular))
            using (SolidBrush noteBrush = new SolidBrush(Color.FromArgb(130, 130, 150)))
            {
                g.DrawString(note, noteFont, noteBrush, new PointF(rect.X + 12f * scale, rect.Y + 86f * scale));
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
            if (disposing && autoCloseTimer != null)
            {
                autoCloseTimer.Stop();
                autoCloseTimer.Dispose();
                autoCloseTimer = null;
            }
            base.Dispose(disposing);
        }
    }
}
