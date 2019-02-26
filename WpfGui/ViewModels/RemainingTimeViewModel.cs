using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Timers;
using AssimilationSoftware.TimeKeeper.Core;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class RemainingTimeViewModel : INotifyPropertyChanged
    {
        private ViewModel _api;
        private readonly MainViewModel _parentVm;
        public event PropertyChangedEventHandler PropertyChanged;

        public RemainingTimeViewModel(ViewModel api, MainViewModel parentVm)
        {
            _api = api;
            _parentVm = parentVm;
            _parentVm.PropertyChanged += UpdateStartTime;

            var ticker = new Timer(1000) { Enabled = true, AutoReset = true };
            ticker.Elapsed += Refresh;
            ticker.Start();
        }

        private void UpdateStartTime(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.StartTime))
            {
                Refresh(null, null);
            }
        }

        private void Refresh(object sender, ElapsedEventArgs args)
        {
            _api.Refresh();
            _api.SetCurrentWorkProject("", true);
            _api.DistributeOvertime("");
            OnPropertyChanged(nameof(WeeklyTimeRemaining));
            OnPropertyChanged(nameof(DailyTimeRemaining));
            OnPropertyChanged(nameof(CalculatedFinishTime));
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // Calculated properties.

        public TimeSpan WeeklyTimeRemaining => _api.GetRemainingTime();

        public TimeSpan DailyTimeRemaining => _api.GetRemainingTime(DateTime.Today.DayOfWeek);

        public DateTime CalculatedFinishTime => _api.GetProjectedEndTime(DateTime.Today.DayOfWeek);


    }
}
