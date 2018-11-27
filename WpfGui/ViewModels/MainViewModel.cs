using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using AssimilationSoftware.PimData.Interfaces;
using AssimilationSoftware.PimData.Mappers;
using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Wpf.Helpers;
using AssimilationSoftware.TimeKeeper.Wpf.Properties;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class MainViewModel : ViewModel
    {
        #region Fields
        private ICommand _saveCommand;
        private ICommand _preferencesCommand;
        private ICommand _closeCommand;

        #endregion

        #region Constructors
        public MainViewModel(IPimDataMapper<TimeLogEntry> mapper, DateTime midweek, IExpectedHoursService expectedHoursService, params float[] dailyHours) : base(mapper, midweek, expectedHoursService)
        {
        }
        #endregion

        #region Methods

        private void EditPreferencesExecuted()
        {
            // Configure.
            var opts = new Options
            {
                Owner = Window,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                DataContext = Settings.Default
            };
            var result = opts.ShowDialog();

            if (result ?? false)
            {
                Settings.Default.Configured = true;
                Settings.Default.Save();
            }
            else
            {
                Settings.Default.Reload();
            }

            // Apply configuration.
            var hours = new List<float>();
            foreach (var d in Settings.Default.Hours)
            {
                hours.Add(float.Parse(d));
            }
            var xph = new ExpectedHoursService(new HolidaysCsvMapper(Settings.Default.HolidaysFile), hours.ToArray());

            _mapper = new TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName);
            _expectedHours = xph;
            Refresh();
        }

        public Window Window { get; set; }

        #endregion

        #region Properties

        #endregion

        #region Commands

        public ICommand SaveCommand => _saveCommand ?? (_saveCommand = new RelayCommand(SaveEntry));

        public ICommand PreferencesCommand => _preferencesCommand ?? (_preferencesCommand = new RelayCommand(EditPreferencesExecuted));

        public ICommand CloseCommand => _closeCommand ?? (_closeCommand = new RelayCommand(() => Window.Close()));

        #endregion
    }
}
