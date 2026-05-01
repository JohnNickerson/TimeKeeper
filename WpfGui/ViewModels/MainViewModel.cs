using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Timers;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AssimilationSoftware.Maroon.Interfaces;
using AssimilationSoftware.Maroon.Model;
using AssimilationSoftware.Maroon.Repositories;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.Annotations;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Core.Interfaces;
using AssimilationSoftware.TimeKeeper.Core.Model;
using AssimilationSoftware.TimeKeeper.Wpf.Helpers;
using AssimilationSoftware.TimeKeeper.Wpf.Properties;
using AssimilationSoftware.TimeKeeper.Wpf.Views;
using Humanizer;

namespace AssimilationSoftware.TimeKeeper.Wpf.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        #region Fields

        private ViewModel _api;
        private readonly IRepository<TimeLogEntry> _repository;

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
        private ICommand _reloadCommand;
        private ICommand _weeklyViewCommand;
        private RelayCommand _searchProjectsCommand;
        private RelayCommand _addHolidayCommand;
        private bool? _endNow;
        private bool? _isPaused;
        private DateTime _currentDate;
        private DateTime _startTime;
        private DateTime _endTime;
        private bool _billable = true;
        private string _note;
        private string _client;
        private string _project;
        private Dispatcher _dispatcher;
        private RemainingTimeView _remainingTimeView;
        private const int CommitLimit = 15;
        private string _statusMessage;
        private int _pendingCount;
        private FileSystemWatcher _fileWatcher;

        public event PropertyChangedEventHandler? PropertyChanged;

        #endregion

        #region Constructors
        public MainViewModel(IRepository<TimeLogEntry> mapper, DateTime midweek, IExpectedHoursService expectedHoursService)
        {
            _api = new ViewModel(mapper, midweek, expectedHoursService);
            _repository = mapper;
            _dispatcher = Dispatcher.CurrentDispatcher;
            IsPaused = false;
            EndNow = true;

            var timer1 = new System.Timers.Timer(1000) { Enabled = true };
            timer1.Elapsed += UpdateEndTimes;

            // Set defaults.
            Date = midweek;
            StartTime = midweek;

            UpdateHistories();
            CheckForCommit();

            RemainingTime = new RemainingTimeViewModel(_api, this);
            RemainingTime.EndOfDay += EndOfDayAlert;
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
                Settings.Reload();
            }

            // Apply configuration.
            var holidaysMapper = new OriginShardRepository<Holiday>(new HolidaysCsvMapper(Settings.Default.FilePath));
            var workPatternsMapper = new OriginShardRepository<DefaultWorkPattern>(new WorkPatternCsvMapper(Settings.Default.FilePath));
            var xph = new ExpectedHoursService(holidaysMapper, workPatternsMapper);

            _api = new ViewModel(new OriginShardRepository<TimeLogEntry>(new Maroon.DataSources.Text.TimeLogCsvSource(Settings.Default.FilePath)), DateTime.Now, xph);
            _api.Refresh();
            UpdateHistories();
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
            var tagstring = new StringBuilder();
            tagstring.AppendFormat("#{0} ", client.Replace(" ", ""));
            foreach (var otherpart in project.Replace("[", "").Split(']', ':', '-'))
            {
                tagstring.AppendFormat("#{0} ", otherpart.Replace(" ", string.Empty));
            }
            return tagstring.ToString().ToLower().Trim();
        }

        private void RemainingTimeExecuted()
        {
            _api.Refresh();
            RemainingTime.Refresh(this, new ElapsedEventArgs(DateTime.Now));
            _remainingTimeView = new RemainingTimeView { DataContext = RemainingTime, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window };
            RemainingTime.Window = _remainingTimeView;
            _remainingTimeView.Show();
        }

        private void LastEndExecuted()
        {
            _api.Refresh();
            StartTime = _api.GetLastEntryTime();
            Date = StartTime;
        }

        private void StartNowExecuted()
        {
            StartTime = DateTime.Now;
            Date = StartTime;
            RemainingTime.IsDayFinished = false;
        }

        /// <summary>
        /// Responds to the timer elapsed event.
        /// </summary>
        private void UpdateEndTimes(object sender, EventArgs e)
        {
            if (DateTime.Today != StartTime.Date)
            {
                RemainingTime.IsDayFinished = false;
            }
            if (EndNow.HasValue && EndNow.Value)
            {
                EndTime = DateTime.Now;
            }

            // Problem: Over time, this causes the gap between the times to lengthen.
            // TODO: Keep a list of start and finish times in memory, preserving gaps when the timer was paused. Save a separate interval for each one when saving.
            // Quicker: Keep a timestamp of when paused, then set StartTime to ... something. TBA.
            if (IsPaused.HasValue && IsPaused.Value)
            {
                StartTime = StartTime + new TimeSpan(0, 0, 1);
            }
        }

        private void ShowCalcExecuted()
        {
            var calc = new TimeCalculatorWindow();
            var calcVm = new TimeCalculatorViewModel();
            calc.DataContext = calcVm;
            calc.Show();
        }

        private void ShowFlexTimeExecuted()
        {
            var flexWindow = new FlexTimeView { WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window };
            var flexReport = _api.GetFlexReport(Settings.Default.FlexStartDate, DateTime.Today);
            // Can't cast directly to FlexViewModel, and I don't want Windows references in the Core project. This works to add the View reference and Close command.
            var flexVm = new FlexViewModel(_api)
            {
                View = flexWindow,
                FlexTimes = flexReport.FlexTimes,
                StartDate = flexReport.StartDate
            };
            flexWindow.DataContext = flexVm;
            flexWindow.ShowDialog();
        }

        private void CommitExecuted()
        {
            var commitCount = _api.CommitChanges();
            StatusMessage = "change".ToQuantity(commitCount) + " committed";
            if (commitCount == 0)
            {
                CheckForCommit();
            }
            else
            {
                PendingCount = 0;
            }
        }

        private bool CanSave()
        {
            return !string.IsNullOrWhiteSpace(Note);
        }

        private void SaveExecuted()
        {
            // Confirm if saving for a day other than today.
            if (Date.Date != DateTime.Today.Date)
            {
                var result = MessageBox.Show("You are saving an interval for a day other than today. Is that correct?", "Non-current date", MessageBoxButton.YesNo);
                if (result == MessageBoxResult.No) return;
            }
            _api.SaveEntry(new TimeLogEntry
            {
                Project = Project,
                StartTime = new DateTime(Date.Year, Date.Month, Date.Day, StartTime.Hour, StartTime.Minute, StartTime.Second),
                EndTime = new DateTime(Date.Year, Date.Month, Date.Day, EndTime.Hour, EndTime.Minute, EndTime.Second),
                RevisionGuid = Guid.NewGuid(),
                ID = Guid.NewGuid(),
                Billable = Billable,
                Client = Client,
                Note = Note,
                LastModified = DateTime.Now,
                PrevRevision = null,
                IsDeleted = false
            });
            StartTime = EndTime;
            EndNow = true;
            Note = string.Empty;
            StatusMessage = string.Empty;
            UpdateHistories();
        }

        private void UpdateHistories(object? sender = null, FileSystemEventArgs? e = null)
        {
            ProjectHistory = _api.GetProjectHistory(_api.HistoryLength);
            ClientHistory = _api.GetClientHistory(_api.HistoryLength);
            NoteHistory = _api.GetNoteHistory(_api.HistoryLength);
            RemainingTime?.FullRefresh(sender, new ElapsedEventArgs(DateTime.Now));
            OnPropertyChanged(nameof(ProjectHistory));
            OnPropertyChanged(nameof(ClientHistory));
            OnPropertyChanged(nameof(NoteHistory));
        }

        [NotifyPropertyChangedInvocator]
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

            // Calculated/dependent properties
            if (propertyName == nameof(StartTime) || propertyName == nameof(EndTime))
            {
                OnPropertyChanged(nameof(Interval));
            }

            if (propertyName == nameof(StatusMessage))
            {
                OnPropertyChanged(nameof(HasStatusMessage));
            }

            if (propertyName == nameof(PendingCount))
            {
                OnPropertyChanged(nameof(ShouldCommit));
            }
        }

        public void CheckForCommit()
        {
            PendingCount = _repository.FindObsoleteRevisionIds().Count();
            if (PendingCount > CommitLimit)
            {
                StatusMessage = $"{PendingCount} changes are pending";
            }
        }

        private void EndOfDayAlert(object sender, EventArgs e)
        {
            // Flash the window if today's remaining time just reached zero.
            _dispatcher.Invoke(() =>
            {
                var flasher = new FlashWindowHelper(Application.Current);
                flasher.FlashApplicationWindow();
            });
        }

        private void SearchProjectsExecuted()
        {
            // Show a project search window. Copy the result back to the main window.
            var searchWindow = new SearchProjectsView { WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window };
            var searchVm = new SearchProjectsViewModel(_api)
            {
                View = searchWindow
            };
            searchWindow.DataContext = searchVm;
            searchWindow.ShowDialog();
            if (searchVm.Result)
            {
                Project = searchVm.SelectedProject;
            }
        }

        private void AddHolidayExecuted()
        {
            var holidayWindow = new AddHolidayView { WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window };
            var holidayVm = new AddHolidayViewModel(holidayWindow, _api);
            holidayWindow.DataContext = holidayVm;
            holidayWindow.ShowDialog();
        }

        private void OpenWeeklyView()
        {
            var wvm = new WeeklyViewModel(_api);
            var view = new WeeklyView
            {
                DataContext = wvm
            };
            view.ShowDialog();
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
                OnPropertyChanged(nameof(EndNow));
            }
        }

        public bool? IsPaused
        {
            get => _isPaused;
            set
            {
                if (_isPaused == value) return;
                _isPaused = value;
                OnPropertyChanged(nameof(IsPaused));
            }
        }

        // TODO: Use string format in binding.
        public string WindowTitle => "TimeKeeper " + Assembly.GetExecutingAssembly().GetName().Version;

        public DateTime Date
        {
            get => _currentDate;
            set
            {
                if (_currentDate == value) return;
                _currentDate = value;
                OnPropertyChanged(nameof(Date));
            }
        }

        public DateTime StartTime
        {
            get => _startTime;
            set
            {
                if (_startTime == value) return;
                _startTime = value;
                OnPropertyChanged(nameof(StartTime));
                Settings.Default.LastStart = value;
                Settings.Default.Save();
            }
        }

        public DateTime EndTime
        {
            get => _endTime;
            set
            {
                if (_endTime == value) return;
                _endTime = value;
                OnPropertyChanged(nameof(EndTime));
            }
        }

        public TimeSpan Interval => EndTime - StartTime;

        public string Project
        {
            get => _project;
            set
            {
                if (_project == value) return;
                _project = value;
                OnPropertyChanged(nameof(Project));
                Client = _api.GetClientForProject(value) ?? Client;
            }
        }

        public string Client
        {
            get => _client;
            set
            {
                if (_client == value) return;
                _client = value;
                OnPropertyChanged(nameof(Client));
            }
        }

        public string Note
        {
            get => _note;
            set
            {
                if (_note == value) return;
                _note = value;
                OnPropertyChanged(nameof(Note));
                Project = _api.GetProjectForNote(value) ?? Project;
            }
        }

        public bool Billable
        {
            get => _billable;
            set
            {
                if (_billable == value) return;
                _billable = value;
                OnPropertyChanged(nameof(Billable));
            }
        }

        public RemainingTimeViewModel RemainingTime { get; }

        public List<string> NoteHistory { get; set; }

        public List<string> ClientHistory { get; set; }

        public List<string> ProjectHistory { get; set; }

        public string StatusMessage
        {
            get
            {
                return _statusMessage;
            }
            set
            {
                if (_statusMessage == value) return;
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public bool HasStatusMessage => !string.IsNullOrWhiteSpace(_statusMessage);

        public int PendingCount
        {
            get => _pendingCount;
            set
            {
                if (_pendingCount == value) return;
                _pendingCount = value;
                OnPropertyChanged();
            }
        }

        public bool ShouldCommit => PendingCount >= CommitLimit;

        public string WatchFolder
        {
            set
            {
                _fileWatcher = new FileSystemWatcher(value, "*.xml");
                _fileWatcher.NotifyFilter = NotifyFilters.LastWrite;
                _fileWatcher.Deleted += UpdateHistories;
                _fileWatcher.Created += UpdateHistories;
                _fileWatcher.EnableRaisingEvents = true;
            }
        }

        #endregion

        #region Commands

        public ICommand SaveCommand => _saveCommand ?? (_saveCommand = new RelayCommand(SaveExecuted, CanSave));

        public ICommand PreferencesCommand => _preferencesCommand ?? (_preferencesCommand = new RelayCommand(EditPreferencesExecuted));

        public ICommand CloseCommand => _closeCommand ?? (_closeCommand = new RelayCommand(() => Window.Close()));

        public ICommand CopyTagsCommand => _copyTagsCommand ?? (_copyTagsCommand = new RelayCommand(CopyTagsExecuted));

        public ICommand RemainingTimeCommand => _remainingTimeCommand ?? (_remainingTimeCommand = new RelayCommand(RemainingTimeExecuted));

        public ICommand LastEndCommand => _lastEndCommand ?? (_lastEndCommand = new RelayCommand(LastEndExecuted));

        public ICommand StartNowCommand => _startNowCommand ?? (_startNowCommand = new RelayCommand(StartNowExecuted));

        public ICommand ShowCalcCommand => _showCalcCommand ?? (_showCalcCommand = new RelayCommand(ShowCalcExecuted));

        public ICommand FlexTimeCommand => _flexTimeCommand ?? (_flexTimeCommand = new RelayCommand(ShowFlexTimeExecuted));

        public ICommand CommitCommand => _commitCommand ?? (_commitCommand = new RelayCommand(CommitExecuted));

        public ICommand SearchProjectsCommand => _searchProjectsCommand ?? (_searchProjectsCommand = new RelayCommand(SearchProjectsExecuted));

        public ICommand AddHolidayCommand => _addHolidayCommand ?? (_addHolidayCommand = new RelayCommand(AddHolidayExecuted));

        public ICommand ReloadCommand => _reloadCommand ?? (_reloadCommand = new RelayCommand(() => UpdateHistories()));

        public ICommand WeeklyViewCommand => _weeklyViewCommand ?? (_weeklyViewCommand = new RelayCommand(OpenWeeklyView));

        #endregion
    }
}
