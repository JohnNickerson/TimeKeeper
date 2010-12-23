using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.IO;
using AssimilationSoftware.TimeKeeper.Properties;

namespace AssimilationSoftware.TimeKeeper
{
    public partial class Form1 : Form
    {
        #region Fields
        /// <summary>
        /// Ticket data to remember related clients and charge status.
        /// </summary>
        private Dictionary<string, Ticket> _tickets;
        #endregion

        #region Constructors
        public Form1()
        {
            InitializeComponent();
            if (Settings.Default.LastStart.DayOfYear == DateTime.Now.DayOfYear)
            {
                startTimeBox.Text = Settings.Default.LastStart.ToString();
            }
            else
            {
                startTimeBox.Text = DateTime.Now.ToString();
            }

            // TODO: Read tickets source from disk.
            _tickets = new Dictionary<string, Ticket>();
        }
        #endregion

        #region Methods
        /// <summary>
        /// Updates the start time to be the current time.
        /// </summary>
        private void startNow_Click(object sender, EventArgs e)
        {
            startTimeBox.Text = DateTime.Now.ToString();
        }

        /// <summary>
        /// Saves an entry with the current values.
        /// </summary>
        private void save_Click(object sender, EventArgs e)
        {
            if (endNow.Checked)
            {
                endTimeBox.Text = DateTime.Now.ToString();
            }
            DateTime starttime = DateTime.Parse(startTimeBox.Text);
            DateTime endtime = DateTime.Parse(endTimeBox.Text);
            //Save entry
            SaveEntry(starttime, endtime, clientBox.Text, ticketBox.Text, noteBox.Text, chargeable.Checked);

            // New start time becomes old end time.
            startTimeBox.Text = endTimeBox.Text;
            _tickets[ticketBox.Text] = new Ticket();
            _tickets[ticketBox.Text].Code = ticketBox.Text;
            _tickets[ticketBox.Text].Client = clientBox.Text;
            _tickets[ticketBox.Text].Chargeable = chargeable.Checked;

            Settings.Default.LastStart = endtime;
            Settings.Default.Save();
            if (!ticketBox.Items.Contains(ticketBox.Text))
            {
                List<string> sortedtickets = new List<string>();
                foreach (string i in ticketBox.Items)
                {
                    sortedtickets.Add(i);
                }
                sortedtickets.Add(ticketBox.Text);
                sortedtickets.Sort();
                ticketBox.Items.Clear();
                ticketBox.Items.AddRange(sortedtickets.ToArray());
            }
            if (!clientBox.Items.Contains(clientBox.Text))
            {
                clientBox.Items.Add(clientBox.Text);
            }
            if (!noteBox.AutoCompleteCustomSource.Contains(noteBox.Text))
            {
                noteBox.AutoCompleteCustomSource.Add(noteBox.Text);
            }
            noteBox.Text = string.Empty;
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
            //entry.AppendFormat("{0},{1},", duration, Math.Round(duration.TotalHours * 4) / 4);
            //entry.AppendFormat("{0},", WeekNumber(starttime));
            //entry.AppendFormat("{0:yyyy}{1}", starttime, Environment.NewLine);
            entry.Append(Environment.NewLine);
            if (!File.Exists(TimeLogFileName))
            {
                File.AppendAllText(TimeLogFileName, @"Start Date,Start Time,End Date,End Time,Client,Ticket,Notes,Chargeable
");
            }
            File.AppendAllText(TimeLogFileName, entry.ToString());
        }

        /// <summary>
        /// Gets the week number during which a given date falls.
        /// </summary>
        /// <param name="starttime">The date of interest.</param>
        /// <returns>A week number somewhere between 0 and 53 inclusive.</returns>
        public static int WeekNumber(DateTime starttime)
        {
            int weekno = 1;
            // Count Mondays backwards to 1 January.
            while (starttime.DayOfWeek != DayOfWeek.Monday)
            {
                starttime = starttime.AddDays(-1);
            }
            int year = starttime.Year;
            while (starttime > new DateTime(year, 1, 1))
            {
                starttime = starttime.AddDays(-7);
                weekno++;
            }
            return weekno;
        }

        /// <summary>
        /// Updates the client and Chargeable checkbox when a new ticket is selected.
        /// </summary>
        private void ticketBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_tickets.ContainsKey(ticketBox.Text))
            {
                clientBox.Text = _tickets[ticketBox.Text].Client;
                chargeable.Checked = _tickets[ticketBox.Text].Chargeable;
            }
        }

        /// <summary>
        /// Responds to the timer elapsed event.
        /// </summary>
        private void timer1_Tick(object sender, EventArgs e)
        {
            if (endNow.Checked)
            {
                endTimeBox.Text = DateTime.Now.ToString();
            }
            UpdateRoundedTime();
        }

        /// <summary>
        /// Rounds off the time difference between the two textboxes and displays it on the form.
        /// </summary>
        private void UpdateRoundedTime()
        {
            // Show a rounded decimal duration.
            try
            {
                TimeSpan duration = (DateTime.Parse(endTimeBox.Text) - DateTime.Parse(startTimeBox.Text));
                endNow.Text = string.Format("Now ({0:0.00})", Math.Round(duration.TotalMinutes / 15) / 4.0);
            }
            catch
            {
                endNow.Text = "Now";
            }
        }

        /// <summary>
        /// Responds to text changes in the start and end times entry boxes.
        /// </summary>
        private void timeBox_TextChanged(object sender, EventArgs e)
        {
            UpdateRoundedTime();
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
