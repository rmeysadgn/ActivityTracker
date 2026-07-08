using System;
using System.Runtime.InteropServices;

namespace ActivityTracker.Helpers
{
    public static class WindowsApiHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        public static TimeSpan GetIdleTime()
        {
            LASTINPUTINFO lastInputInfo = new LASTINPUTINFO();
            lastInputInfo.cbSize = (uint)Marshal.SizeOf(lastInputInfo);

            GetLastInputInfo(ref lastInputInfo);

            uint idleTicks = (uint)Environment.TickCount - lastInputInfo.dwTime;

            return TimeSpan.FromMilliseconds(idleTicks);
        }

        public static DateTime GetLastInputTime()
        {
            return DateTime.Now - GetIdleTime();
        }
    }
}