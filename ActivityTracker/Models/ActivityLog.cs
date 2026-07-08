using System;

namespace ActivityTracker.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string EventType { get; set; }

        public DateTime EventTime { get; set; }

        public string Description { get; set; }
    }
}
