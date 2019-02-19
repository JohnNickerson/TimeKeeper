using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Timers;
using System.Windows;
using System.Windows.Input;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Mappers.Csv;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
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
        private ICommand _copyTagsCommand;
        private ICommand _remainingTimeCommand;
        private ICommand _lastEndCommand;
        private ICommand _startNowCommand;
        private ICommand _showCalcCommand;
        private ICommand _flexTimeCommand;
        private ICommand _commitCommand;
        private bool? _endNow;
        private bool? _isPaused;

        #endregion

        #region Constructors
        public MainViewModel(IRepository<TimeLogEntry> mapper, DateTime midweek, IExpectedHoursService expectedHoursService) : base(mapper, midweek, expectedHoursService)
        {
            IsPaused = false;
            EndNow = true;

            var timer1 = new Timer(1000) { Enabled = true };
            timer1.Elapsed += timer1_Tick;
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
            var hours = new List<float> { Settings.Default.SunHours, Settings.Default.MonHours, Settings.Default.TueHours, Settings.Default.WedHours, Settings.Default.ThuHours, Settings.Default.FriHours, Settings.Default.SatHours };
            var xph = new ExpectedHoursService(new HolidaysCsvMapper(Settings.Default.HolidaysFile), hours.ToArray());

            _repository = new MergeDiskRepository<TimeLogEntry>(new TimeLogCsvMapper(Settings.Default.TimeLogFileName), Path.GetDirectoryName(Settings.Default.TimeLogFileName));
            _expectedHours = xph;
            Refresh();
        }

        private void CopyTagsExecuted()
        {
            var tags = GenerateTags(Client, Project);
            try
            {
                Clipboard.SetText(tags, TextDataFormat.Text);
            }
            catch (Exception x)
            {
                Trace.TraceError(x.Message);
                MessageBox.Show(tags, "Could not access clipboard");
            }
        }

        private string GenerateTags(string client, string project)
        {
            throw new NotImplementedException();
        }

        private void RemainingTimeExecuted()
        {
            Refresh();
            SetCurrentWorkProject(Project, true);
            DistributeOvertime(Project);

            // Show calculation results: daily time remaining, daily time remaining with flex time, weekly time remaining.
            //var result = new StringBuilder();
            //result.AppendLine($"Weekly Time Remaining:\t{GetRemainingTime().Verbalise()}");
            //result.AppendLine($"Daily Time Remaining:\t{GetRemainingTime(DateTime.Today.DayOfWeek).Verbalise()}");
            //result.AppendLine($"Finish Time Today:\t\t{GetProjectedEndTime(DateTime.Today.DayOfWeek):h:mm tt}");
            //MessageBox.Show(result.ToString(), "Remaining Time Summary");

            var remVm = new RemainingTimeViewModel(this);
            var remView = new RemainingTimeView { DataContext = remVm, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window };
            remView.Show();
        }

        private void LastEndExecuted()
        {
            Refresh();
            StartDateTime = LastEntryTime;
        }

        private void StartNowExecuted()
        {
            StartDateTime = DateTime.Now;
        }

        public void UpdateEndTimes()
        {
            if (EndNow.HasValue && EndNow.Value)
            {
                EndTime = DateTime.Now;
            }

            // Problem: Over time, this causes the gap between the times to lengthen.
            // TODO: Keep a list of start and finish times in memory, preserving gaps when the timer was paused. Save a separate interval for each one when saving.
            if (IsPaused.HasValue && IsPaused.Value)
            {
                StartTime = StartTime + new TimeSpan(0, 0, 1);
            }
        }

        /// <summary>
        /// Responds to the timer elapsed event.
        /// </summary>
        private void timer1_Tick(object sender, EventArgs e)
        {
            UpdateEndTimes();
        }

        private void ShowCalcExecuted()
        {
            var calc = new TimeCalculatorWindow();
            calc.Show();
        }

        private void ShowFlexTimeExecuted()
        {
            var flexWindow = new FlexTimeView { WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window };
            var flexVm = GetFlexReport(null, DateTime.Today);
            flexWindow.DataContext = flexVm;
            flexWindow.ShowDialog();
        }

        private void CommitExecuted()
        {
            ((MergeDiskRepository<TimeLogEntry>) _repository).CommitChanges();
        }

        private void SaveExecuted()
        {
            base.SaveEntry();
            EndNow = true;
        }
        #endregion

        #region Properties

        public Window Window { get; set; }

        public bool? EndNow
        {
            get => _endNow;
            set
            {
                if (_endNow == value) return;
                _endNow = value;
                OnPropertiesChanged(nameof(EndNow));
            }
        }

        public bool? IsPaused
        {
            get => _isPaused;
            set
            {
                if (_isPaused == value) return;
                _isPaused = value;
                OnPropertiesChanged(nameof(IsPaused));
            }
        }

        public string WindowTitle => "TimeKeeper " + Assembly.GetExecutingAssembly().GetName().Version;
        #endregion

        #region Commands

        public ICommand SaveCommand => _saveCommand ?? (_saveCommand = new RelayCommand(SaveExecuted));

        public ICommand PreferencesCommand => _preferencesCommand ?? (_preferencesCommand = new RelayCommand(EditPreferencesExecuted));

        public ICommand CloseCommand => _closeCommand ?? (_closeCommand = new RelayCommand(() => Window.Close()));

        public ICommand CopyTagsCommand => _copyTagsCommand ?? (_copyTagsCommand = new RelayCommand(CopyTagsExecuted));

        public ICommand RemainingTimeCommand => _remainingTimeCommand ?? (_remainingTimeCommand = new RelayCommand(RemainingTimeExecuted));

        public ICommand LastEndCommand => _lastEndCommand ?? (_lastEndCommand = new RelayCommand(LastEndExecuted));

        public ICommand StartNowCommand => _startNowCommand ?? (_startNowCommand = new RelayCommand(StartNowExecuted));

        public ICommand ShowCalcCommand => _showCalcCommand ?? (_showCalcCommand = new RelayCommand(ShowCalcExecuted));

        public ICommand FlexTimeCommand => _flexTimeCommand ?? (_flexTimeCommand = new RelayCommand(ShowFlexTimeExecuted));

        public ICommand CommitCommand => _commitCommand ?? (_commitCommand = new RelayCommand(CommitExecuted));

        #endregion
    }
}
