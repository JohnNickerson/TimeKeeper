using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using AssimilationSoftware.PimData.Mappers;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Wpf.Properties;
using AssimilationSoftware.TimeKeeper.Wpf.ViewModels;

namespace AssimilationSoftware.TimeKeeper.Wpf
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public void OnStartup(object sender, StartupEventArgs e)
        {
            if (!Settings.Default.Configured || !File.Exists(Settings.Default.TimeLogFileName))
            {
                var opts = new Options
                {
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
                    // Refused to set preferences. Either default or shut down.
                    Application.Current.Shutdown();
                }
            }

            var xph = new List<float>
            {
                Settings.Default.SunHours, Settings.Default.MonHours, Settings.Default.TueHours,
                Settings.Default.WedHours, Settings.Default.ThuHours, Settings.Default.FriHours,
                Settings.Default.SatHours
            };

            var vm = new MainViewModel(new TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName), DateTime.Today,
                new ExpectedHoursService(new HolidaysCsvMapper(Settings.Default.HolidaysFile), xph.ToArray()));

            // Set start time - either default to now or to the last used end time.
            if (Settings.Default.LastStart.DayOfYear != DateTime.Now.DayOfYear)
            {
                Settings.Default.LastStart = DateTime.Now;
            }

            vm.StartTime = Settings.Default.LastStart;
            var view = new MainWindow();
            vm.Window = view;
            view.DataContext = vm;

            view.Show();
        }

        public void OnQuit(object sender, ExitEventArgs e)
        {
            Wpf.Properties.Settings.Default.Save();
        }
    }
}
