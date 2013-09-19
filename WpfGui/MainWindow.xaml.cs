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

namespace AssimilationSoftware.TimeKeeper
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        #region Fields
        /// <summary>
        /// Time log data to remember related clients and charge status.
        /// </summary>
        private List<TimeLogEntry> _timelog;

        /// <summary>
        /// Timer to update start and finish times.
        /// </summary>
        private System.Timers.Timer _timer1;

        private TimeSpan _timeWindow = new TimeSpan(14, 0, 0, 0);

        private bool _longIntervalAlert;

        private PimData.Mappers.TimeLogEntryDiskMapper mapper;
        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new TimeKeeper window.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            this.UpdateLayout();

            if (!Settings.Default.Configured)
            {
                EditPrefsCommandHandler(null, null);
            }
            else
            {
                mapper = new PimData.Mappers.TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName);
                RefreshTimeLogCache();
                RefreshSelectionBoxes();
            }

            this.Left = Settings.Default.WindowLocation.X;
            this.Top = Settings.Default.WindowLocation.Y;
            this.Width = Settings.Default.WindowSize.Width;
            // Window height is determined by contents.
            //this.Height = Settings.Default.WindowSize.Height;

            _longIntervalAlert = false;
            // Set start time - either default to now or to the last used end time.
            if (Settings.Default.LastStart.DayOfYear != DateTime.Now.DayOfYear)
            {
                Settings.Default.LastStart = DateTime.Now;
            }
            starttimebox.Text = Settings.Default.LastStart.ToString();
            
            _timer1 = new System.Timers.Timer(1000);
            _timer1.Enabled = true;
            _timer1.Elapsed += new System.Timers.ElapsedEventHandler(timer1_Tick);
        }
        #endregion

        #region Methods
        private void RefreshTimeLogCache()
        {
            if (File.Exists(mapper.FileName))
            {
                _timelog = mapper.Deserialise();
            }
            else
            {
                _timelog = new List<TimeLogEntry>();
            }
        }

        /// <summary>
        /// Updates the start time to be the current time.
        /// </summary>
        private void startNow_Click(object sender, RoutedEventArgs e)
        {
            starttimebox.Text = DateTime.Now.ToString();
        }

        /// <summary>
        /// Saves an entry with the current values.
        /// </summary>
        private void SaveCommandHandler(object sender, RoutedEventArgs e)
        {
            if (endnowbox.IsChecked.HasValue && endnowbox.IsChecked.Value)
            {
                endtimebox.Text = DateTime.Now.ToString();
            }
            DateTime starttime = DateTime.Parse(starttimebox.Text);
            DateTime endtime = DateTime.Parse(endtimebox.Text);
            _longIntervalAlert = false;

            //Save entry
            SaveEntry(starttime, endtime, clientbox.Text, ticketbox.Text, notebox.Text, billable.IsChecked.Value);

            // New start time becomes old end time.
            starttimebox.Text = endtimebox.Text;

            // Re-enable the "Now" checkbox.
            endnowbox.IsChecked = true;

            // Refresh the in-memory collection.
            RefreshTimeLogCache();

            Settings.Default.LastStart = endtime;
            RefreshSelectionBoxes();
            notebox.Text = string.Empty;
        }

        /// <summary>
        /// Refreshes the ticket, client and note selection lists from memory.
        /// </summary>
        private void RefreshSelectionBoxes()
        {
            string currentclient = clientbox.Text;
            string currenttext = ticketbox.Text;

            notebox.ItemsSource = (from t in _timelog where t.StartTime > DateTime.Today - _timeWindow orderby t.Note select t.Note).Distinct();
            clientbox.ItemsSource = (from t in _timelog where t.StartTime > DateTime.Today - _timeWindow orderby t.Client select t.Client).Distinct();
            ticketbox.ItemsSource = (from t in _timelog where t.StartTime > DateTime.Today - _timeWindow orderby t.Ticket select t.Ticket).Distinct();

            clientbox.Text = currentclient;
            ticketbox.Text = currenttext;
        }

        /// <summary>
        /// Appends an entry to the log file.
        /// </summary>
        /// <param name="starttime">The start of the interval.</param>
        /// <param name="endtime">The end of the interval.</param>
        /// <param name="client">The client code.</param>
        /// <param name="ticket">Ticket or project code.</param>
        /// <param name="note">A description of the task.</param>
        /// <param name="charge">True to indicate billable time, false for non-billable.</param>
        private void SaveEntry(DateTime starttime, DateTime endtime, string client, string ticket, string note, bool charge)
        {
            TimeLogEntry logentry = new TimeLogEntry();
            logentry.StartTime = starttime;
            logentry.EndTime = endtime;
            logentry.Client = client;
            logentry.Ticket = ticket;
            logentry.Note = note;
            logentry.Billable = charge;

            mapper.AppendEntry(logentry);
        }

        /// <summary>
        /// Updates the client and billable checkbox when a new ticket is selected.
        /// </summary>
        private void ticketbox_SelectedIndexChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count > 0)
            {
                string newcode = (string)e.AddedItems[0];
                TimeLogEntry t = (from entry in _timelog where entry.Ticket.Equals(newcode) select entry).Last();
                if (t != null)
                {
                    clientbox.Text = t.Client;
                    billable.IsChecked = t.Billable;
                }
                UpdateTagString(newcode);
            }
        }

        /// <summary>
        /// Refreshes the tag string display.
        /// </summary>
        /// <param name="newcode">The current ticket code.</param>
        private void UpdateTagString(string newcode)
        {
            try
            {
                tagbox.Text = TimeLogEntry.GenerateTags(clientbox.Text, newcode);
            }
            catch
            {
                tagbox.Text = string.Empty;
            }
        }

        private void ticketbox_KeyUp(object sender, KeyEventArgs e)
        {
            UpdateTagString(ticketbox.Text);
        }

        /// <summary>
        /// Responds to the timer elapsed event.
        /// </summary>
        private void timer1_Tick(object sender, EventArgs e)
        {
            if (this.Dispatcher.Thread == System.Threading.Thread.CurrentThread)
            {
                if (endnowbox.IsChecked.Value)
                {
                    endtimebox.Text = DateTime.Now.ToString();
                }
                if (pausebutton.IsChecked.Value)
                {
                    DateTime starttime;
                    if (DateTime.TryParse(starttimebox.Text, out starttime))
                    {
                        starttimebox.Text = (starttime + new TimeSpan(0, 0, 1)).ToString();
                    }
                }
            }
            else
            {
                this.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Normal, new EventHandler<EventArgs>(timer1_Tick), sender, new object[] { e });
            }
        }

        /// <summary>
        /// Rounds off the time difference between the two textboxes and displays it on the form.
        /// </summary>
        private void UpdateRoundedTime()
        {
            // Show a rounded decimal duration.
            try
            {
                TimeSpan duration = (DateTime.Parse(endtimebox.Text) - DateTime.Parse(starttimebox.Text));
                StringBuilder summary = VerbaliseTimeSpan(duration);
                summary.AppendFormat("({0:0.00})", Math.Round(duration.TotalMinutes / 15) / 4.0);
                currentinterval.Content = summary.ToString();
                if (duration.TotalMinutes > 90 && !_longIntervalAlert)
                {
                    // This is a bit heavy-handed.
                    this.Activate();
                    _longIntervalAlert = true;
                }
            }
            catch
            {
                if (currentinterval != null)
                {
                    currentinterval.Content = string.Empty;
                }
            }
        }

        /// <summary>
        /// Verbalises a TimeSpan to a human-friendly two-part approximation.
        /// </summary>
        /// <param name="duration">The TimeSpan to verbalise.</param>
        /// <returns>The timespan represented as the two most significant non-zero values of weeks, days, hours, minutes and seconds (eg "6d 3h").</returns>
        private static StringBuilder VerbaliseTimeSpan(TimeSpan duration)
        {
            StringBuilder summary = new StringBuilder();
            if (duration.TotalDays >= 7)
            {
                // wks + days
                summary.AppendFormat("{0}w {1}d ", Math.Floor(duration.TotalDays / 7), duration.Days % 7);
            }
            else if (duration.TotalDays >= 1)
            {
                // days + hrs
                summary.AppendFormat("{0}d {1}h ", Math.Floor(duration.TotalDays), duration.Hours);
            }
            else if (duration.TotalHours >= 1)
            {
                // hours + mins
                summary.AppendFormat("{0}h {1}m ", Math.Floor(duration.TotalHours), duration.Minutes);
            }
            else if (duration.TotalMinutes >= 1)
            {
                // mins + secs
                summary.AppendFormat("{0}m {1}s ", Math.Floor(duration.TotalMinutes), duration.Seconds);
            }
            else
            {
                summary.AppendFormat("{0}s ", Math.Floor(duration.TotalSeconds));
            }
            return summary;
        }

        /// <summary>
        /// Responds to text changes in the start and end times entry boxes.
        /// </summary>
        private void timeBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateRoundedTime();
        }

        /// <summary>
        /// Disables the auto-save timer when the user focuses on the end time box to prevent overwriting manual edits.
        /// </summary>
        private void endtimebox_Enter(object sender, EventArgs e)
        {
            _timer1.Enabled = false;
        }

        /// <summary>
        /// Updates the timer Enabled status to match the "end now" checkbox.
        /// </summary>
        private void UpdateTimerStatus(object sender, EventArgs e)
        {
            _timer1.Enabled = endnowbox.IsChecked.Value;
        }

        /// <summary>
        /// Unticks the "end now" checkbox to preserve user edits.
        /// </summary>
        private void endtimebox_KeyUp(object sender, KeyEventArgs e)
        {
            endnowbox.IsChecked = false;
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
            RefreshTimeLogCache();
            if (_timelog.Count > 0)
            {
                starttimebox.Text = (from t in _timelog orderby t.EndTime select t.EndTime).Last().ToString();
            }
        }

        private void tagbox_GotFocus(object sender, RoutedEventArgs e)
        {
            tagbox.SelectAll();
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

            mapper = new PimData.Mappers.TimeLogEntryDiskMapper(Settings.Default.TimeLogFileName);
            RefreshTimeLogCache();
            RefreshSelectionBoxes();
        }

        private void ExitCommandHandler(object sender, EventArgs e)
        {
            Close();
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
        #endregion
    }

    public static class Command
    {
        public static readonly RoutedUICommand Preferences = new RoutedUICommand("Preferences", "Preferences", typeof(MainWindow));
    }
}
