using AssimilationSoftware.TimeKeeper.Wpf.Helpers;
using AssimilationSoftware.TimeKeeper.Wpf.Views;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    [Obsolete("Integrate into RemainingTimeViewModel")]
    internal class OvertimeViewModel : INotifyPropertyChanged
    {
        private RelayCommand _cancelCommand;
        private readonly OvertimeView _window;
        private RelayCommand _okCommand;
        private readonly RemainingTimeViewModel _rtVm;
        private decimal _OvertimeMinutes;

        public event PropertyChangedEventHandler PropertyChanged;

        public OvertimeViewModel(OvertimeView window, RemainingTimeViewModel api)
        {
            _window = window;
            _rtVm = api;
            _OvertimeMinutes = _rtVm.DailyOvertimeSeconds / 60;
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
            _rtVm.DailyOvertimeSeconds = OvertimeMinutes * 60;
            _window.Close();
        }

        public decimal OvertimeMinutes
        {
            get => _OvertimeMinutes;
            set
            {
                _OvertimeMinutes = value;
                OnPropertyChanged();
            }
        }
        public RelayCommand CancelCommand { get => _cancelCommand ?? (_cancelCommand = new RelayCommand(CancelExecuted)); set => _cancelCommand = value; }
        public RelayCommand OkCommand { get => _okCommand ?? (_okCommand = new RelayCommand(OkExecuted)); set => _okCommand = value; }
    }
}
