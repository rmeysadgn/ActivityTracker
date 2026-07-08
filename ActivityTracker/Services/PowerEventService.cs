using System;
using Microsoft.Win32;
using ActivityTracker.DataAccess;

namespace ActivityTracker.Services
{
    public class PowerEventService
    {
        private readonly ActivityRepository repository;
        private readonly int userId;

        public PowerEventService()
        {
            repository = new ActivityRepository();
            userId = repository.GetOrCreateUser(Environment.UserName, Environment.MachineName);
            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        }

        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            switch (e.Mode)
            {
                case PowerModes.Suspend:
                    SessionService.SetLockedState(true);
                    repository.AddActivity(userId, "SLEEP");
                    break;
                case PowerModes.Resume:
                    repository.AddActivity(userId, "WAKEUP");
                    SessionService.SetLockedState(false);
                    break;
            }
        }
    }
}