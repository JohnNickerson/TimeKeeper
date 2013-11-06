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

            // Set start time - either default to now or to the last used end time.
            if (Settings.Default.LastStart.DayOfYear != DateTime.Now.DayOfYear)
            {
                Settings.Default.LastStart = DateTime.Now;
            }
            ((ViewModel)this.DataContext).StartTime = Settings.Default.LastStart;
            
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
            ((ViewModel)this.DataContext).StartTime = DateTime.Now;
            ((ViewModel)this.DataContext).Date = DateTime.Now;
        }

        /// <summary>
        /// Saves an entry with the current values.
        /// </summary>
        private void SaveCommandHandler(object sender, RoutedEventArgs e)
        {
            DateTime starttime = ((ViewModel)this.DataContext).StartTime;
            DateTime endtime = ((ViewModel)this.DataContext).EndTime;

            //Save entry
            SaveEntry(starttime, endtime, clientbox.Text, ticketbox.Text, notebox.Text, billable.IsChecked.Value);

            // New start time becomes old end time.
            ((ViewModel)this.DataContext).StartTime = ((ViewModel)this.DataContext).EndTime;

            // Re-enable the "Now" checkbox.
            endNowButton.IsChecked = true;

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

        private void SaveEntry()
        {
            var dc = (ViewModel)this.DataContext;
            this.SaveEntry(dc.StartTime, dc.EndTime, dc.Client, dc.Project, dc.Note, dc.Billable);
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
            }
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
            _timer1.Enabled = endNowButton.IsChecked.Value;
        }

        /// <summary>
        /// Unticks the "end now" checkbox to preserve user edits.
        /// </summary>
        private void endtimebox_KeyUp(object sender, KeyEventArgs e)
        {
            endNowButton.IsChecked = false;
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
                ((ViewModel)this.DataContext).StartDateTime = (from t in _timelog orderby t.EndTime select t.EndTime).Last();
            }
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

        public static readonly RoutedUICommand CopyTags = new RoutedUICommand("Copy Tags", "Copy Tags", typeof(MainWindow));
    }
}
