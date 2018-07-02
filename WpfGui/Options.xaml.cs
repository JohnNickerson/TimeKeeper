using AssimilationSoftware.TimeKeeper.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace AssimilationSoftware.TimeKeeper
{
    /// <summary>
    /// Interaction logic for Options.xaml
    /// </summary>
    public partial class Options : Window
    {
        public Options()
        {
            InitializeComponent();
        }

        private void BrowseTimeFile(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
            dlg.FileName = "time"; // Default file name
            dlg.DefaultExt = ".csv"; // Default file extension
            dlg.Filter = "Comma-separated value documents (.csv)|*.csv"; // Filter files by extension
            dlg.Title = "Time log file";
            dlg.CheckFileExists = false;

            if (dlg.ShowDialog() ?? false)
            {
                ((Settings)DataContext).TimeLogFileName = dlg.FileName;
            }
        }

        private void BrowseHolidaysFile(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
            dlg.FileName = "holidays"; // Default file name
            dlg.DefaultExt = ".csv"; // Default file extension
            dlg.Filter = "Comma-separated value documents (.csv)|*.csv"; // Filter files by extension
            dlg.Title = "Holidays data file";
            dlg.CheckFileExists = false;

            if (dlg.ShowDialog() ?? false)
            {
                ((Settings)DataContext).HolidaysFile = dlg.FileName;
            }
        }

        private void OkClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
