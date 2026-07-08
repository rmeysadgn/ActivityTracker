using System;
using Microsoft.Win32;
using ActivityTracker.DataAccess;

namespace ActivityTracker.Services
{
    public class SessionService
    {
        private readonly ActivityRepository repository;
        private readonly int userId;

        public static bool IsLocked { get; private set; } = false;

        // PowerEventService'in SLEEP/WAKEUP anında aynı bayrağı güncelleyebilmesi için.
        internal static void SetLockedState(bool locked)
        {
            IsLocked = locked;
        }

        public SessionService()
        {
            repository = new ActivityRepository();
            userId = repository.GetOrCreateUser(Environment.UserName, Environment.MachineName);

            repository.AddActivity(userId, "LOGIN");

            SystemEvents.SessionEnding += SystemEvents_SessionEnding;
            SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
        }

        private void SystemEvents_SessionEnding(object sender, SessionEndingEventArgs e)
        {
            switch (e.Reason)
            {
                case SessionEndReasons.Logoff:
                    repository.AddActivity(userId, "LOGOUT");
                    break;
                case SessionEndReasons.SystemShutdown:
                    repository.AddActivity(userId, "SHUTDOWN");
                    break;
            }
        }

        private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            switch (e.Reason)
            {
                case SessionSwitchReason.SessionLock:
                    IsLocked = true;
                    repository.AddActivity(userId, "LOCK");
                    break;
                case SessionSwitchReason.SessionUnlock:
                    IsLocked = false;
                    repository.AddActivity(userId, "UNLOCK");
                    break;
                case SessionSwitchReason.SessionLogon:
                    repository.AddActivity(userId, "LOGIN");
                    break;
                case SessionSwitchReason.SessionLogoff:
                    repository.AddActivity(userId, "LOGOUT");
                    break;
            }
        }
    }
}