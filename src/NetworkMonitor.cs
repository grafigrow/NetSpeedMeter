using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Windows.Forms;

namespace NetSpeedMeter
{
    public class NetworkMonitor
    {
        private Timer timer;
        private bool isRunning;
        private bool hasBaseline;
        private long lastBytesSent;
        private long lastBytesRecv;
        private DateTime lastPollTime;
        private int flushCounter;

        public event Action<double, double, DailyRecord> StatsUpdated;
        public event Action<DailyRecord> MidnightRollover;

        public bool IsPaused { get; set; }
        public double CurrentDownloadSpeed { get; private set; }
        public double CurrentUploadSpeed { get; private set; }
        public DailyRecord CurrentDayRecord { get; private set; }
        public string SelectedAdapterId { get; set; }

        public NetworkMonitor(AppSettings settings)
        {
            SelectedAdapterId = settings.SelectedAdapterId ?? "";
            IsPaused = settings.IsPaused;
            CurrentDayRecord = DataManager.LoadCurrentDay();

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (CurrentDayRecord == null || CurrentDayRecord.DateString != today)
            {
                if (CurrentDayRecord != null && !string.IsNullOrEmpty(CurrentDayRecord.DateString))
                {
                    DataManager.AppendOrUpdateHistory(CurrentDayRecord);
                }
                CurrentDayRecord = new DailyRecord { DateString = today };
                DataManager.SaveCurrentDay(CurrentDayRecord);
            }
        }

        public DailyRecord CheckPreviousDayUnreported()
        {
            DailyRecord saved = DataManager.LoadCurrentDay();
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (saved != null && !string.IsNullOrEmpty(saved.DateString) && saved.DateString != today)
            {
                if (saved.DownloadBytes > 0 || saved.UploadBytes > 0)
                {
                    return saved;
                }
            }
            return null;
        }

        public void ResetBaseline()
        {
            GetTotalInterfaceBytes(out lastBytesSent, out lastBytesRecv);
            lastPollTime = DateTime.UtcNow;
            hasBaseline = true;
        }

        public void Start()
        {
            if (isRunning) return;
            isRunning = true;

            ResetBaseline();

            timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += (s, e) => OnTick();
            timer.Start();
        }

        public void Stop()
        {
            if (!isRunning) return;
            isRunning = false;

            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
                timer = null;
            }

            if (CurrentDayRecord != null)
            {
                DataManager.SaveCurrentDay(CurrentDayRecord);
                DataManager.AppendOrUpdateHistory(CurrentDayRecord);
            }
        }

        public void ResetTodayCounters()
        {
            if (CurrentDayRecord != null)
            {
                CurrentDayRecord.DownloadBytes = 0;
                CurrentDayRecord.UploadBytes = 0;
                CurrentDayRecord.PeakDownloadSpeed = 0;
                CurrentDayRecord.PeakUploadSpeed = 0;
                CurrentDayRecord.LastUpdatedTime = DateTime.Now;
                DataManager.SaveCurrentDay(CurrentDayRecord);
            }
            CurrentDownloadSpeed = 0;
            CurrentUploadSpeed = 0;

            if (StatsUpdated != null)
            {
                StatsUpdated(CurrentDownloadSpeed, CurrentUploadSpeed, CurrentDayRecord);
            }
        }

        public void TriggerTestMidnight()
        {
            DailyRecord testRec = new DailyRecord();
            testRec.DateString = DateTime.Now.ToString("yyyy-MM-dd");
            testRec.DownloadBytes = CurrentDayRecord != null ? Math.Max(CurrentDayRecord.DownloadBytes, 1420000000L) : 1420000000L;
            testRec.UploadBytes = CurrentDayRecord != null ? Math.Max(CurrentDayRecord.UploadBytes, 320000000L) : 320000000L;
            testRec.PeakDownloadSpeed = CurrentDayRecord != null ? Math.Max(CurrentDayRecord.PeakDownloadSpeed, 12500000.0) : 12500000.0;
            testRec.PeakUploadSpeed = CurrentDayRecord != null ? Math.Max(CurrentDayRecord.PeakUploadSpeed, 3400000.0) : 3400000.0;
            testRec.LastUpdatedTime = DateTime.Now;

            if (MidnightRollover != null)
            {
                MidnightRollover(testRec);
            }
        }

