using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Timers;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class RemainingTimeViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        public RemainingTimeViewModel()
        {
            System.Timers.Timer ticker = new Timer(1000);
            ticker.Enabled = true;
            ticker.AutoReset = true;
            ticker.Elapsed += (sender, args) =>
            {
                OnPropertyChanged(nameof(WeeklyTimeRemaining));
                OnPropertyChanged(nameof(DailyTimeRemaining));
                OnPropertyChanged(nameof(CalculatedFinishTime));
                OnPropertyChanged(nameof(CalculatedLunchBreak));
            };
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public TimeSpan WeeklyTimeComplete { get; set; }
        public TimeSpan DailyTimeComplete { get; set; }
        public DateTime PlannedFinishTime { get; set; }
        public TimeSpan PlannedLunchBreak { get; set; }

        // TODO: Calculated properties.
        public TimeSpan WeeklyTimeRemaining { get; set; }
        public TimeSpan DailyTimeRemaining { get; set; }
        public TimeSpan CalculatedLunchBreak { get; set; }
        public DateTime CalculatedFinishTime { get; set; }
    }
}
