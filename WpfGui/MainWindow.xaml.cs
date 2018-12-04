using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Timers;
using System.Windows;
using System.Windows.Input;
using AssimilationSoftware.PimData.Mappers;
using AssimilationSoftware.PimData.Model;
using AssimilationSoftware.TimeKeeper.Core;
using AssimilationSoftware.TimeKeeper.Core.DAL;
using AssimilationSoftware.TimeKeeper.Wpf.Properties;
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
    }
}
