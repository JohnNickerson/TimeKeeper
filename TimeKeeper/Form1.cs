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
        public Form1()
        {
            InitializeComponent();
            textBox1.Text = DateTime.Now.ToString();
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
            entry.AppendFormat("{0},", checkBox1.Checked);
            entry.AppendFormat("{0},{1},", duration, Math.Round(duration.TotalHours * 4) / 4);
            entry.AppendFormat("{0},", starttime.DayOfYear / 7 + 1);
            entry.AppendFormat("{0:yyyy}{1}", starttime, Environment.NewLine);
            File.AppendAllText("timelog.csv", entry.ToString());

            // New start time becomes old end time.
            textBox1.Text = textBox2.Text;
            textBox3.Text = string.Empty;
        }
    }
}
