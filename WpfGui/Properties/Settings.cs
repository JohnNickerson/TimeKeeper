using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using System.IO;
using System.ComponentModel;

namespace AssimilationSoftware.TimeKeeper.Wpf.Properties
{
    internal partial class Settings : INotifyPropertyChanged
    {

        private static Settings defaultInstance = new Settings();

        public static Settings Default
        {
            get
            {
                return defaultInstance;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        static Settings()
        {
            Reload();
        }

        public static void Reload()
        {
            try
            {
                string settingsFile = "appsettings.json";
                string machineFile = $"appsettings.{Environment.MachineName}.json";
                var builder = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile(settingsFile, optional: false, reloadOnChange: true)
                    .AddJsonFile(machineFile, optional: true, reloadOnChange: true);
                Debug.WriteLine("Builder initialised.");

                IConfigurationRoot configuration = builder.Build();
                Debug.WriteLine("Configuration built.");

                defaultInstance = new();
                configuration.GetSection("Default").Bind(defaultInstance);
                Debug.WriteLine("Bound to singleton instance.");
            }
            catch (System.Exception ex)
            {
                // Default configuration.
                Console.WriteLine($"Configuration file error: {ex.Message}. Using default config.");
                defaultInstance = new();
            }
        }

        public void Save()
        {
            // TODO: Write to appsettings.{Environment.Name}.json with generic serialisation.
            string jsonPath = Path.Combine(Directory.GetCurrentDirectory(), $"appsettings.{Environment.MachineName}.json");
            System.Text.StringBuilder json = new();
            json.AppendLine("{");
            json.AppendLine("  \"Default\": {");
            json.AppendLine($"    \"{nameof(Configured)}\": {Configured.ToString().ToLower()},");
            json.AppendLine($"    \"{nameof(FilePath)}\": \"{FilePath.Replace("\\", "\\\\")}\",");
            json.AppendLine($"    \"{nameof(LastStart)}\": \"{LastStart:s}\",");
            json.AppendLine($"    \"{nameof(FlexStartDate)}\": \"{FlexStartDate:yyyy-MM-dd}\",");
            json.AppendLine($"    \"{nameof(UpgradeRequired)}\": \"{UpgradeRequired.ToString().ToLower()},");
            json.AppendLine($"    \"{nameof(WindowWidth)}\": {WindowWidth},");
            json.AppendLine($"    \"{nameof(WindowX)}\": {WindowX},");
            json.AppendLine($"    \"{nameof(WindowY)}\": {WindowY},");
            json.AppendLine("  }");
            json.AppendLine("}");
            File.WriteAllText(jsonPath, json.ToString());

            // using (StreamWriter jsonStream = File.CreateText(jsonPath))
            // {
            //     Newtonsoft.Json.JsonSerializer jss = new();
            //     // Serialize the object graph into a string.
            //     jss.Serialize(jsonStream, Default);
            // }
        }

        public void Upgrade()
        {
            // Nothing to do.
        }

        protected virtual void RaisePropertyChanged(params string[] props)
        {
            if (PropertyChanged != null)
            {
                foreach (var p in props)
                {
                    PropertyChanged(this, new PropertyChangedEventArgs(p));
                }
            }
        }

        private string _filePath = Environment.ExpandEnvironmentVariables("%OneDrive%\\Work");
        public string FilePath
        {
            get
            {
                return _filePath;
            }
            set
            {
                if (_filePath == value) return;
                _filePath = value;
                RaisePropertyChanged(nameof(FilePath));
            }
        }

        private bool _configured = false;
        public bool Configured
        {
            get
            {
                return _configured;
            }
            set
            {
                if (_configured == value) return;
                _configured = value;
                RaisePropertyChanged(nameof(Configured));
            }
        }

        private DateTime _lastStart = new DateTime(1979, 07, 10);
        public global::System.DateTime LastStart
        {
            get
            {
                return _lastStart;
            }
            set
            {
                if (_lastStart == value) return;
                _lastStart = value;
                RaisePropertyChanged(nameof(LastStart));
            }
        }

        private double _windowX = 0;
        public double WindowX
        {
            get
            {
                return _windowX;
            }
            set
            {
                if (_windowX == value) return;
                _windowX = value;
                RaisePropertyChanged(nameof(WindowX));
            }
        }

        private double _windowY = 0;
        public double WindowY
        {
            get
            {
                return _windowY;
            }
            set
            {
                if (_windowY == value) return;
                _windowY = value;
                RaisePropertyChanged(nameof(WindowY));
            }
        }

        private bool _upgradeRequired = true;
        public bool UpgradeRequired
        {
            get
            {
                return _upgradeRequired;
            }
            set
            {
                if (_upgradeRequired == value) return;
                _upgradeRequired = value;
                RaisePropertyChanged(nameof(UpgradeRequired));
            }
        }

        private double _windowWidth = 0;
        public double WindowWidth
        {
            get
            {
                return _windowWidth;
            }
            set
            {
                if (_windowWidth == value) return;
                _windowWidth = value;
                RaisePropertyChanged(nameof(WindowWidth));
            }
        }

        private DateTime _flexStartDate = new DateTime(2022, 02, 07);
        public DateTime FlexStartDate
        {
            get
            {
                return _flexStartDate;
            }
            set
            {
                if (_flexStartDate == value) return;
                _flexStartDate = value;
                RaisePropertyChanged(nameof(FlexStartDate));
            }
        }
    }
}
