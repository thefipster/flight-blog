using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace TheFipster.Aviation.FlightCli
{
    /// <summary>
    /// The settings from the JSON settings file. The file is read once, when the first setting is needed, so that commands
    /// without settings work without a file.
    /// </summary>
    public class Settings
    {
        private const string DefaultFilename = "flightcli.json";
        private const string ExampleFilename = "flightcli.example.json";

        private readonly Lazy<string> file;
        private readonly Lazy<IConfiguration> values;

        /// <param name="settingsFile">Path of the settings file; null to search for the default one.</param>
        public Settings(string? settingsFile)
        {
            file = new Lazy<string>(() => settingsFile == null ? findDefaultFile() : getPassedFile(settingsFile));
            values = new Lazy<IConfiguration>(() => load(file.Value));
        }

        public string FlightsFolder => get(Setting.FlightsFolder);
        public string OurAirportFile => get(Setting.OurAirportFile);
        public string NavigraphFolder => get(Setting.NavigraphFolder);
        public string ScreenshotFolder => get(Setting.ScreenshotFolder);
        public string FlogFolder => get(Setting.FlogFolder);
        public string SimbriefPilotId => get(Setting.SimbriefPilotId);

        /// <summary>
        /// Null if it isn't set. The file may not exist, because the setting is optional.
        /// </summary>
        public string? SimToolkitProDatabaseFile => read(Setting.SimToolkitProDatabaseFile);

        /// <summary>
        /// Throws if one of the settings that aren't optional is missing, or if the file or folder it points to doesn't exist.
        /// </summary>
        public void Check(IEnumerable<Setting> settings)
        {
            foreach (var setting in settings.Where(x => !x.IsOptional))
            {
                var value = get(setting);

                if (setting.Kind == SettingKind.Folder && !Directory.Exists(value))
                    throw new SettingsException($"The folder in setting '{setting.Name}' doesn't exist: {value}{describeSource(setting)}");

                if (setting.Kind == SettingKind.File && !File.Exists(value))
                    throw new SettingsException($"The file in setting '{setting.Name}' doesn't exist: {value}{describeSource(setting)}");
            }
        }

        private string get(Setting setting)
        {
            var value = read(setting);
            if (value != null)
                return value;

            if (setting.FormerName != null && values.Value[setting.FormerName] != null)
                throw new SettingsException($"The setting '{setting.Name}' is missing in {file.Value}. It replaces '{setting.FormerName}', which is still in the file: rename it.");

            if (setting.PathInDataRoot == null)
                throw new SettingsException($"The setting '{setting.Name}' is missing in {file.Value}.");

            var dataRoot = read(Setting.DataRoot)
                ?? throw new SettingsException($"The setting '{Setting.DataRoot.Name}' is missing in {file.Value}. It is needed because '{setting.Name}' isn't set either.");

            return Path.GetFullPath(setting.PathInDataRoot, dataRoot);
        }

        private string? read(Setting setting)
        {
            var value = values.Value[setting.Name];
            if (string.IsNullOrWhiteSpace(value))
                return null;

            // relative paths start at the settings file, so that they don't depend on where the CLI is started
            return setting.Kind == SettingKind.Text
                ? value
                : Path.GetFullPath(value, Path.GetDirectoryName(file.Value)!);
        }

        private string describeSource(Setting setting)
            => read(setting) == null
                ? $" (derived from '{Setting.DataRoot.Name}' in {file.Value})"
                : $" (set in {file.Value})";

        private static string getPassedFile(string settingsFile)
            => string.IsNullOrWhiteSpace(settingsFile)
                ? throw new SettingsException("The path passed with --settings is empty.")
                : Path.GetFullPath(settingsFile);

        private static string findDefaultFile()
        {
            var currentFolder = Directory.GetCurrentDirectory();
            for (var folder = new DirectoryInfo(currentFolder); folder != null; folder = folder.Parent)
            {
                var candidate = Path.Combine(folder.FullName, DefaultFilename);
                if (File.Exists(candidate))
                    return candidate;
            }

            throw new SettingsException($"There is no settings file {DefaultFilename} in {currentFolder} or its parent folders. Create it from {ExampleFilename}, or pass its path with --settings.");
        }

        private static IConfiguration load(string file)
        {
            if (!File.Exists(file))
                throw new SettingsException($"The settings file {file} doesn't exist. Create it from {ExampleFilename}.");

            try
            {
                // AddJsonFile would ignore hidden files and those starting with a dot
                using var stream = File.OpenRead(file);
                return new ConfigurationBuilder().AddJsonStream(stream).Build();
            }
            catch (Exception ex) when (ex is JsonException or FormatException)
            {
                throw new SettingsException($"The settings file {file} isn't valid JSON. {ex.Message}", ex);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new SettingsException($"The settings file {file} can't be read. {ex.Message}", ex);
            }
        }
    }
}
