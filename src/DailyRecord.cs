using System;

namespace NetSpeedMeter
{
    public class DailyRecord
    {
        public string DateString { get; set; }
        public long DownloadBytes { get; set; }
        public long UploadBytes { get; set; }
        public double PeakDownloadSpeed { get; set; }
        public double PeakUploadSpeed { get; set; }
        public DateTime LastUpdatedTime { get; set; }

        public long TotalBytes
        {
            get { return DownloadBytes + UploadBytes; }
        }

        public DailyRecord()
        {
            DateString = DateTime.Now.ToString("yyyy-MM-dd");
            LastUpdatedTime = DateTime.Now;
        }
    }
}
