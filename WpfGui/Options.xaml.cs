using System;
using System.IO;
using System.Windows;
using AssimilationSoftware.TimeKeeper.Wpf.Properties;
using Microsoft.Win32;

namespace AssimilationSoftware.TimeKeeper.Wpf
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
            // TODO: Change to folder browser
            var dlg = new OpenFileDialog();
            dlg.FileName = "time"; // Default file name
            dlg.DefaultExt = ".csv"; // Default file extension
            dlg.Filter = "Comma-separated value documents (.csv)|*.csv"; // Filter files by extension
            dlg.Title = "Time log file";
            dlg.CheckFileExists = false;

            if (dlg.ShowDialog() ?? false)
            {
                ((Settings)DataContext).FilePath = Path.GetDirectoryName(dlg.FileName);
            }
        }

        private void OkClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
