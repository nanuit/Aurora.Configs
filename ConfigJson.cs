using System;
using System.IO;
using System.Reflection;
using ServiceStack.Text;


namespace Aurora.Configs
{           
    public class ConfigJson<T> : Config where T : new()
    {                                                  
        #region Properties
        public T Configuration { get; set; }
        #endregion
        #region Private Members
        /// <summary>
        /// path of the file that was damaged when it was loaded, it is copied before it is overwritten
        /// </summary>
        private string? m_DamagedFile;
        #endregion
        #region To life and die in starlight
        public ConfigJson(ConfigType type, string configLocation) : base(type, configLocation) { }
        public ConfigJson(ConfigType type, string configLocation, string configFile) : base(type, configLocation, configFile) { }
        #endregion
        #region Public Methods          
        public T Load()
        {
            m_DamagedFile = null;
            try
            {   
                if (File.Exists(ConfigFilePath))
                {
                    string config = File.ReadAllText(ConfigFilePath);
                    if (!string.IsNullOrWhiteSpace(config) && !JsonSyntax.IsValid(config))
                    {
                        m_DamagedFile = ConfigFilePath;
                        Log.Error($"config {ConfigFilePath} is damaged, a copy will be kept when it is saved");
                    }
                    Configuration = ServiceStack.Text.JsonSerializer.DeserializeFromString<T>(config);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error reading config {0}", ex);
            }
            if (Configuration == null)
                Configuration = new T();
            return (Configuration);
        }
        public T Load(ConfigType type, string configLocation, string configFilename = null)
        {              
            try
            {                                                                                                                        
                SetConfigFile(type, configLocation, !string.IsNullOrEmpty(configFilename) ? configFilename : $"{typeof(T).Name}.json");
                Configuration = Load();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error reading config {0}", ex);
            }
            return (Configuration);
        }

        public void Save()
        {
            try
            {
                KeepDamagedFile();
                using (var stream = File.CreateText(GetLocalPath()))
                {
                    string json = JsonSerializer.SerializeToString<T>(Configuration);
                    json = json.IndentJson();
                    stream.Write(json);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error saving config {0}", ex);
            }
        }
        /// <summary>
        /// Only an address with "file:" is converted: in a usual path the conversion would change names with "%41" or "%20"
        /// and the file would be stored somewhere else.
        /// </summary>
        private string GetLocalPath()
        {
            return ConfigFilePath.StartsWith("file:", StringComparison.OrdinalIgnoreCase) ? new Uri(ConfigFilePath).LocalPath : ConfigFilePath;
        }
        /// <summary>
        /// Copy the damaged file before it is overwritten. If this fails, the exception prevents the overwriting.
        /// </summary>
        private void KeepDamagedFile()
        {
            if (m_DamagedFile == null || m_DamagedFile != ConfigFilePath || !File.Exists(m_DamagedFile))
                return;
            string copy = $"{m_DamagedFile}.damaged-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
            File.Copy(m_DamagedFile, copy);
            m_DamagedFile = null;
            Log.Warn($"damaged config kept as {copy}");
        }
        public void Save(ConfigType type, string configLocation, string configFilename = null)
        {
            try
            {
                SetConfigFile(type, configLocation, !string.IsNullOrEmpty(configFilename) ? configFilename : $"{typeof(T).Name}.json");
                Save();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error saving config {0}", ex);
            }          
        }

        public void UpdateConfig(string parameter, object value, bool doSave = true)
        {
            if (Configuration == null)
                return;
            
            PropertyInfo info = Configuration.GetType().GetProperty(parameter, BindingFlags.Public | BindingFlags.Instance);
            if (info == null)
            {
                Log.Error("Could not update configuration for {0} ", parameter);
                return;
            }

            object currentValue = info.GetValue(Configuration, null);
            if (currentValue == null || !currentValue.Equals(value))
            {
                info.SetValue(Configuration, value);
                if (doSave)
                    Save();
            }
        }
        #endregion
    }
}
