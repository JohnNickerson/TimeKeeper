using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using AssimilationSoftware.TimeKeeper.Core.Annotations;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Core.Properties;
using AssimilationSoftware.TimeKeeper.Core.Search;

namespace AssimilationSoftware.TimeKeeper.Core.Reports
{
    public class FlexReport : INotifyPropertyChanged
    {
        private ViewModel _api;

        public FlexReport(ViewModel api)
        {
            _api = api;
        }

        public DateTime StartDate
        {
            get => Settings.Default.StartDate;
            set
            {
                if (Settings.Default.StartDate == value) return;
                Settings.Default.StartDate = value;
                OnPropertyChanged();
                Refresh();
            }
        }

        public void Refresh()
        {
            var weekStart = StartDate.GoBackTo(DayOfWeek.Monday);
            var weekEnd = weekStart.AddDays(6);
            FlexTimes = new List<FlexWeeklyTime>();
            _api.Refresh();
            while (weekEnd <= DateTime.Today.GoBackTo(DayOfWeek.Sunday))
            {
                // Fix the total.
                _api.SearchSpecification = new MinDateSpecification(weekStart).And(new MaxDateSpecification(weekEnd));
                var wktot = new TimeSpan(_api.SearchResults.Sum(log => log.Duration().Ticks));
                // Set targetTotal for this particular week, from the expected hours service.
                var targetTotal = _api.GetExpectedHours(weekStart, weekEnd);
                //result.TotalFlexTime = result.TotalFlexTime + wktot - targetTotal;
                FlexTimes.Add(new FlexWeeklyTime
                {
                    ExpectedHours = targetTotal,
                    WeekEndDate = weekEnd,
                    WorkedHours = wktot
                });
                weekStart = weekStart.AddDays(7);
                weekEnd = weekEnd.AddDays(7);
            }
            OnPropertyChanged(nameof(FlexTimes));
            OnPropertyChanged(nameof(TotalFlexTime));
        }

        public List<FlexWeeklyTime> FlexTimes { get; set; }
        public TimeSpan TotalFlexTime => new TimeSpan(FlexTimes?.Sum(t => t.FlexTime.Ticks) ?? 0);
        public event PropertyChangedEventHandler PropertyChanged;

        [NotifyPropertyChangedInvocator]
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

            if (propertyName == nameof(StartDate))
            {
                Settings.Default.Save();
            }
        }
    }

    public class FlexWeeklyTime
    {
        public DateTime WeekEndDate { get; set; }
        public TimeSpan ExpectedHours { get; set; }
        public TimeSpan WorkedHours { get; set; }
        public TimeSpan FlexTime => WorkedHours - ExpectedHours;
    }
}
