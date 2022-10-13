using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Common;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    internal class WeeklyViewModel : INotifyPropertyChanged
    {
        #region Fields
        private List<WeeklyLineItem> _projectHours = new List<WeeklyLineItem>();
        private DateTime _searchDate = DateTime.Today;
        private Core.ViewModel _api;
        private Core.DAL.HolidaysCsvMapper holmapper;
        private List<Holiday> _holidays;
        private DateTime _projectedEndTime;
        private bool _showEndTime;

        public event PropertyChangedEventHandler PropertyChanged;
        #endregion

        #region Methods
        public WeeklyViewModel(ViewModel api)
        {
            _api = api;
        }

        private void OnPropertyChanged([CallerMemberName] string propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        private void GetProjectHours()
        {
            // TODO: Possibly refactor into Core.ViewModel so it's not repeated.
            _api.Date = SearchDate;
            _api.LoadTime();

            _api.DistributeOvertime();

            var sunday = SearchDate.GoBackTo(DayOfWeek.Sunday);
            var saturday = SearchDate.GoForthTo(DayOfWeek.Saturday);

            var workHours = new List<WeeklyLineItem>();
            foreach (var project in _api.Projects)
            {
                var row = new WeeklyLineItem();
                if (_api.GetTotal(project).Ticks > 0)
                {
                    row.Project = project;
                    foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                    {
                        var entry = _api.GetTime(day, project);
                        row.SetHours(day, entry);
                    }
                    var projtotal = _api.GetTotal(project);
                    workHours.Add(row);
                }
            }

            var totalrow = new WeeklyLineItem();
            totalrow.Project = "Total";
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                var total = _api.GetTotal(day);
                totalrow.SetHours(day, total);
            }
            workHours.Add(totalrow);

            var remain = _api.GetRemainingTime();
            var remainrow = new WeeklyLineItem();
            remainrow.Project = "Remaining";
            var expectedRow = new WeeklyLineItem();
            expectedRow.Project = "Expected";
            var wfhRow = new WeeklyLineItem { Project = "WFH" };
            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                remainrow.SetHours(day, _api.GetRemainingTime(day));
                expectedRow.SetHours(day, _api.GetExpectedHours(day));
                // TODO: WFH row: wfhRow.SetHours(day, xpec.GetExpectedWfh(SearchDate, day) ? "WFH" : " ");
            }
            workHours.Add(expectedRow);
            workHours.Add(remainrow);
            //ProjectHours.Add(wfhRow);

            ProjectHours = workHours;

            // Write any holiday names that occur in this week.
            Holidays = _api.GetHolidays(sunday, saturday).OrderBy(m => m.Date).ToList();

            // Calculate end of day - final time plus remaining for the day.
            ShowEndTime = SearchDate.GoForthTo(DayOfWeek.Saturday) >= DateTime.Today && _api.GetRemainingTime(DateTime.Today.DayOfWeek).Ticks > 0 && _api.GetEndTime(DateTime.Today.DayOfWeek).HasValue;

            // Last time + time remaining + flex time debt (if applicable).
            ProjectedEndTime = _api.GetProjectedEndTime(DateTime.Today.DayOfWeek);
        }
        #endregion

        #region Properties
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
