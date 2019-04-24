using System;
using System.Windows;
using AssimilationSoftware.TimeKeeper.Wpf.ViewModels;

namespace AssimilationSoftware.TimeKeeper.Wpf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        #region Constructors
        /// <summary>
        /// Constructs a new TimeKeeper window.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            UpdateLayout();
        }
        #endregion

        private void MainWindow_OnGotFocus(object sender, EventArgs eventArgs)
        {
            ((MainViewModel) DataContext).CheckForCommit();
        }
    }
}
