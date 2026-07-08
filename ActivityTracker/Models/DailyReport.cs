using System;

namespace ActivityTracker.Models
{
    public class DailyReport
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public DateTime Date { get; set; }
        public int ActiveMinutes { get; set; }
        public int PassiveMinutes { get; set; }
        public int LockedMinutes { get; set; }

        // Kullanıcının o gün son aktif olduğu (son ACTIVE/UNLOCK/WAKEUP/LOGIN) zaman.
        // Log yoksa veya hiç aktif olunmadıysa null olabilir.
        public DateTime? LastActiveTime { get; set; }

        // Toplam çalışma süresi (hesaplanan özellik)
        public int TotalMinutes
        {
            get
            {
                return ActiveMinutes + PassiveMinutes + LockedMinutes;
            }
        }
    }
}