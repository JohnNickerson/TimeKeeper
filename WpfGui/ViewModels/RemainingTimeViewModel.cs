using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Timers;
using System.Windows.Input;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Wpf.Helpers;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class RemainingTimeViewModel : INotifyPropertyChanged
    {
        private RelayCommand _closeCommand;
        private readonly ViewModel _api;
        private readonly MainViewModel _parentVm;
        private bool _isDayFinished;
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler EndOfDay;

        public RemainingTimeViewModel(ViewModel api, MainViewModel parentVm)
        {
            _api = api;
            _parentVm = parentVm;
            _parentVm.PropertyChanged += UpdateStartTime;

            var ticker = new System.Timers.Timer(1000) { Enabled = true, AutoReset = true };
            ticker.Elapsed += Refresh;
            ticker.Start();
        }

        private void UpdateStartTime(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.StartTime))
            {
                Refresh(sender, new ElapsedEventArgs(DateTime.Now));
            }
        }

        public void Refresh(object? sender, ElapsedEventArgs args)
        {
            OnPropertyChanged(nameof(WeeklyTimeRemaining));
            OnPropertyChanged(nameof(DailyTimeRemaining));
            OnPropertyChanged(nameof(CalculatedFinishTime));
            if (Math.Abs(DailyTimeRemaining.TotalSeconds + (double)DailyOvertimeSeconds) < 1)
            {
                EndOfDay?.Invoke(this, new EventArgs());
                IsDayFinished = true;
            }
        }

        public bool IsDayFinished
        {
            get => _isDayFinished;
            set
            {
                if (_isDayFinished == value) return;
                _isDayFinished = value;
                if (_isDayFinished) DailyOvertimeSeconds = 0;
                OnPropertyChanged();
            }
        }

        public decimal DailyOvertimeSeconds { get; set; }

        public decimal OvertimeMinutes
        {
            get => DailyOvertimeSeconds / 60;
            set
            {
                DailyOvertimeSeconds = value * 60;
                OnPropertyChanged();
                OnPropertyChanged(nameof(OvertimeFinishTime));
            }
        }

        public void FullRefresh(object? sender, ElapsedEventArgs args)
        {
            _api.Refresh();
            Refresh(sender, args);
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // Calculated properties.

        public TimeSpan WeeklyTimeRemaining => ExpectedTotal - WeekTotal;

        public TimeSpan DailyTimeRemaining => CalculatedFinishTime - DateTime.Now; // or "ExpectedToday - TodayTime - CurrentActivity;"

        public DateTime CalculatedFinishTime => _parentVm.StartTime + ExpectedToday - TodayTime + new TimeSpan((_api.GetExpectedHours(MinDate, Yesterday) - _api.Find(t => t.StartTime >= MinDate && t.EndTime < Today).Select(t => t.Duration()).Sum()).Ticks / DaysLeft);

        public DateTime OvertimeFinishTime => CalculatedFinishTime + TimeSpan.FromMinutes((double)OvertimeMinutes);

        private DateTime Today => DateTime.Today;

        private DateTime Yesterday => Today.AddDays(-1);

        private DateTime MinDate => Today.GoBackTo(DayOfWeek.Sunday);

        private DateTime MaxDate => Today.GoForthTo(DayOfWeek.Saturday);

        private IEnumerable<TimeLogEntry> WeekTime => _api.Find(t => t.StartTime >= MinDate && t.EndTime <= MaxDate);

        private TimeSpan CurrentActivity => (DateTime.Now - _parentVm.StartTime);

        private TimeSpan WeekTotal => WeekTime.Select(t => t.Duration()).Sum() + CurrentActivity;

        private TimeSpan ExpectedToday => _api.GetExpectedHours(Today, Today);

        private TimeSpan TodayTime => _api.Find(t => t.StartTime.Date == Today).Select(t => t.Duration()).Sum();

        // DaysLeft = Count days from Today to MaxDate with ExpectedHours > 0.
        private int DaysLeft => Math.Max(RemainingDays.Count(r => _api.GetExpectedHours(r, r).Ticks > 0), 1);
        
        private DateTime[] RemainingDays
        {
            get
            {
                var currentDate = Today;
                var result = new List<DateTime>();
                while (currentDate <= MaxDate)
                {
                    result.Add(currentDate);
                    currentDate = currentDate.AddDays(1);
                }

                return result.ToArray();
            }
        }

        // Constant properties.

        private TimeSpan ExpectedTotal => _api.GetExpectedHours(MinDate, MaxDate); // TODO: This should be constant. Just calculate on load and keep the value.


        public RemainingTimeView Window { get; set; }

        public ICommand CloseCommand => _closeCommand ?? (_closeCommand = new RelayCommand(CloseExecuted));

        private void CloseExecuted()
        {
            Window.Close();
        }
    }
}
