using System;
using System.Windows.Forms;
using ActivityTracker.Helpers;
using ActivityTracker.Services;
using ActivityTracker.DataAccess;

namespace ActivityTracker
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            DatabaseHelper.InitializeDatabase();

            SessionService sessionService = new SessionService();
            PowerEventService powerService = new PowerEventService();
            IdleDetectionService idleService = new IdleDetectionService();

            ActivityRepository repository = new ActivityRepository();
            int userId = repository.GetOrCreateUser(Environment.UserName, Environment.MachineName);

            ReportService reportService = new ReportService();
            reportService.GenerateDailyReport(userId);

            // Uygulama tamamen kapanırken (tray'den "Çıkış") son bir rapor daha üret
            Application.ApplicationExit += (s, e) => reportService.GenerateDailyReport(userId);

            Application.Run(new Form1(userId, reportService));
        }
    }
}