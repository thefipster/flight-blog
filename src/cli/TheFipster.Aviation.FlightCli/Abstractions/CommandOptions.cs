using CommandLine;

namespace TheFipster.Aviation.FlightCli.Abstractions
{
    public abstract class CommandOptions
    {
        [Option("settings", Required = false, HelpText = "Path of the settings file. By default, flightcli.json is searched in the current folder and its parents.")]
        public string? SettingsFile { get; set; }
    }
}
