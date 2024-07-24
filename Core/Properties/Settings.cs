using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace AssimilationSoftware.TimeKeeper.Core.Properties {
    
    internal sealed partial class Settings {
        
        private static Settings _instance;
        
        public static Settings Default {
            get {
                return _instance;
            }
        }

        static Settings()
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

                _instance = new Settings();
                configuration.GetSection("FilePaths").Bind(_instance);
                Debug.WriteLine("Bound to singleton instance.");
            }
            catch (System.Exception ex)
            {
                // Default configuration.
                Console.WriteLine($"Configuration file error: {ex.Message}. Using default config.");
                _instance = new Settings()
                {
                    StartDate = new DateTime(2022, 02, 07)
                };
            }
        }

        private DateTime _startDate;
        public DateTime StartDate {
            get {
                return _startDate;
            }
            set {
                _startDate = value;
            }
        }

        public void Save()
        {
            // TODO: Write to appsettings.{Environment.Name}.json with generic serialisation.
            string jsonPath = Path.Combine(Directory.GetCurrentDirectory(), $"appsettings.{Environment.MachineName}.json");
            var json = new System.Text.StringBuilder();
            json.AppendLine("{");
            json.AppendLine("  \"Default\": {");
            json.AppendLine($"    \"{nameof(StartDate)}\": {StartDate.ToString("yyyy-MM-dd")},");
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
    }
}
