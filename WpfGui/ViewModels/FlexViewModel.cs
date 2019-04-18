using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Reports;
using AssimilationSoftware.TimeKeeper.Wpf.Helpers;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class FlexViewModel : FlexReport
    {
        private ICommand _closeCommand;

        public FlexViewModel(ViewModel api) : base(api)
        {
        }

        public Window View { get; set; }

        public ICommand CloseCommand => _closeCommand ?? (_closeCommand = new RelayCommand(() => View.Close()));
    }
}
