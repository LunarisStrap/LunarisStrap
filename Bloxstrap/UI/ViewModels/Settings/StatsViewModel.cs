using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class StatsViewModel : NotifyPropertyChangedViewModel, IDisposable
    {
        private DispatcherTimer _timer;
        private DateTime _lastUpdate = DateTime.Now;
        private TimeSpan _lastTotalProcessorTime;
        private DateTime _lastCpuSampleTime;

        public StatsViewModel()
        {
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
            _timer.Start();

            _lastCpuSampleTime = DateTime.Now;
            _lastTotalProcessorTime = TimeSpan.Zero;
        }

        public string TotalPlaytimeString => FormatPlaytime(App.State.Prop.TotalPlaytime);
        
        public string TodayPlaytimeString 
        {
            get 
            {
                string todayKey = DateTime.Now.ToString("yyyy-MM-dd");
                if (App.State.Prop.PlaytimeHistory.TryGetValue(todayKey, out double todayTime))
                    return FormatPlaytime(todayTime);
                return "0h 0m 0s";
            }
        }

        private string _cpuUsage = "0%";
        public string CpuUsage
        {
            get => _cpuUsage;
            set
            {
                _cpuUsage = value;
                OnPropertyChanged(nameof(CpuUsage));
            }
        }

        private string _ramUsage = "0 MB";
        public string RamUsage
        {
            get => _ramUsage;
            set
            {
                _ramUsage = value;
                OnPropertyChanged(nameof(RamUsage));
            }
        }

        private bool _isRobloxRunning = false;
        public bool IsRobloxRunning
        {
            get => _isRobloxRunning;
            set
            {
                _isRobloxRunning = value;
                OnPropertyChanged(nameof(IsRobloxRunning));
            }
        }

        private string FormatPlaytime(double seconds)
        {
            TimeSpan t = TimeSpan.FromSeconds(seconds);
            return $"{(int)t.TotalHours}h {t.Minutes}m {t.Seconds}s";
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            var process = Process.GetProcessesByName("RobloxPlayerBeta").FirstOrDefault();
            if (process != null && !process.HasExited)
            {
                IsRobloxRunning = true;
                
                // Track time
                DateTime now = DateTime.Now;
                double diff = (now - _lastUpdate).TotalSeconds;
                
                if (diff > 0 && diff < 10) // prevent huge jumps if timer sleeps
                {
                    App.State.Prop.TotalPlaytime += diff;
                    
                    string todayKey = now.ToString("yyyy-MM-dd");
                    if (!App.State.Prop.PlaytimeHistory.ContainsKey(todayKey))
                        App.State.Prop.PlaytimeHistory[todayKey] = 0;
                    
                    App.State.Prop.PlaytimeHistory[todayKey] += diff;
                    
                    OnPropertyChanged(nameof(TotalPlaytimeString));
                    OnPropertyChanged(nameof(TodayPlaytimeString));
                }
                
                _lastUpdate = now;

                // Track stats
                try 
                {
                    process.Refresh();
                    long ramBytes = process.WorkingSet64;
                    RamUsage = $"{ramBytes / 1024 / 1024} MB";

                    TimeSpan totalCpuTime = process.TotalProcessorTime;
                    double cpuDeltaMs = (totalCpuTime - _lastTotalProcessorTime).TotalMilliseconds;
                    double timeDeltaMs = (now - _lastCpuSampleTime).TotalMilliseconds;

                    if (timeDeltaMs > 0 && _lastTotalProcessorTime != TimeSpan.Zero)
                    {
                        double cpuUsage = (cpuDeltaMs / (Environment.ProcessorCount * timeDeltaMs)) * 100;
                        CpuUsage = $"{cpuUsage:F1}%";
                    }

                    _lastTotalProcessorTime = totalCpuTime;
                    _lastCpuSampleTime = now;
                }
                catch (Exception) 
                {
                    // Ignore access denied exceptions etc
                }
            }
            else
            {
                IsRobloxRunning = false;
                CpuUsage = "0%";
                RamUsage = "0 MB";
                _lastUpdate = DateTime.Now;
                _lastTotalProcessorTime = TimeSpan.Zero;
            }
        }

        public ICommand ResetCommand => new RelayCommand(ResetPlaytime);
        private void ResetPlaytime()
        {
            App.State.Prop.TotalPlaytime = 0;
            App.State.Prop.PlaytimeHistory.Clear();
            OnPropertyChanged(nameof(TotalPlaytimeString));
            OnPropertyChanged(nameof(TodayPlaytimeString));
        }

        public void Dispose()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Tick -= Timer_Tick;
            }
        }
    }
}
