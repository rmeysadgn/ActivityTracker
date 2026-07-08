using System;
using System.Drawing;
using System.Windows.Forms;
using ActivityTracker.DataAccess;
using ActivityTracker.Helpers;
using ActivityTracker.Services;
using ActivityTracker.Models;

namespace ActivityTracker
{
    public partial class Form1 : Form
    {
        private readonly int userId;
        private readonly ReportService reportService;
        private readonly ActivityRepository repository = new ActivityRepository();

        private Label lblUsername;
        private Label lblLastActivity;
        private Label lblLastActiveReport;
        private Label lblTotal;
        private Label lblActive;
        private Label lblPassive;
        private Label lblLocked;
        private DataGridView dgvLogs;
        private Button btnRefresh;
        private Button btnWeeklyReport;

        private Timer uiTimer;
        private Timer reportTimer;
        private NotifyIcon trayIcon;

        public Form1(int userId, ReportService reportService)
        {
            InitializeComponent();
            this.userId = userId;
            this.reportService = reportService;

            BuildUi();
            BuildTrayIcon();

            this.Load += Form1_Load;
            this.FormClosing += Form1_FormClosing;
        }

        private void BuildUi()
        {
            lblUsername = new Label { Left = 16, Top = 12, Width = 380, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            lblLastActivity = new Label { Left = 16, Top = 40, Width = 380 };
            lblLastActiveReport = new Label { Left = 16, Top = 60, Width = 380 };

            btnWeeklyReport = new Button { Left = 404, Top = 10, Width = 140, Height = 28, Text = "Haftalık Rapor" };
            btnWeeklyReport.Click += (s, e) =>
            {
                var form = new WeeklyReportForm(userId, reportService);
                form.Show(this);
            };

            lblTotal = new Label { Left = 16, Top = 92, Width = 260 };
            lblActive = new Label { Left = 16, Top = 116, Width = 260 };
            lblPassive = new Label { Left = 290, Top = 92, Width = 260 };
            lblLocked = new Label { Left = 290, Top = 116, Width = 260 };

            dgvLogs = new DataGridView
            {
                Left = 16,
                Top = 152,
                Width = 528,
                Height = 230,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            btnRefresh = new Button { Left = 16, Top = 392, Width = 100, Text = "Yenile" };
            btnRefresh.Click += (s, e) => RefreshDashboard();

            Controls.Add(lblUsername);
            Controls.Add(lblLastActivity);
            Controls.Add(lblLastActiveReport);
            Controls.Add(btnWeeklyReport);
            Controls.Add(lblTotal);
            Controls.Add(lblActive);
            Controls.Add(lblPassive);
            Controls.Add(lblLocked);
            Controls.Add(dgvLogs);
            Controls.Add(btnRefresh);

            uiTimer = new Timer { Interval = 1000 };
            uiTimer.Tick += (s, e) =>
                lblLastActivity.Text = "Son Aktivite: " + WindowsApiHelper.GetLastInputTime().ToString("HH:mm:ss");
            uiTimer.Start();

            reportTimer = new Timer { Interval = 60000 };
            reportTimer.Tick += (s, e) => RefreshDashboard();
            reportTimer.Start();
        }

        private void BuildTrayIcon()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Paneli Aç", null, (s, e) => ShowFromTray());
            menu.Items.Add("Çıkış", null, (s, e) => Application.Exit());

            trayIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Visible = true,
                Text = "Aktivite Takip",
                ContextMenuStrip = menu
            };
            trayIcon.DoubleClick += (s, e) => ShowFromTray();
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            RefreshDashboard();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            else
            {
                uiTimer?.Stop();
                reportTimer?.Stop();
                trayIcon.Visible = false;
            }
        }

        private void RefreshDashboard()
        {
            reportService.GenerateDailyReport(userId);

            lblUsername.Text = "Kullanıcı: " + Environment.UserName;

            DailyReport report = repository.GetTodayReport(userId);
            if (report != null)
            {
                lblTotal.Text = $"Toplam: {FormatMinutes(report.TotalMinutes)}";
                lblActive.Text = $"Aktif: {FormatMinutes(report.ActiveMinutes)}";
                lblPassive.Text = $"Pasif: {FormatMinutes(report.PassiveMinutes)}";
                lblLocked.Text = $"Kilitli: {FormatMinutes(report.LockedMinutes)}";

                lblLastActiveReport.Text = report.LastActiveTime.HasValue
                    ? "Son Aktif Olduğu Zaman (rapor): " + report.LastActiveTime.Value.ToString("HH:mm:ss")
                    : "Son Aktif Olduğu Zaman (rapor): -";
            }

            dgvLogs.DataSource = null;
            dgvLogs.DataSource = repository.GetTodayLogs(userId);

            if (dgvLogs.Columns["Id"] != null) dgvLogs.Columns["Id"].Visible = false;
            if (dgvLogs.Columns["UserId"] != null) dgvLogs.Columns["UserId"].Visible = false;
        }

        private string FormatMinutes(int totalMinutes)
        {
            int h = totalMinutes / 60;
            int m = totalMinutes % 60;
            return $"{h:00}:{m:00}";
        }
    }
}