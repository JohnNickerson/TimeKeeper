using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Timers;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class RemainingTimeViewModel : INotifyPropertyChanged
    {
        private MainViewModel _baseVm;
        public event PropertyChangedEventHandler PropertyChanged;

        public RemainingTimeViewModel(MainViewModel baseVm)
        {
            _baseVm = baseVm;
            System.Timers.Timer ticker = new Timer(1000);
            ticker.Enabled = true;
            ticker.AutoReset = true;
            ticker.Elapsed += (sender, args) =>
            {
                _baseVm.Refresh();
                _baseVm.SetCurrentWorkProject("", true);
                _baseVm.DistributeOvertime("");
                OnPropertyChanged(nameof(WeeklyTimeRemaining));
                OnPropertyChanged(nameof(DailyTimeRemaining));
                OnPropertyChanged(nameof(CalculatedFinishTime));
            };
            ticker.Start();
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // Calculated properties.

        public TimeSpan WeeklyTimeRemaining => _baseVm.GetRemainingTime();

        public TimeSpan DailyTimeRemaining => _baseVm.GetRemainingTime(DateTime.Today.DayOfWeek);

        public DateTime CalculatedFinishTime => _baseVm.GetProjectedEndTime(DateTime.Today.DayOfWeek);
    }
}
