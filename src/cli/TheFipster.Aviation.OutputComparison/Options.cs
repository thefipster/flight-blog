using CommandLine;

namespace TheFipster.Aviation.OutputComparison
{
    public class Options
    {
        [Option("old", Required = true, HelpText = "Version to compare with: a branch, tag or commit whose CLI reads the JSON settings file.")]
        public string Old { get; set; } = string.Empty;

        [Option("new", Required = false, HelpText = "Version to check: a branch, tag or commit. By default, the files in the current checkout, committed or not.")]
        public string? New { get; set; }

        [Option("settings", Required = false, HelpText = "Path of the settings file. By default, flightcli.json is searched in the current folder and its parents.")]
        public string? SettingsFile { get; set; }
    }
}
