using System;
using System.Collections.Generic;
using System.Linq;
using ActivityTracker.DataAccess;
using ActivityTracker.Models;

namespace ActivityTracker.Services
{
    public class ReportService
    {
        private readonly ActivityRepository repository;

        public ReportService()
        {
            repository = new ActivityRepository();
        }

        /// <summary>
        /// Bugünün raporunu üretir ve kaydeder. Geriye dönük uyumluluk için tutuldu.
        /// </summary>
        public void GenerateDailyReport(int userId)
        {
            GenerateReportForDate(userId, DateTime.Today);
        }

        /// <summary>
        /// Belirtilen tarih için ham ActivityLogs kayıtlarından raporu hesaplar ve kaydeder.
        /// Geçmiş bir gün için de çağrılabilir (o günün ham logları varsa).
        /// </summary>
        public void GenerateReportForDate(int userId, DateTime date)
        {
            var logs = repository.GetLogsForDate(userId, date);
            if (logs.Count == 0)
                return;

            logs = logs.OrderBy(x => x.EventTime).ToList();

            int totalMinutes = 0;
            int passiveMinutes = 0;
            int lockedMinutes = 0;

            DateTime? sessionStart = null;
            DateTime? passiveStart = null;
            DateTime? lockStart = null;

            // Kullanıcının "aktif" sayıldığı en son an: LOGIN, ACTIVE, UNLOCK, WAKEUP
            // olaylarının en sonuncusu. Kronolojik sırayla ilerlediğimiz için,
            // döngü bittiğinde bu değişkendeki değer otomatik olarak "en son" olan olur.
            DateTime? lastActiveTime = null;

            // Günün son logunun zamanı: geçmiş bir gün için "şu an" değil,
            // o günün sonu (23:59:59) baz alınır. Bugün için gerçek "şu an" kullanılır.
            bool isToday = date.Date == DateTime.Today;
            DateTime referenceEnd = isToday ? DateTime.Now : date.Date.AddDays(1).AddSeconds(-1);

            foreach (var log in logs)
            {
                switch (log.EventType)
                {
                    case "LOGIN":
                        if (sessionStart == null)
                            sessionStart = log.EventTime;
                        lastActiveTime = log.EventTime;
                        break;

                    case "LOGOUT":
                    case "SHUTDOWN":
                        if (sessionStart != null)
                        {
                            totalMinutes += (int)(log.EventTime - sessionStart.Value).TotalMinutes;
                            sessionStart = null;
                        }
                        break;

                    case "PASSIVE":
                        if (passiveStart == null)
                            passiveStart = log.EventTime;
                        break;

                    case "ACTIVE":
                        if (passiveStart != null)
                        {
                            passiveMinutes += (int)(log.EventTime - passiveStart.Value).TotalMinutes;
                            passiveStart = null;
                        }
                        lastActiveTime = log.EventTime;
                        break;

                    case "LOCK":
                    case "SLEEP":
                        // Açık bir PASSIVE varsa, kilitlenme/uyku anına kadar say ve kapat.
                        // Bunun için ayrı bir ACTIVE olayına ihtiyaç yok.
                        if (passiveStart != null)
                        {
                            passiveMinutes += (int)(log.EventTime - passiveStart.Value).TotalMinutes;
                            passiveStart = null;
                        }

                        if (lockStart == null)
                            lockStart = log.EventTime;
                        break;

                    case "UNLOCK":
                    case "WAKEUP":
                        if (lockStart != null)
                        {
                            lockedMinutes += (int)(log.EventTime - lockStart.Value).TotalMinutes;
                            lockStart = null;
                        }
                        lastActiveTime = log.EventTime;
                        break;
                }
            }

            if (passiveStart != null)
                passiveMinutes += (int)(referenceEnd - passiveStart.Value).TotalMinutes;

            if (lockStart != null)
                lockedMinutes += (int)(referenceEnd - lockStart.Value).TotalMinutes;

            if (sessionStart != null)
                totalMinutes += (int)(referenceEnd - sessionStart.Value).TotalMinutes;

            int activeMinutes = totalMinutes - passiveMinutes - lockedMinutes;
            if (activeMinutes < 0)
                activeMinutes = 0;

            repository.SaveReportForDate(userId, date.Date, activeMinutes, passiveMinutes, lockedMinutes, lastActiveTime);
        }

        /// <summary>
        /// weekStart'tan başlayarak 7 günlük özet döner (weekStart dahil).
        /// O günün ham logu varsa rapor HER ZAMAN yeniden hesaplanır (eski/eksik
        /// alanlarla kalmış geçmiş raporların da güncel algoritmayla tazelenmesi için).
        /// Hiç logu olmayan günler sıfır olarak döner.
        /// </summary>
        public List<DailyReport> GetWeeklySummary(int userId, DateTime weekStart)
        {
            var result = new List<DailyReport>();
            var start = weekStart.Date;

            for (int i = 0; i < 7; i++)
            {
                var day = start.AddDays(i);

                var logs = repository.GetLogsForDate(userId, day);
                if (logs.Count > 0)
                {
                    // Rapor daha önce üretilmiş olsa bile, güncel algoritmayla
                    // yeniden hesaplayıp üzerine yazıyoruz. Bu sayede ReportService'te
                    // yapılan iyileştirmeler (ör. LastActiveTime eklenmesi gibi)
                    // geçmiş günlere de otomatik yansır.
                    GenerateReportForDate(userId, day);
                }

                var report = repository.GetReportForDate(userId, day);

                result.Add(report ?? new DailyReport
                {
                    UserId = userId,
                    Date = day,
                    ActiveMinutes = 0,
                    PassiveMinutes = 0,
                    LockedMinutes = 0
                });
            }

            return result;
        }
    }
}