using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Timers;
using System.Windows;
using System.Windows.Input;
using AssimilationSoftware.PimData.Mappers;
using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Wpf.Properties;
using AssimilationSoftware.TimeKeeper.Wpf.ViewModels;

namespace AssimilationSoftware.TimeKeeper.Wpf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        #region Fields

        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new TimeKeeper window.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            UpdateLayout();

            if (!Settings.Default.Configured || !File.Exists(Settings.Default.TimeLogFileName))
            {
                Show();
                var opts = new Options
                {
                    Owner = this,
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
            else
            {
                var xph = new List<float>();
                foreach (var f in Settings.Default.Hours)
                {
                    xph.Add(float.Parse(f));
                }

                DataContext = new MainViewModel(new TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName), DateTime.Today,
                    new ExpectedHoursService(new HolidaysCsvMapper(Settings.Default.HolidaysFile), xph.ToArray()), xph.ToArray());
            }

            Left = Settings.Default.WindowLocation.X;
            Top = Settings.Default.WindowLocation.Y;
            Width = Settings.Default.WindowSize.Width;
            Title += $" {Assembly.GetExecutingAssembly().GetName().Version}";

            // Set start time - either default to now or to the last used end time.
            if (Settings.Default.LastStart.DayOfYear != DateTime.Now.DayOfYear)
            {
                Settings.Default.LastStart = DateTime.Now;
            }
            DataModel.StartTime = Settings.Default.LastStart;
            DataModel.Window = this;

            var timer1 = new Timer(1000) { Enabled = true };
            timer1.Elapsed += timer1_Tick;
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
            DateTime endTime = DataModel.EndTime;

            //Save entry
            DataModel.SaveEntry();

            // Re-enable the "Now" button.
            endNowButton.IsChecked = true;

            Settings.Default.LastStart = endTime;
        }

        /// <summary>
        /// Responds to the timer elapsed event.
        /// </summary>
        private void timer1_Tick(object sender, EventArgs e)
        {
            if (Dispatcher.Thread == System.Threading.Thread.CurrentThread)
            {
                if (endNowButton.IsChecked != null && endNowButton.IsChecked.Value)
                {
                    DataModel.EndTime = DateTime.Now;
                }
                // Problem: Over time, this causes the gap between the times to lengthen.
                if (pausebutton.IsChecked != null && pausebutton.IsChecked.Value)
                {
                    DataModel.StartTime = DataModel.StartTime + new TimeSpan(0, 0, 1);
                }
            }
            else
            {
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Normal, new EventHandler<EventArgs>(timer1_Tick), sender, e);
            }
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Settings.Default.WindowSize = new System.Drawing.Size((int)e.NewSize.Width, (int)e.NewSize.Height);
        }

        private void Window_LocationChanged(object sender, EventArgs e)
        {
            Settings.Default.WindowLocation = new System.Drawing.Point((int)Left, (int)Top);
        }

        /// <summary>
        /// Gets the last recorded time from the log.
        /// </summary>
        private void lastButton_Click(object sender, RoutedEventArgs e)
        {
            DataModel.Refresh();
            DataModel.StartDateTime = DataModel.LastEntryTime;
        }

        private void CopyTagsCommandHandler(object sender, ExecutedRoutedEventArgs e)
        {
            var tags = TimeLogEntry.GenerateTags(clientbox.Text, ticketbox.Text);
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

        private void RemainingTimeCommandHandler(object sender, ExecutedRoutedEventArgs e)
        {
            DataModel.Refresh();
            DataModel.SetCurrentWorkProject(DataModel.Project, true);
            DataModel.DistributeOvertime(DataModel.Project);

            // Show calculation results: daily time remaining, daily time remaining with flex time, weekly time remaining.
            StringBuilder result = new StringBuilder();
            result.AppendLine($"Weekly Time Remaining:\t{DataModel.GetRemainingTime().Verbalise()}");
            result.AppendLine($"Daily Time Remaining:\t{DataModel.GetRemainingTime(DateTime.Today.DayOfWeek).Verbalise()}");
            result.AppendLine($"Finish Time Today:\t\t{DataModel.GetProjectedEndTime(DateTime.Today.DayOfWeek):h:mm tt}");
            MessageBox.Show(result.ToString(), "Remaining Time Summary");
        }
        #endregion

        #region Properties

        private MainViewModel DataModel => (MainViewModel)DataContext;

        #endregion
    }

    public static class Command
    {
        public static readonly RoutedUICommand Preferences = new RoutedUICommand("Preferences", "Preferences", typeof(MainWindow));

        public static readonly RoutedUICommand CopyTags = new RoutedUICommand("Copy Tags", "Copy Tags", typeof(MainWindow));

        public static readonly RoutedUICommand RemainingTime = new RoutedUICommand("Remaining Time", "Remaining Time", typeof(MainWindow));
    }
}
