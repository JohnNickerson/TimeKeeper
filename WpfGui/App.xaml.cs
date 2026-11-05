using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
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

            if (!Settings.Default.Configured || !Directory.Exists(Environment.ExpandEnvironmentVariables(Settings.Default.FilePath)))
            {
                Settings.Default.FilePath = Environment.ExpandEnvironmentVariables(Settings.Default.FilePath);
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

            var timeLogDirectory = Environment.ExpandEnvironmentVariables(Settings.Default.FilePath);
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
            // Create a list of time log mappers for external time logs, which will be used by the repository to load all time log entries.
            var extTimeLogMappers = new List<Maroon.Interfaces.IDataSource<TimeLogEntry>>();
            foreach (var extTimeLogFile in Directory.GetFiles(timeLogDirectory, "time-*.csv"))
            {
                if (!extTimeLogFile.Contains($"time-{Environment.MachineName}.csv"))
                {
                    extTimeLogMappers.Add(new Maroon.DataSources.Text.TimeLogCsvSource(extTimeLogFile));
                }
            }

            var holidaysDirectory = Environment.ExpandEnvironmentVariables(Settings.Default.FilePath);
            if (!Directory.Exists(holidaysDirectory))
            {
                var createDir = MessageBox.Show($"The folder {holidaysDirectory} does not exist. Create it now?", "Folder does not exist",
                    MessageBoxButton.YesNo);
                if (createDir == MessageBoxResult.Yes && holidaysDirectory != null)
                {
                    Directory.CreateDirectory(holidaysDirectory);
                }
                else
                {
                    Current.Shutdown();
                    return;
                }
            }
            // Create a list of mappers for external holidays, which will be used by the holidays repository to load all holidays.
            var extHolidaysMappers = new List<Maroon.Interfaces.IDataSource<Holiday>>();
            foreach (var extHolidayFile in Directory.GetFiles(holidaysDirectory, "holidays-*.csv"))
            {
                if (!extHolidayFile.Contains($"holidays-{Environment.MachineName}.csv"))
                {
                    extHolidaysMappers.Add(new HolidaysCsvMapper(extHolidayFile));
                }
            }
            var extWorkPatternsMappers = new List<Maroon.Interfaces.IDataSource<DefaultWorkPattern>>();
            foreach (var extWorkPatternsFile in Directory.GetFiles(Settings.Default.FilePath, "workPatterns-*.csv"))
            {
                if (!extWorkPatternsFile.Contains($"workPatterns-{Environment.MachineName}.csv"))
                {
                    extWorkPatternsMappers.Add(new WorkPatternCsvMapper(extWorkPatternsFile));
                }
            }

            var timeMapper = new Maroon.DataSources.Text.TimeLogCsvSource(Path.Combine(Settings.Default.FilePath, $"time-{Environment.MachineName}.csv"));
            var holidaysMapper = new HolidaysCsvMapper(Settings.Default.FilePath, $"holidays-{Environment.MachineName}.csv");
            var holidaysRepository = new OriginShardRepository<Holiday>(holidaysMapper, extHolidaysMappers.ToArray());
            var workPatternMapper = new WorkPatternCsvMapper(Settings.Default.FilePath, $"workPatterns-{Environment.MachineName}.csv");
            var workPatternRepository = new OriginShardRepository<DefaultWorkPattern>(workPatternMapper, extWorkPatternsMappers.ToArray());
            var expectedHoursService = new ExpectedHoursService(holidaysRepository, workPatternRepository);
            var repository = new OriginShardRepository<TimeLogEntry>(timeMapper, extTimeLogMappers.ToArray());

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
