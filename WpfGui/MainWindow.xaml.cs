using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using AssimilationSoftware.TimeKeeper;
using AssimilationSoftware.TimeKeeper.Properties;
using System.IO;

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
        #endregion

        #region Constructors
        /// <summary>
        /// Constructs a new TimeKeeper window.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            this.UpdateLayout();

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
                Settings.Default.Save();
            }
            starttimebox.Text = Settings.Default.LastStart.ToString();
            
            // Read ticket data from disk.
            _timelog = TimeLogEntry.Deserialise(TimeLogFileName);

            RefreshTicketBox();
            RefreshClientBox();
            RefreshNoteBox();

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
            starttimebox.Text = DateTime.Now.ToString();
        }

        /// <summary>
        /// Saves an entry with the current values.
        /// </summary>
        private void save_Click(object sender, RoutedEventArgs e)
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

            // Refresh the in-memory collection.
            _timelog = TimeLogEntry.Deserialise(TimeLogFileName);

            Settings.Default.LastStart = endtime;
            Settings.Default.Save();
            if (!ticketbox.Items.Contains(ticketbox.Text))
            {
                RefreshTicketBox();
            }
            if (!clientbox.Items.Contains(clientbox.Text))
            {
                RefreshClientBox();
            }
            if (!notebox.Items.Contains(notebox.Text))
            {
                RefreshNoteBox();
            }
            notebox.Text = string.Empty;
        }

        /// <summary>
        /// Refreshes the note selection list from memory.
        /// </summary>
        private void RefreshNoteBox()
        {
            notebox.ItemsSource = (from t in _timelog where t.StartTime > DateTime.Today - _timeWindow orderby t.Note select t.Note).Distinct();
        }

        /// <summary>
        /// Refreshes the contents of the client selection box from the ticket list.
        /// </summary>
        private void RefreshClientBox()
        {
            string currentclient = clientbox.Text;
            clientbox.ItemsSource = (from t in _timelog where t.StartTime > DateTime.Today - _timeWindow orderby t.Client select t.Client).Distinct();
            clientbox.Text = currentclient;
        }

        /// <summary>
        /// Clears, sorts and re-adds the ticket selection items from the _tickets collection.
        /// </summary>
        private void RefreshTicketBox()
        {
            string currenttext = ticketbox.Text;
            ticketbox.ItemsSource = (from t in _timelog where t.StartTime > DateTime.Today - _timeWindow orderby t.Ticket select t.Ticket).Distinct();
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
            StringBuilder entry = new StringBuilder();
            entry.AppendFormat("{0:yyyy-MM-dd},{0:HH:mm:ss},", starttime);
            entry.AppendFormat("{0:yyyy-MM-dd},{0:HH:mm:ss},", endtime);
            entry.AppendFormat("\"{0}\",\"{1}\",\"{2}\",", client, ticket, note);
            entry.AppendFormat("{0}", charge);
            entry.Append(Environment.NewLine);
            if (!File.Exists(TimeLogFileName))
            {
                File.AppendAllText(TimeLogFileName, @"Start Date,Start Time,End Date,End Time,Client,Ticket,Notes,Billable
");
            }
            File.AppendAllText(TimeLogFileName, entry.ToString());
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

        private void UpdateTagString(string newcode)
        {
            try
            {
                StringBuilder tagstring = new StringBuilder();
                tagstring.AppendFormat("#{0} ", clientbox.Text);
                foreach (string otherpart in newcode.Split(':'))
                {
                    tagstring.AppendFormat("#{0} ", otherpart.Replace(" ", string.Empty));
                }
                tagbox.Text = tagstring.ToString().ToLower().Trim();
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
                StringBuilder summary = new StringBuilder();
                if (duration.TotalMinutes > 60)
                {
                    summary.AppendFormat("{0}hrs {1}min ", Math.Floor(duration.TotalHours), duration.Minutes);
                }
                else
                {
                    summary.AppendFormat("{0}min ", Math.Round(duration.TotalMinutes));
                }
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
                currentinterval.Content = string.Empty;
            }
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

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Settings.Default.Save();
        }
        #endregion

        #region Properties
        /// <summary>
        /// Gets the full file and path name where the time log is to be written.
        /// </summary>
        private static string TimeLogFileName
        {
            get
            {
                return @"C:\Users\jnickerson.SNOWDEN\Documents\My Dropbox\Work\time.csv";
            }
        }
        #endregion
    }
}
