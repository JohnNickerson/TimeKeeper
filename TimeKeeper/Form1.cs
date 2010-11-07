using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.IO;

namespace TimeKeeper
{
    public partial class Form1 : Form
    {
        #region Fields
        private Dictionary<string, Ticket> _tickets;
        #endregion

        public Form1()
        {
            InitializeComponent();
            textBox1.Text = DateTime.Now.ToString();

            // TODO: Read tickets source from disk.
            _tickets = new Dictionary<string, Ticket>();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            textBox1.Text = DateTime.Now.ToString();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (checkBox2.Checked)
            {
                textBox2.Text = DateTime.Now.ToString();
            }
            DateTime starttime = DateTime.Parse(textBox1.Text);
            DateTime endtime = DateTime.Parse(textBox2.Text);
            TimeSpan duration = endtime-starttime;
            //Save entry
            StringBuilder entry = new StringBuilder();
            entry.AppendFormat("{0:yyyy-MM-dd},{0:HH:mm:ss},", starttime);
            entry.AppendFormat("{0:yyyy-MM-dd},{0:HH:mm:ss},", endtime);
            entry.AppendFormat("\"{0}\",\"{1}\",\"{2}\",", comboBox2.Text, comboBox1.Text, textBox3.Text);
            entry.AppendFormat("{0}", checkBox1.Checked);
            //entry.AppendFormat("{0},{1},", duration, Math.Round(duration.TotalHours * 4) / 4);
            //entry.AppendFormat("{0},", WeekNumber(starttime));
            //entry.AppendFormat("{0:yyyy}{1}", starttime, Environment.NewLine);
            entry.AppendFormat("{0}", Environment.NewLine);
            File.AppendAllText(@"C:\Users\jnickerson.SNOWDEN\Documents\My Dropbox\Work\time.csv", entry.ToString());

            // New start time becomes old end time.
            textBox1.Text = textBox2.Text;
            _tickets[comboBox1.Text] = new Ticket();
            _tickets[comboBox1.Text].Code = comboBox1.Text;
            _tickets[comboBox1.Text].Client = comboBox2.Text;
            _tickets[comboBox1.Text].Chargeable = checkBox1.Checked;

            if (!comboBox1.Items.Contains(comboBox1.Text))
            {
                comboBox1.Items.Add(comboBox1.Text);
            }
            if (!comboBox2.Items.Contains(comboBox2.Text))
            {
                comboBox2.Items.Add(comboBox2.Text);
            }
            if (!textBox3.AutoCompleteCustomSource.Contains(textBox3.Text))
            {
                textBox3.AutoCompleteCustomSource.Add(textBox3.Text);
            }
            textBox3.Text = string.Empty;
        }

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

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_tickets.ContainsKey(comboBox1.Text))
            {
                comboBox2.Text = _tickets[comboBox1.Text].Client;
                checkBox1.Checked = _tickets[comboBox1.Text].Chargeable;
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (checkBox2.Checked)
            {
                textBox2.Text = DateTime.Now.ToString();
            }
        }
    }
}
