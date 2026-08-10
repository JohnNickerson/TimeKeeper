using System.Diagnostics;
using Microsoft.Extensions.Configuration;

namespace AssimilationSoftware.TimeKeeper.CLI.Properties
{


    internal sealed partial class Settings
    {

        private static Settings defaultInstance = new Settings();

        public static Settings Default
        {
            get
            {
                return defaultInstance;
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
                _configured = value;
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
                _upgradeRequired = value;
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
                var expanded = Environment.ExpandEnvironmentVariables(value ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(expanded))
                {
                    if (File.Exists(expanded) && !Directory.Exists(expanded))
                    {
                        expanded = Path.GetDirectoryName(expanded) ?? expanded;
                    }
                    else if (Path.HasExtension(expanded))
                    {
                        var ext = Path.GetExtension(expanded);
                        if (string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase) || string.Equals(ext, ".json", StringComparison.OrdinalIgnoreCase))
                        {
                            expanded = Path.GetDirectoryName(expanded) ?? expanded;
                        }
                    }
                }
                _filePath = expanded;
            }
        }

        private string _defaultImportType = "clockify";
        public string DefaultImportType
        {
            get
            {
                return _defaultImportType;
            }
            set
            {
                _defaultImportType = value;
            }
        }

        static Settings()
        {
            try
            {
                string settingsFile = "appsettings.json";
                string machineFile = $"appsettings.{Environment.MachineName}.json";
                // Use the application's directory, not the current working directory
                string appDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? Directory.GetCurrentDirectory();
                var builder = new ConfigurationBuilder()
                    .SetBasePath(appDirectory)
                    .AddJsonFile(settingsFile, optional: false, reloadOnChange: false);

                if (File.Exists(Path.Combine(appDirectory, machineFile)))
                {
                    builder.AddJsonFile(machineFile, optional: true, reloadOnChange: false);
                }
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
            var appDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? Directory.GetCurrentDirectory();
            string jsonPath = Path.Combine(appDirectory, $"appsettings.{Environment.MachineName}.json");
            System.Text.StringBuilder json = new();
            json.AppendLine("{");
            json.AppendLine("  \"Default\": {");
            json.AppendLine($"    \"{nameof(Configured)}\": {Configured.ToString().ToLower()},");
            json.AppendLine($"    \"{nameof(UpgradeRequired)}\": {UpgradeRequired.ToString().ToLower()},");
            json.AppendLine($"    \"{nameof(FilePath)}\": \"{FilePath.Replace("\\", "\\\\")}\",");
            json.AppendLine($"    \"{nameof(DefaultImportType)}\": \"{DefaultImportType}\"");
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
            // 
        }
    }
}
