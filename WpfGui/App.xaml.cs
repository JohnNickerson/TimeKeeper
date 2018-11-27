using System.Windows;

namespace AssimilationSoftware.TimeKeeper.Wpf
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public void OnQuit(object sender, ExitEventArgs e)
        {
            Wpf.Properties.Settings.Default.Save();
        }
    }
}
