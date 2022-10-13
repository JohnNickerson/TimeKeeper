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
        private decimal _sundayHours;
        private decimal _mondayHours;
        private decimal _tuesdayHours;
        private decimal _wednesdayHours;
        private decimal _thursdayHours;
        private decimal _fridayHours;
        private decimal _saturdayHours;

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        internal void SetHours(DayOfWeek day, TimeSpan entry)
        {
            switch (day)
            {
                case DayOfWeek.Sunday:
                    SundayHours = (decimal)entry.TotalHours;
                    break;
                case DayOfWeek.Monday:
                    MondayHours = (decimal)entry.TotalHours;
                    break;
                case DayOfWeek.Tuesday:
                    TuesdayHours = (decimal)entry.TotalHours;
                    break;
                case DayOfWeek.Wednesday:
                    WednesdayHours = (decimal)entry.TotalHours;
                    break;
                case DayOfWeek.Thursday:
                    ThursdayHours = (decimal)entry.TotalHours;
                    break;
                case DayOfWeek.Friday:
                    FridayHours = (decimal)entry.TotalHours;
                    break;
                case DayOfWeek.Saturday:
                    SaturdayHours = (decimal)entry.TotalHours;
                    break;
            }
        }

        public decimal SundayHours { get { return _sundayHours; } set { if (value != _sundayHours) { _sundayHours = value; OnPropertyChanged(); } } }
        public decimal MondayHours { get { return _mondayHours; } set { if (value != _mondayHours) { _mondayHours = value; OnPropertyChanged(); } } }
        public decimal TuesdayHours { get { return _tuesdayHours; } set { if (value != _tuesdayHours) { _tuesdayHours = value; OnPropertyChanged(); } } }
        public decimal WednesdayHours { get { return _wednesdayHours; } set { if (value != _wednesdayHours) { _wednesdayHours = value; OnPropertyChanged(); } } }
        public decimal ThursdayHours { get { return _thursdayHours; } set { if (value != _thursdayHours) { _thursdayHours = value; OnPropertyChanged(); } } }
        public decimal FridayHours { get { return _fridayHours; } set { if (value != _fridayHours) { _fridayHours = value; OnPropertyChanged(); } } }
        public decimal SaturdayHours { get { return _saturdayHours; } set { if (value != _saturdayHours) { _saturdayHours = value; OnPropertyChanged(); } } }
        public string Project { get; set; }
        public decimal TotalHours
        {
            get
            {
                return _sundayHours + _mondayHours + _tuesdayHours + _wednesdayHours + _thursdayHours + _fridayHours + _saturdayHours;
            }
        }
    }
}
