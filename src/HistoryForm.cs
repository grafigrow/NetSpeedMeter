using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace NetSpeedMeter
{
    public class HistoryForm : Form
    {
        private DataGridView grid;
        private Label lblTotalCombined;
        private Label lblTotalDownload;
        private Label lblTotalUpload;
        private Label lblDaysCount;
        private NetworkMonitor monitor;

        public HistoryForm(NetworkMonitor netMonitor)
        {
            monitor = netMonitor;
            InitializeComponent();
            LoadData();
        }

        private int S(float basePx, float scale)
        {
            return (int)Math.Round(basePx * scale);
        }

        private void InitializeComponent()
        {
            IntPtr unused = Handle;
            float scale = Math.Max(1.0f, NativeMethods.GetWindowDpiScale(Handle));

            Text = "NetSpeedMeter - Daily Usage History & Reports";
            Font = new Font("Segoe UI", 9f);
            Size = new Size(S(840, scale), S(540, scale));
            MinimumSize = new Size(S(720, scale), S(440, scale));
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(20, 20, 24);
            ForeColor = Color.FromArgb(235, 235, 240);
            Icon = SpeedWidgetForm.LoadAppIcon();

            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Top;
            topPanel.Height = S(104, scale);
            topPanel.BackColor = Color.FromArgb(26, 26, 32);
            Controls.Add(topPanel);

            Label lblTitle = new Label();
            lblTitle.Text = "Daily Network Data Usage History";
            lblTitle.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(S(18, scale), S(14, scale));
            topPanel.Controls.Add(lblTitle);

            FlowLayoutPanel badgeFlow = new FlowLayoutPanel();
            badgeFlow.Location = new Point(S(18, scale), S(50, scale));
            badgeFlow.Size = new Size(S(800, scale), S(42, scale));
            badgeFlow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            badgeFlow.BackColor = Color.Transparent;
            badgeFlow.WrapContents = false;
            topPanel.Controls.Add(badgeFlow);

            lblTotalCombined = CreateStatBadge(badgeFlow, "Combined: 0 B", Color.FromArgb(52, 211, 153), scale);
            lblTotalDownload = CreateStatBadge(badgeFlow, "Download: 0 B", Color.FromArgb(0, 229, 255), scale);
            lblTotalUpload = CreateStatBadge(badgeFlow, "Upload: 0 B", Color.FromArgb(255, 145, 0), scale);
            lblDaysCount = CreateStatBadge(badgeFlow, "Days: 0", Color.FromArgb(168, 85, 247), scale);

            Panel bottomPanel = new Panel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = S(56, scale);
            bottomPanel.BackColor = Color.FromArgb(26, 26, 32);
            Controls.Add(bottomPanel);

            Button btnExport = new Button();
            btnExport.Text = "Export to CSV...";
            btnExport.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnExport.BackColor = Color.FromArgb(40, 75, 160);
            btnExport.ForeColor = Color.White;
            btnExport.FlatStyle = FlatStyle.Flat;
            btnExport.Size = new Size(S(150, scale), S(34, scale));
            btnExport.Location = new Point(S(18, scale), S(11, scale));
            btnExport.Cursor = Cursors.Hand;
            btnExport.FlatAppearance.BorderSize = 0;
            btnExport.Click += (s, e) => ExportToCsv();
            bottomPanel.Controls.Add(btnExport);

            Button btnRefresh = new Button();
            btnRefresh.Text = "Refresh";
            btnRefresh.Font = new Font("Segoe UI", 9.5f);
            btnRefresh.BackColor = Color.FromArgb(42, 42, 52);
            btnRefresh.ForeColor = Color.White;
            btnRefresh.FlatStyle = FlatStyle.Flat;
            btnRefresh.Size = new Size(S(100, scale), S(34, scale));
            btnRefresh.Location = new Point(S(180, scale), S(11, scale));
            btnRefresh.Cursor = Cursors.Hand;
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += (s, e) => LoadData();
            bottomPanel.Controls.Add(btnRefresh);

            Button btnClear = new Button();
            btnClear.Text = "Clear History";
            btnClear.Font = new Font("Segoe UI", 9.5f);
            btnClear.BackColor = Color.FromArgb(50, 35, 40);
            btnClear.ForeColor = Color.FromArgb(248, 113, 113);
            btnClear.FlatStyle = FlatStyle.Flat;
            btnClear.Size = new Size(S(120, scale), S(34, scale));
            btnClear.Location = new Point(S(292, scale), S(11, scale));
            btnClear.Cursor = Cursors.Hand;
            btnClear.FlatAppearance.BorderSize = 0;
            btnClear.Click += (s, e) => ClearHistory();
            bottomPanel.Controls.Add(btnClear);

            Button btnClose = new Button();
            btnClose.Text = "Close";
            btnClose.Font = new Font("Segoe UI", 9.5f);
            btnClose.BackColor = Color.FromArgb(42, 42, 52);
            btnClose.ForeColor = Color.White;
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.Size = new Size(S(90, scale), S(34, scale));
            btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClose.Location = new Point(bottomPanel.Width - S(108, scale), S(11, scale));
            btnClose.Cursor = Cursors.Hand;
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => Close();
            bottomPanel.Controls.Add(btnClose);

            grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.FromArgb(20, 20, 24);
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(40, 40, 50);
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = S(36, scale);
            grid.RowTemplate.Height = S(32, scale);

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(32, 32, 40);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(200, 200, 220);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            grid.DefaultCellStyle.BackColor = Color.FromArgb(24, 24, 28);
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(220, 220, 230);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(45, 60, 95);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;

            grid.Columns.Add("Date", "Date");
            grid.Columns.Add("Downloaded", "Downloaded");
            grid.Columns.Add("Uploaded", "Uploaded");
            grid.Columns.Add("Total", "Total Bandwidth");
            grid.Columns.Add("PeakDown", "Peak Download");
            grid.Columns.Add("PeakUp", "Peak Upload");

            Controls.Add(grid);
            grid.BringToFront();
        }

        private Label CreateStatBadge(FlowLayoutPanel parent, string text, Color color, float scale)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lbl.ForeColor = color;
            lbl.BackColor = Color.FromArgb(32, 32, 42);
            lbl.AutoSize = true;
            lbl.Padding = new Padding(S(10, scale), S(5, scale), S(10, scale), S(5, scale));
            lbl.Margin = new Padding(0, 0, S(12, scale), 0);
            parent.Controls.Add(lbl);
            return lbl;
        }

        public void LoadData()
        {
            grid.Rows.Clear();
            DailyRecord liveToday = (monitor != null) ? monitor.CurrentDayRecord : null;
            List<DailyRecord> history = DataManager.GetMergedHistory(liveToday);
            string todayStr = DateTime.Now.ToString("yyyy-MM-dd");

            long sumDown = 0;
            long sumUp = 0;

            foreach (DailyRecord rec in history)
            {
                sumDown += rec.DownloadBytes;
                sumUp += rec.UploadBytes;

                string displayDate = rec.DateString;
                DateTime dt;
                if (DateTime.TryParse(rec.DateString, out dt))
                {
                    if (rec.DateString == todayStr)
                    {
                        displayDate = dt.ToString("yyyy-MM-dd") + " (Today)";
                    }
                    else
                    {
                        displayDate = dt.ToString("yyyy-MM-dd (ddd)");
                    }
                }

                grid.Rows.Add(
                    displayDate,
                    UnitFormatter.FormatBytes(rec.DownloadBytes),
                    UnitFormatter.FormatBytes(rec.UploadBytes),
                    UnitFormatter.FormatBytes(rec.TotalBytes),
                    UnitFormatter.FormatSpeed(rec.PeakDownloadSpeed),
                    UnitFormatter.FormatSpeed(rec.PeakUploadSpeed)
                );
            }

            lblTotalDownload.Text = "Download: " + UnitFormatter.FormatBytes(sumDown);
            lblTotalUpload.Text = "Upload: " + UnitFormatter.FormatBytes(sumUp);
            lblTotalCombined.Text = "Combined: " + UnitFormatter.FormatBytes(sumDown + sumUp);
            lblDaysCount.Text = "Days: " + history.Count;
        }

        private void ExportToCsv()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*";
                sfd.FileName = string.Format("NetSpeedMeter_Report_{0:yyyyMMdd}.csv", DateTime.Now);
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        DailyRecord liveToday = (monitor != null) ? monitor.CurrentDayRecord : null;
                        List<DailyRecord> history = DataManager.GetMergedHistory(liveToday);

                        using (StreamWriter sw = new StreamWriter(sfd.FileName, false, Encoding.UTF8))
                        {
                            sw.WriteLine("Date,Downloaded_Bytes,Downloaded_Human,Uploaded_Bytes,Uploaded_Human,Total_Bytes,Total_Human,Peak_Download,Peak_Upload");
                            foreach (DailyRecord rec in history)
                            {
                                sw.WriteLine(string.Format("\"{0}\",{1},\"{2}\",{3},\"{4}\",{5},\"{6}\",\"{7}\",\"{8}\"",
                                    rec.DateString,
                                    rec.DownloadBytes,
                                    UnitFormatter.FormatBytes(rec.DownloadBytes),
                                    rec.UploadBytes,
                                    UnitFormatter.FormatBytes(rec.UploadBytes),
                                    rec.TotalBytes,
                                    UnitFormatter.FormatBytes(rec.TotalBytes),
                                    UnitFormatter.FormatSpeed(rec.PeakDownloadSpeed),
                                    UnitFormatter.FormatSpeed(rec.PeakUploadSpeed)));
                            }
                        }
                        MessageBox.Show("Daily network usage report exported successfully to:\n" + sfd.FileName,
                            "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error exporting CSV: " + ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ClearHistory()
        {
            DialogResult dr = MessageBox.Show(
                "Are you sure you want to clear all recorded history?\nToday's ongoing session will not be lost.",
                "Confirm Clear History",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (dr == DialogResult.Yes)
            {
                DataManager.SaveHistory(new List<DailyRecord>());
                LoadData();
            }
        }
    }
}
