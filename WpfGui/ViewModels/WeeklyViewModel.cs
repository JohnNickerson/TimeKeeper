using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Wpf.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Common;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    internal class WeeklyViewModel : INotifyPropertyChanged
    {
        #region Fields
        private List<WeeklyLineItem> _projectHours = new List<WeeklyLineItem>();
        private DateTime _searchDate = DateTime.Today;
        private Core.ViewModel _api;
        private List<Holiday> _holidays;
        private DateTime _projectedEndTime;
        private bool _showEndTime;
        private RelayCommand _weekBackCommand;
        private RelayCommand _weekForwardCommand;

        public event PropertyChangedEventHandler? PropertyChanged;
        #endregion

        #region Methods
        public WeeklyViewModel(ViewModel api)
        {
            _api = api;
            GetProjectHours();
        }

        private void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        private void GetProjectHours()
        {
            // TODO: Possibly refactor into Core.ViewModel so it's not repeated.
            _api.LoadTime();

            var sunday = SearchDate.GoBackTo(DayOfWeek.Sunday);
            var saturday = SearchDate.GoForthTo(DayOfWeek.Saturday);

            var workHours = new List<WeeklyLineItem>();
            foreach (var project in _api.GetProjects(sunday, saturday))
            {
                var row = new WeeklyLineItem();
                if (_api.GetTotal(project, sunday, saturday).Ticks > 0)
                {
                    row.Project = project;
                    //for (var weekDay = sunday; weekDay <= saturday; weekDay = weekDay.AddDays(1))
                    //{
                    //    var projTime = _api.GetTime(weekDay, project);
                    //    row.SetHours(weekDay.DayOfWeek, projTime);
                    //}
                    foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                    {
                        var entry = _api.GetTime(sunday.GoForthTo(day), project);
                        row.SetHours(day, entry);
                    }
                    var projTotal = _api.GetTotal(project, sunday, saturday);
                    workHours.Add(row);
                }
            }

            var totalRow = new WeeklyLineItem("Total");
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                var total = _api.GetTotal(sunday.GoForthTo(day));
                totalRow.SetHours(day, total);
            }
            workHours.Add(totalRow);

            var remain = _api.GetRemainingWeeklyTime(SearchDate);
            var remainRow = new WeeklyLineItem("Remaining");
            var expectedRow = new WeeklyLineItem("Expected");
            var wfhRow = new WeeklyLineItem("WFH");
            var holidaysRow = new WeeklyLineItem("Leave");
            bool anyLeave = false;
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                remainRow.SetHours(day, _api.GetRemainingTime(sunday.GoForthTo(day)));
                expectedRow.SetHours(day, _api.GetExpectedHours(sunday.GoForthTo(day)));
                wfhRow.SetNote(day, _api.GetExpectedWfh(sunday.GoForthTo(day)) ? "WFH" : " ");
                var holidayName = _api.GetHoliday(sunday.GoForthTo(day))?.Title;
                if (!string.IsNullOrEmpty(holidayName) && holidayName != "WFH")
                {
                    holidaysRow.SetNote(day, holidayName);
                    anyLeave = true;
                }
            }
            workHours.Add(expectedRow);
            workHours.Add(remainRow);
            workHours.Add(wfhRow);
            if (anyLeave)
            {
                workHours.Add(holidaysRow);
            }

            ProjectHours = workHours;

            // Write any holiday names that occur in this week.
            //Holidays = _api.GetHolidays(sunday, saturday).OrderBy(m => m.Date).ToList();
        }

        private void WeekBackExecuted()
        {
            SearchDate = SearchDate.AddDays(-7);
        }
        private void WeekForwardExecuted()
        {
            SearchDate = SearchDate.AddDays(7);
        }
        #endregion

        #region Properties

        public ICommand WeekBackCommand => _weekBackCommand ?? (_weekBackCommand = new RelayCommand(WeekBackExecuted, () => false));

        public ICommand WeekForwardCommand => _weekForwardCommand ?? (_weekForwardCommand = new RelayCommand(WeekForwardExecuted, () => false));

        public List<WeeklyLineItem> ProjectHours
        {
            get { return _projectHours; }
            set
            {
                _projectHours = value;
                OnPropertyChanged();
            }
        }

        public List<Holiday> Holidays
        {
            get { return _holidays; }
            set
            {
                _holidays = value;
                OnPropertyChanged();
            }
        }

        public DateTime SearchDate
        {
            get { return _searchDate; }
            set
            {
                if (_searchDate != value)
                {
                    _searchDate = value;
                    OnPropertyChanged();
                    GetProjectHours();
                }
            }
        }

        public DateTime ProjectedEndTime
        {
            get { return _projectedEndTime; }
            set
            {
                if (_projectedEndTime == value) return;
                _projectedEndTime = value;
                OnPropertyChanged();
            }
        }

        public bool ShowEndTime
        {
            get { return _showEndTime; }
            set
            {
                if (_showEndTime != value)
                {
                    _showEndTime = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion
    }
}
