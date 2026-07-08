using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using ActivityTracker.Models;
using ActivityTracker.Services;

namespace ActivityTracker
{
    public partial class WeeklyReportForm : Form
    {
        private readonly int userId;
        private readonly ReportService reportService;
        private static readonly CultureInfo TrCulture = new CultureInfo("tr-TR");

        private DateTime currentWeekStart;

        private Label lblWeekRange;
        private Button btnPrevWeek;
        private Button btnNextWeek;
        private Button btnThisWeek;
        private DataGridView dgvWeek;
        private Chart chart;
        private Label lblTotals;

        // Grid'de gösterilecek satır (dakikaları okunaklı formatlar)
        private class WeekRow
        {
            public string Gun { get; set; }
            public string Tarih { get; set; }
            public string Aktif { get; set; }
            public string Pasif { get; set; }
            public string Kilitli { get; set; }
            public string Toplam { get; set; }
            public string SonAktif { get; set; }
        }

        public WeeklyReportForm(int userId, ReportService reportService)
        {
            InitializeComponent();
            this.userId = userId;
            this.reportService = reportService;

            currentWeekStart = GetMondayOf(DateTime.Today);

            BuildUi();
            RefreshData();
        }

        private static DateTime GetMondayOf(DateTime date)
        {
            int diff = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            return date.Date.AddDays(-diff);
        }

        private void BuildUi()
        {
            btnPrevWeek = new Button { Left = 16, Top = 12, Width = 110, Text = "◀ Önceki Hafta" };
            btnPrevWeek.Click += (s, e) => { currentWeekStart = currentWeekStart.AddDays(-7); RefreshData(); };

            btnThisWeek = new Button { Left = 134, Top = 12, Width = 90, Text = "Bu Hafta" };
            btnThisWeek.Click += (s, e) => { currentWeekStart = GetMondayOf(DateTime.Today); RefreshData(); };

            btnNextWeek = new Button { Left = 232, Top = 12, Width = 110, Text = "Sonraki Hafta ▶" };
            btnNextWeek.Click += (s, e) => { currentWeekStart = currentWeekStart.AddDays(7); RefreshData(); };

            lblWeekRange = new Label
            {
                Left = 360,
                Top = 18,
                Width = 380,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };

            dgvWeek = new DataGridView
            {
                Left = 16,
                Top = 50,
                Width = 728,
                Height = 190,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            chart = new Chart { Left = 16, Top = 250, Width = 728, Height = 250 };
            var chartArea = new ChartArea("Main");
            chartArea.AxisY.Title = "Dakika";
            chartArea.AxisY.Minimum = 0;
            chart.ChartAreas.Add(chartArea);

            var legend = new Legend("Legend") { Docking = Docking.Bottom };
            chart.Legends.Add(legend);

            AddSeries("Aktif", Color.SeaGreen);
            AddSeries("Pasif", Color.Goldenrod);
            AddSeries("Kilitli", Color.IndianRed);

            lblTotals = new Label
            {
                Left = 16,
                Top = 510,
                Width = 728,
                Font = new Font("Segoe UI", 9, FontStyle.Italic)
            };

            Controls.Add(btnPrevWeek);
            Controls.Add(btnThisWeek);
            Controls.Add(btnNextWeek);
            Controls.Add(lblWeekRange);
            Controls.Add(dgvWeek);
            Controls.Add(chart);
            Controls.Add(lblTotals);
        }

        private void AddSeries(string name, Color color)
        {
            var series = new Series(name)
            {
                ChartType = SeriesChartType.StackedColumn,
                Color = color,
                IsValueShownAsLabel = false
            };
            chart.Series.Add(series);
        }

        private void RefreshData()
        {
            var weekEnd = currentWeekStart.AddDays(6);
            lblWeekRange.Text = $"{currentWeekStart:dd MMM yyyy} - {weekEnd:dd MMM yyyy}";

            var reports = reportService.GetWeeklySummary(userId, currentWeekStart);

            // --- Grid ---
            var rows = new List<WeekRow>();
            int totalActive = 0, totalPassive = 0, totalLocked = 0;

            foreach (var r in reports)
            {
                rows.Add(new WeekRow
                {
                    Gun = r.Date.ToString("dddd", TrCulture),
                    Tarih = r.Date.ToString("dd.MM.yyyy"),
                    Aktif = FormatMinutes(r.ActiveMinutes),
                    Pasif = FormatMinutes(r.PassiveMinutes),
                    Kilitli = FormatMinutes(r.LockedMinutes),
                    Toplam = FormatMinutes(r.TotalMinutes),
                    SonAktif = r.LastActiveTime.HasValue ? r.LastActiveTime.Value.ToString("HH:mm:ss") : "-"
                });

                totalActive += r.ActiveMinutes;
                totalPassive += r.PassiveMinutes;
                totalLocked += r.LockedMinutes;
            }

            dgvWeek.DataSource = rows;

            // --- Chart ---
            foreach (var series in chart.Series)
                series.Points.Clear();

            foreach (var r in reports)
            {
                string label = r.Date.ToString("ddd dd", TrCulture);
                chart.Series["Aktif"].Points.AddXY(label, r.ActiveMinutes);
                chart.Series["Pasif"].Points.AddXY(label, r.PassiveMinutes);
                chart.Series["Kilitli"].Points.AddXY(label, r.LockedMinutes);
            }

            // --- Toplamlar ---
            int grandTotal = totalActive + totalPassive + totalLocked;
            lblTotals.Text =
                $"Hafta Toplamı — Aktif: {FormatMinutes(totalActive)}   " +
                $"Pasif: {FormatMinutes(totalPassive)}   " +
                $"Kilitli: {FormatMinutes(totalLocked)}   " +
                $"Genel Toplam: {FormatMinutes(grandTotal)}";
        }

        private static string FormatMinutes(int totalMinutes)
        {
            int h = totalMinutes / 60;
            int m = totalMinutes % 60;
            return $"{h:00}:{m:00}";
        }
    }
}