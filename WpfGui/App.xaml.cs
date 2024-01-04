using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using AssimilationSoftware.Maroon.Mappers.Csv;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Model;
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
            // Note: WPF closes the application if a single window is created, shown, then closed before any other windows are created.
            // To work around this, we need to create the main window first, before the configuration window is shown.
            var view = new MainWindow();

            if (Settings.Default.UpgradeRequired)
            {
                Settings.Default.Upgrade();
                Settings.Default.UpgradeRequired = false;
                Settings.Default.Save();
            }

            if (!Settings.Default.Configured || !File.Exists(Environment.ExpandEnvironmentVariables(Settings.Default.TimeLogFileName)))
            {
                Settings.Default.TimeLogFileName = Environment.ExpandEnvironmentVariables(Settings.Default.TimeLogFileName);
                Settings.Default.HolidaysFile = Environment.ExpandEnvironmentVariables(Settings.Default.HolidaysFile);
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
                    Current.Shutdown();
                    return;
                }
            }

            var xph = new List<decimal>
            {
                Settings.Default.SunHours, Settings.Default.MonHours, Settings.Default.TueHours,
                Settings.Default.WedHours, Settings.Default.ThuHours, Settings.Default.FriHours,
                Settings.Default.SatHours
            };
            var xpwfh = new List<bool>
            {
                Settings.Default.SunWfh, Settings.Default.MonWfh, Settings.Default.TueWfh, Settings.Default.WedWfh, Settings.Default.ThuWfh, Settings.Default.FriWfh, Settings.Default.SatWfh
            };

            var timeLogDirectory = Path.GetDirectoryName(Settings.Default.TimeLogFileName);
            if (!Directory.Exists(timeLogDirectory))
            {
                // Prompt to create path.
                var createDir = MessageBox.Show($"The folder {timeLogDirectory} does not exist. Create it now?", "Folder does not exist",
                    MessageBoxButton.YesNo);
                if (createDir == MessageBoxResult.Yes && timeLogDirectory != null)
                {
                    Directory.CreateDirectory(timeLogDirectory);
                }
                else
                {
                    Current?.Shutdown();
                    return;
                }
            }

            var holidaysDirectory = Path.GetDirectoryName(Settings.Default.HolidaysFile);
            if (!Directory.Exists(holidaysDirectory))
            {
                var createDir = MessageBox.Show($"The folder {holidaysDirectory} does not exist. Create it now?", "Folder does not exist",
                    MessageBoxButton.YesNo);
                if (createDir == MessageBoxResult.Yes && timeLogDirectory != null)
                {
                    Directory.CreateDirectory(holidaysDirectory);
                }
                else
                {
                    Current.Shutdown();
                    return;
                }
            }

            var timeMapper = new TimeLogCsvMapper(Settings.Default.TimeLogFileName);
            var holidaysMapper = new HolidaysCsvMapper(Settings.Default.HolidaysFile);
            var workPatternMapper = new WorkPatternCsvMapper(Path.GetDirectoryName(Settings.Default.HolidaysFile));
            var expectedHoursService = new ExpectedHoursService(holidaysMapper, workPatternMapper);
            var repository = new MergeDiskRepository<TimeLogEntry>(timeMapper, timeLogDirectory);

            if (!File.Exists(Settings.Default.TimeLogFileName))
            {
                timeMapper.SaveAll(new List<TimeLogEntry>());
                timeMapper.LoadAll();
            }

            if (!File.Exists(Settings.Default.HolidaysFile))
            {
                holidaysMapper.SaveAll(new List<Holiday>());
                holidaysMapper.LoadAll();
            }

            // Set start time - either default to now or to the last used end time.
            if (Settings.Default.LastStart.DayOfYear != DateTime.Now.DayOfYear)
            {
                Settings.Default.LastStart = DateTime.Now;
            }

            var vm = new MainViewModel(repository, Settings.Default.LastStart, expectedHoursService);

            vm.Window = view;
            view.DataContext = vm;
            vm.WatchFolder = timeLogDirectory;

            view.ShowDialog();
        }

        public void OnQuit(object sender, ExitEventArgs e)
        {
            Settings.Default.Save();
        }
    }
}