        private void OnTick()
        {
            DateTime nowUtc = DateTime.UtcNow;
            string today = DateTime.Now.ToString("yyyy-MM-dd");

            if (CurrentDayRecord != null && CurrentDayRecord.DateString != today)
            {
                DailyRecord completed = CurrentDayRecord;
                DataManager.AppendOrUpdateHistory(completed);

                CurrentDayRecord = new DailyRecord { DateString = today };
                DataManager.SaveCurrentDay(CurrentDayRecord);

                if (MidnightRollover != null)
                {
                    MidnightRollover(completed);
                }
            }

            if (IsPaused)
            {
                CurrentDownloadSpeed = 0;
                CurrentUploadSpeed = 0;
                hasBaseline = false;
                if (StatsUpdated != null)
                {
                    StatsUpdated(0, 0, CurrentDayRecord);
                }
                return;
            }

            long totalSent, totalRecv;
            GetTotalInterfaceBytes(out totalSent, out totalRecv);

            double elapsed = (nowUtc - lastPollTime).TotalSeconds;

            // Guard against laptop sleep/hibernation resume jumps
            if (!hasBaseline || elapsed > 15.0 || elapsed < 0.1)
            {
                lastBytesRecv = totalRecv;
                lastBytesSent = totalSent;
                lastPollTime = nowUtc;
                hasBaseline = true;
                CurrentDownloadSpeed = 0;
                CurrentUploadSpeed = 0;
                if (StatsUpdated != null)
                {
                    StatsUpdated(0, 0, CurrentDayRecord);
                }
                return;
            }

            long deltaDown = totalRecv - lastBytesRecv;
            long deltaUp = totalSent - lastBytesSent;

            if (deltaDown >= 0 && deltaUp >= 0)
            {
                CurrentDownloadSpeed = deltaDown / elapsed;
                CurrentUploadSpeed = deltaUp / elapsed;

                if (CurrentDayRecord != null)
                {
                    CurrentDayRecord.DownloadBytes += deltaDown;
                    CurrentDayRecord.UploadBytes += deltaUp;

                    if (CurrentDownloadSpeed > CurrentDayRecord.PeakDownloadSpeed)
                    {
                        CurrentDayRecord.PeakDownloadSpeed = CurrentDownloadSpeed;
                    }
                    if (CurrentUploadSpeed > CurrentDayRecord.PeakUploadSpeed)
                    {
                        CurrentDayRecord.PeakUploadSpeed = CurrentUploadSpeed;
                    }
                    CurrentDayRecord.LastUpdatedTime = DateTime.Now;
                }
            }
            else
            {
                // Adapter reset or switched; keep speeds at 0 for this tick
                CurrentDownloadSpeed = 0;
                CurrentUploadSpeed = 0;
            }

            lastBytesRecv = totalRecv;
            lastBytesSent = totalSent;
            lastPollTime = nowUtc;

            flushCounter++;
            if (flushCounter >= 30)
            {
                flushCounter = 0;
                if (CurrentDayRecord != null)
                {
                    DataManager.SaveCurrentDay(CurrentDayRecord);
                    DataManager.AppendOrUpdateHistory(CurrentDayRecord);
                }
            }

            if (StatsUpdated != null)
            {
                StatsUpdated(CurrentDownloadSpeed, CurrentUploadSpeed, CurrentDayRecord);
            }
        }

        public static List<KeyValuePair<string, string>> GetAvailableAdapters()
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                foreach (NetworkInterface ni in interfaces)
                {
                    if (ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    {
                        string statusTag = ni.OperationalStatus == OperationalStatus.Up ? "Up" : "Down";
                        list.Add(new KeyValuePair<string, string>(
                            ni.Id,
                            string.Format("[{0}] {1} ({2})", statusTag, ni.Name, ni.Description)));
                    }
                }
            }
            catch { }
            return list;
        }

        private void GetTotalInterfaceBytes(out long totalSent, out long totalRecv)
        {
            totalSent = 0;
            totalRecv = 0;

            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

                if (!string.IsNullOrEmpty(SelectedAdapterId))
                {
                    foreach (NetworkInterface ni in interfaces)
                    {
                        if (ni.Id == SelectedAdapterId)
                        {
                            if (ni.OperationalStatus == OperationalStatus.Up)
                            {
                                IPInterfaceStatistics stats = ni.GetIPStatistics();
                                totalSent = stats.BytesSent;
                                totalRecv = stats.BytesReceived;
                            }
                            return;
                        }
                    }
                    return;
                }

                foreach (NetworkInterface ni in interfaces)
                {
                    if (ni.OperationalStatus == OperationalStatus.Up &&
                        ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    {
                        string desc = (ni.Description ?? "").ToLowerInvariant();
                        if (desc.Contains("virtual") || desc.Contains("pseudo") || desc.Contains("wsl") || desc.Contains("hyper-v"))
                        {
                            continue;
                        }

                        IPInterfaceStatistics stats = ni.GetIPStatistics();
                        totalSent += stats.BytesSent;
                        totalRecv += stats.BytesReceived;
                    }
                }

                if (totalSent == 0 && totalRecv == 0)
                {
                    foreach (NetworkInterface ni in interfaces)
                    {
                        if (ni.OperationalStatus == OperationalStatus.Up &&
                            ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                        {
                            IPInterfaceStatistics stats = ni.GetIPStatistics();
                            totalSent += stats.BytesSent;
                            totalRecv += stats.BytesReceived;
                        }
                    }
                }
            }
            catch { }
        }
    }
}
