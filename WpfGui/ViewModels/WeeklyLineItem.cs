using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    internal class WeeklyLineItem : INotifyPropertyChanged
    {
        public WeeklyLineItem(string project = "")
        {
            Project = project;
        }

        private decimal _sundayHours;
        private decimal _mondayHours;
        private decimal _tuesdayHours;
        private decimal _wednesdayHours;
        private decimal _thursdayHours;
        private decimal _fridayHours;
        private decimal _saturdayHours;
        private string? _sundayNote;
        private string? _mondayNote;
        private string? _tuesdayNote;
        private string? _wednesdayNote;
        private string? _thursdayNote;
        private string? _fridayNote;
        private string? _saturdayNote;
        private string _timeFormat = "0.00;-0.00;---";

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        internal void SetHours(DayOfWeek day, TimeSpan entry)
        {
            switch (day)
            {
                case DayOfWeek.Sunday:
                    SundayHours = Decimal.Round((decimal)entry.TotalHours, 2);
                    break;
                case DayOfWeek.Monday:
                    MondayHours = Decimal.Round((decimal)entry.TotalHours, 2);
                    break;
                case DayOfWeek.Tuesday:
                    TuesdayHours = Decimal.Round((decimal)entry.TotalHours, 2);
                    break;
                case DayOfWeek.Wednesday:
                    WednesdayHours = Decimal.Round((decimal)entry.TotalHours, 2);
                    break;
                case DayOfWeek.Thursday:
                    ThursdayHours = Decimal.Round((decimal)entry.TotalHours, 2);
                    break;
                case DayOfWeek.Friday:
                    FridayHours = Decimal.Round((decimal)entry.TotalHours, 2);
                    break;
                case DayOfWeek.Saturday:
                    SaturdayHours = Decimal.Round((decimal)entry.TotalHours, 2);
                    break;
            }
        }

        internal void SetNote(DayOfWeek day, string note)
        {
            switch (day)
            {
                case DayOfWeek.Sunday:
                    SundayNote = note;
                    break;
                case DayOfWeek.Monday:
                    MondayNote = note;
                    break;
                case DayOfWeek.Tuesday:
                    TuesdayNote = note;
                    break;
                case DayOfWeek.Wednesday:
                    WednesdayNote = note;
                    break;
                case DayOfWeek.Thursday:
                    ThursdayNote = note;
                    break;
                case DayOfWeek.Friday:
                    FridayNote = note;
                    break;
                case DayOfWeek.Saturday:
                    SaturdayNote = note;
                    break;
            }
        }

        public decimal SundayHours
        {
            get { return _sundayHours; }
            set
            {
                if (value != _sundayHours)
                {
                    _sundayHours = value;
                    OnPropertyChanged();
                }
            }
        }
        public decimal MondayHours
        {
            get { return _mondayHours; }
            set
            {
                if (value != _mondayHours)
                {
                    _mondayHours = value;
                    OnPropertyChanged();
                }
            }
        }
        public decimal TuesdayHours
        {
            get { return _tuesdayHours; }
            set
            {
                if (value != _tuesdayHours)
                {
                    _tuesdayHours = value;
                    OnPropertyChanged();
                }
            }
        }
        public decimal WednesdayHours
        {
            get { return _wednesdayHours; }
            set
            {
                if (value != _wednesdayHours)
                {
                    _wednesdayHours = value;
                    OnPropertyChanged();
                }
            }
        }
        public decimal ThursdayHours
        {
            get { return _thursdayHours; }
            set
            {
                if (value != _thursdayHours)
                {
                    _thursdayHours = value;
                    OnPropertyChanged();
                }
            }
        }
        public decimal FridayHours
        {
            get { return _fridayHours; }
            set
            {
                if (value != _fridayHours)
                {
                    _fridayHours = value;
                    OnPropertyChanged();
                }
            }
        }
        public decimal SaturdayHours
        {
            get { return _saturdayHours; }
            set
            {
                if (value != _saturdayHours)
                {
                    _saturdayHours = value;
                    OnPropertyChanged();
                }
            }
        }

        public string? SundayNote
        {
            get { return _sundayNote; }
            set
            {
                if (value != _sundayNote)
                {
                    _sundayNote = value;
                    OnPropertyChanged();
                }
            }
        }
        public string? MondayNote
        {
            get { return _mondayNote; }
            set
            {
                if (value != _mondayNote)
                {
                    _mondayNote = value;
                    OnPropertyChanged();
                }
            }
        }
        public string? TuesdayNote
        {
            get { return _tuesdayNote; }
            set
            {
                if (value != _tuesdayNote)
                {
                    _tuesdayNote = value;
                    OnPropertyChanged();
                }
            }
        }
        public string? WednesdayNote
        {
            get { return _wednesdayNote; }
            set
            {
                if (value != _wednesdayNote)
                {
                    _wednesdayNote = value;
                    OnPropertyChanged();
                }
            }
        }
        public string? ThursdayNote
        {
            get { return _thursdayNote; }
            set
            {
                if (value != _thursdayNote)
                {
                    _thursdayNote = value;
                    OnPropertyChanged();
                }
            }
        }
        public string? FridayNote
        {
            get { return _fridayNote; }
            set
            {
                if (value != _fridayNote)
                {
                    _fridayNote = value;
                    OnPropertyChanged();
                }
            }
        }
        public string? SaturdayNote
        {
            get { return _saturdayNote; }
            set
            {
                if (value != _saturdayNote)
                {
                    _saturdayNote = value;
                    OnPropertyChanged();
                }
            }
        }

        public string SundayDisplay =>
            string.IsNullOrEmpty(_sundayNote) ? _sundayHours.ToString(_timeFormat) : _sundayNote;
        public string MondayDisplay =>
            string.IsNullOrEmpty(_mondayNote) ? _mondayHours.ToString(_timeFormat) : _mondayNote;
        public string TuesdayDisplay =>
            string.IsNullOrEmpty(_tuesdayNote) ? _tuesdayHours.ToString(_timeFormat) : _tuesdayNote;
        public string WednesdayDisplay =>
            string.IsNullOrEmpty(_wednesdayNote) ? _wednesdayHours.ToString(_timeFormat) : _wednesdayNote;
        public string ThursdayDisplay =>
            string.IsNullOrEmpty(_thursdayNote) ? _thursdayHours.ToString(_timeFormat) : _thursdayNote;
        public string FridayDisplay =>
            string.IsNullOrEmpty(_fridayNote) ? _fridayHours.ToString(_timeFormat) : _fridayNote;
        public string SaturdayDisplay =>
            string.IsNullOrEmpty(_saturdayNote) ? _saturdayHours.ToString(_timeFormat) : _saturdayNote;

        public string Project { get; set; }
        public decimal TotalHours
        {
            get
            {
                return _sundayHours
                    + _mondayHours
                    + _tuesdayHours
                    + _wednesdayHours
                    + _thursdayHours
                    + _fridayHours
                    + _saturdayHours;
            }
        }
    }
}
