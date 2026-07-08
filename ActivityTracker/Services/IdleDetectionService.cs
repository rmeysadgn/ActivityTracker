using System;
using System.Windows.Forms;
using ActivityTracker.DataAccess;
using ActivityTracker.Helpers;

namespace ActivityTracker.Services
{
    public class IdleDetectionService
    {
        private readonly Timer timer;
        private readonly ActivityRepository repository;
        private readonly int userId;
        private bool isPassive = false;
        private readonly TimeSpan passiveLimit = TimeSpan.FromMinutes(1);

        public IdleDetectionService()
        {
            repository = new ActivityRepository();
            userId = repository.GetOrCreateUser(Environment.UserName, Environment.MachineName);

            timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (SessionService.IsLocked)
            {
                // Kilitli/uykuda iken pasiflik takibinin hiçbir anlamı yok.
                // Buradaki "pasif süre"yi ReportService, LOCK/SLEEP zaman damgasına
                // göre zaten kapatıyor — burada ayrıca bir ACTIVE kaydı YAZMIYORUZ,
                // çünkü kullanıcı gerçekte hareket etmedi, sadece durum sıfırlanıyor.
                isPassive = false;
                return;
            }

            TimeSpan idleTime = WindowsApiHelper.GetIdleTime();

            if (idleTime >= passiveLimit)
            {
                if (!isPassive)
                {
                    repository.AddActivity(userId, "PASSIVE");
                    isPassive = true;
                }
            }
            else
            {
                if (isPassive)
                {
                    repository.AddActivity(userId, "ACTIVE");
                    isPassive = false;
                }
            }
        }
    }
}