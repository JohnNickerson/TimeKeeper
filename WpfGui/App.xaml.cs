using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Windows;

namespace AssimilationSoftware.TimeKeeper
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public void OnExit(object sender, ExitEventArgs e)
        {
            AssimilationSoftware.TimeKeeper.Properties.Settings.Default.Save();
        }
    }
}
