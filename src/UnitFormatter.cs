using System;

namespace NetSpeedMeter
{
    public static class UnitFormatter
    {
        public static string FormatSpeed(double bytesPerSec)
        {
            if (double.IsNaN(bytesPerSec) || double.IsInfinity(bytesPerSec) || bytesPerSec < 0)
            {
                bytesPerSec = 0;
            }

            if (bytesPerSec < 1024.0)
            {
                return string.Format("{0:0} B/s", bytesPerSec);
            }
            if (bytesPerSec < 1024.0 * 1024.0)
            {
                return string.Format("{0:0.0} KB/s", bytesPerSec / 1024.0);
            }
            if (bytesPerSec < 1024.0 * 1024.0 * 1024.0)
            {
                return string.Format("{0:0.00} MB/s", bytesPerSec / (1024.0 * 1024.0));
            }
            return string.Format("{0:0.00} GB/s", bytesPerSec / (1024.0 * 1024.0 * 1024.0));
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) bytes = 0;

            if (bytes < 1024L)
            {
                return string.Format("{0} B", bytes);
            }
            if (bytes < 1024L * 1024L)
            {
                return string.Format("{0:0.0} KB", (double)bytes / 1024.0);
            }
            if (bytes < 1024L * 1024L * 1024L)
            {
                return string.Format("{0:0.00} MB", (double)bytes / (1024.0 * 1024.0));
            }
            if (bytes < 1024L * 1024L * 1024L * 1024L)
            {
                return string.Format("{0:0.00} GB", (double)bytes / (1024.0 * 1024.0 * 1024.0));
            }
            return string.Format("{0:0.00} TB", (double)bytes / (1024.0 * 1024.0 * 1024.0 * 1024.0));
        }
    }
}
