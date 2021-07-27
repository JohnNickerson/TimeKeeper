using AssimilationSoftware.TimeKeeper.Wpf.Helpers;
using AssimilationSoftware.TimeKeeper.Wpf.Views;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class AddHolidayViewModel : INotifyPropertyChanged
    {
        private RelayCommand _cancelCommand;
        private readonly AddHolidayView _window;
        private RelayCommand _okCommand;
        private DateTime _startDate;
        private DateTime? _endDate;
        private string _name;
        private double _workHours;
        private readonly Core.ViewModel _api;
        private bool _useEndDate;
        private bool _workedFromHome;

        public event PropertyChangedEventHandler PropertyChanged;

        public AddHolidayViewModel(AddHolidayView window, Core.ViewModel api)
        {
            _window = window;
            _api = api;
            _startDate = DateTime.Today;
            _endDate = DateTime.Today;
        }

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void CancelExecuted()
        {
            _window.Close();
        }

        public void OkExecuted()
        {
            if (_useEndDate)
            {
                for (var d = StartDate.Date; d <= (EndDate ?? StartDate.Date); d = d.AddDays(1))
                {
                    // Avoid adding two holidays for the same day.
                    if (_api.GetExpectedHours(d, d).TotalHours > 0)
                    {
                        _api.AddHoliday(Name, d, WorkHours, WorkedFromHome);
                    }
                }
            }
            else
            {
                if (_api.GetExpectedHours(StartDate.Date, StartDate.Date).TotalHours > 0)
                {
                    _api.AddHoliday(Name, StartDate.Date, WorkHours, WorkedFromHome);
                }
            }
            _window.Close();
        }

        public RelayCommand CancelCommand { get => _cancelCommand ?? (_cancelCommand = new RelayCommand(CancelExecuted)); set => _cancelCommand = value; }
        public RelayCommand OkCommand { get => _okCommand ?? (_okCommand = new RelayCommand(OkExecuted)); set => _okCommand = value; }
        public DateTime StartDate
        {
            get => _startDate;
            set
            {
                _startDate = value;
                OnPropertyChanged();
            }
        }
        public DateTime? EndDate
        {
            get => _endDate;
            set
            {
                _endDate = value;
                if (_endDate != null) UseEndDate = true;
                OnPropertyChanged();
            }
        }

        public bool UseEndDate
        {
            get => _useEndDate;
            set
            {
                if (_useEndDate == value) return;
                _useEndDate = value;
                if (!value) EndDate = null;
                OnPropertyChanged();
            }
        }
        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged();
            }
        }
        public double WorkHours
        {
            get => _workHours;
            set
            {
                _workHours = value;
                OnPropertyChanged();
            }
        }

        public bool WorkedFromHome
        {
            get => _workedFromHome;
            set
            {
                if (_workedFromHome == value) return;
                _workedFromHome = value;
                if (_workedFromHome)
                {
                    if (string.IsNullOrWhiteSpace(Name))
                    {
                        Name = "WFH";
                    }

                    if (WorkHours == 0)
                    {
                        WorkHours = _api.GetExpectedHours(StartDate, StartDate).TotalHours;
                    }
                }
                else
                {
                    if (Name.Equals("WFH", StringComparison.CurrentCultureIgnoreCase))
                    {
                        Name = "";
                    }

                    if (Math.Abs(WorkHours - _api.GetExpectedHours(StartDate, StartDate).TotalHours) < 0.001)
                    {
                        WorkHours = 0;
                    }
                }
                OnPropertyChanged();
            }
        }

    }
}
