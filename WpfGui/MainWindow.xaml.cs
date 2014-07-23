using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AssimilationSoftware.PimData;
using AssimilationSoftware.TimeKeeper.Properties;
using System.Diagnostics;
using System.Reflection;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.PimData.Mappers;

namespace AssimilationSoftware.TimeKeeper
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        #region Fields
        /// <summary>
        /// Timer to update start and finish times.
        /// </summary>
        private System.Timers.Timer _timer1;

        private TimeSpan _timeWindow = new TimeSpan(14, 0, 0, 0);
        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new TimeKeeper window.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            this.UpdateLayout();

            if (!Settings.Default.Configured || !File.Exists(Settings.Default.TimeLogFileName))
            {
                EditPrefsCommandHandler(null, null);
            }
            else
            {
                DataContext = new ViewModel(new TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName));
            }

            this.Left = Settings.Default.WindowLocation.X;
            this.Top = Settings.Default.WindowLocation.Y;
            this.Width = Settings.Default.WindowSize.Width;
            // Window height is determined by contents.
            //this.Height = Settings.Default.WindowSize.Height;
            this.Title += string.Format(" {0}", Assembly.GetExecutingAssembly().GetName().Version);

            // Set start time - either default to now or to the last used end time.
            if (Settings.Default.LastStart.DayOfYear != DateTime.Now.DayOfYear)
            {
                Settings.Default.LastStart = DateTime.Now;
            }
            DataModel.StartTime = Settings.Default.LastStart;
            
            _timer1 = new System.Timers.Timer(1000);
            _timer1.Enabled = true;
            _timer1.Elapsed += new System.Timers.ElapsedEventHandler(timer1_Tick);
        }
        #endregion

        #region Methods
        /// <summary>
        /// Updates the start time to be the current time.
        /// </summary>
        private void startNow_Click(object sender, RoutedEventArgs e)
        {
            DataModel.StartDateTime = DateTime.Now;
        }

        /// <summary>
        /// Saves an entry with the current values.
        /// </summary>
        private void SaveCommandHandler(object sender, RoutedEventArgs e)
        {
            DateTime starttime = DataModel.StartTime;
            DateTime endtime = DataModel.EndTime;

            //Save entry
            //SaveEntry(starttime, lasttime, clientbox.Text, ticketbox.Text, notebox.Text, billable.IsChecked.Value);
            DataModel.SaveEntry();

            // New start time becomes old end time.
            DataModel.StartTime = DataModel.EndTime;

            // Re-enable the "Now" button.
            endNowButton.IsChecked = true;

            // Refresh the in-memory collection.
            DataModel.Refresh();

            Settings.Default.LastStart = endtime;

            DataModel.Note = string.Empty;
        }

        /// <summary>
        /// Responds to the timer elapsed event.
        /// </summary>
        private void timer1_Tick(object sender, EventArgs e)
        {
            if (this.Dispatcher.Thread == System.Threading.Thread.CurrentThread)
            {
                if (endNowButton.IsChecked.Value)
                {
                    ((ViewModel)this.DataContext).EndTime = DateTime.Now;
                }
                if (pausebutton.IsChecked.Value)
                {
                    ((ViewModel)this.DataContext).StartTime = ((ViewModel)this.DataContext).StartTime + new TimeSpan(0, 0, 1);
                }
            }
            else
            {
                this.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Normal, new EventHandler<EventArgs>(timer1_Tick), sender, new object[] { e });
            }
        }

        /// <summary>
        /// Updates the timer Enabled status to match the "end now" checkbox.
        /// </summary>
        private void UpdateTimerStatus(object sender, EventArgs e)
        {
            _timer1.Enabled = endNowButton.IsChecked.Value;
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Settings.Default.WindowSize = new System.Drawing.Size((int)e.NewSize.Width, (int)e.NewSize.Height);
        }

        private void Window_LocationChanged(object sender, EventArgs e)
        {
            Settings.Default.WindowLocation = new System.Drawing.Point((int)this.Left, (int)this.Top);
        }

        /// <summary>
        /// Gets the last recorded time from the log.
        /// </summary>
        private void lastButton_Click(object sender, RoutedEventArgs e)
        {
            DataModel.Refresh();
            DataModel.StartDateTime = DataModel.LastEntryTime;
        }

        private void EditPrefsCommandHandler(object sender, RoutedEventArgs e)
        {
            // Configure.
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
            dlg.FileName = "time"; // Default file name
            dlg.DefaultExt = ".csv"; // Default file extension
            dlg.Filter = "Comma-separated value documents (.csv)|*.csv"; // Filter files by extension
            dlg.Title = "Time log file";
            dlg.CheckFileExists = false;

            // Show open file dialog box
            Nullable<bool> result = dlg.ShowDialog();
            if (result == true)
            {
                Settings.Default.TimeLogFileName = dlg.FileName;
            }
            Settings.Default.Configured = true;
            Settings.Default.Save();

            this.DataContext = new ViewModel(new TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName));
            DataModel.Refresh();
        }

        private void ExitCommandHandler(object sender, EventArgs e)
        {
            Settings.Default.Save();
            Close();
        }

        private void CopyTagsCommandHandler(object sender, ExecutedRoutedEventArgs e)
        {
            string tags = TimeLogEntry.GenerateTags(clientbox.Text, ticketbox.Text);
            try
            {
                System.Windows.Clipboard.SetText(tags, TextDataFormat.Text);
            }
            catch (Exception x)
            {
                Trace.TraceError(x.Message);
                MessageBox.Show(tags, "Could not access clipboard");
            }
        }

        private void RemainingTimeCommandHandler(object sender, ExecutedRoutedEventArgs e)
        {
            DataModel.Refresh();
            DataModel.SetCurrentWorkProject(DataModel.Project, true);
            DataModel.DistributeOvertime(DataModel.Project);

            // Show calculation results: daily time remaining, daily time remaining with flex time, weekly time remaining.
            StringBuilder result = new StringBuilder();
            result.AppendLine(string.Format("Weekly Time Remaining:\t{0}", DataModel.GetRemainingTime()));
            result.AppendLine(string.Format("Daily Time Remaining:\t{0}", DataModel.GetRemainingTime(DateTime.Today.DayOfWeek)));
            result.AppendLine(string.Format("Finish Time Today:\t{0}", DataModel.GetProjectedEndTime(DateTime.Today.DayOfWeek)));
            MessageBox.Show(result.ToString(), "Remaining Time Summary");
        }
        #endregion

        #region Properties
        /// <summary>
        /// Gets the full file and path name where the time log is to be written.
        /// </summary>
        private string TimeLogFileName
        {
            get
            {
                if (!Settings.Default.Configured)
                {
                    EditPrefsCommandHandler(null, null);
                }

                return Settings.Default.TimeLogFileName;
            }
        }

        private ViewModel DataModel
        {
            get
            {
                return (ViewModel)this.DataContext;
            }
        }
        #endregion
    }

    public static class Command
    {
        public static readonly RoutedUICommand Preferences = new RoutedUICommand("Preferences", "Preferences", typeof(MainWindow));

        public static readonly RoutedUICommand CopyTags = new RoutedUICommand("Copy Tags", "Copy Tags", typeof(MainWindow));

        public static readonly RoutedUICommand RemainingTime = new RoutedUICommand("Remaining Time", "Remaining Time", typeof(MainWindow));
    }
}
