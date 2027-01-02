using System.Text.Json;
using TheFipster.Aviation.FlightCli;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// The files one version of the CLI has written, next to the copies it read.
    /// </summary>
    /// <param name="Folder">Contains the flights and the site.</param>
    /// <param name="Started">When the version started to write, in UTC.</param>
    /// <param name="Finished">When the version was done, in UTC.</param>
    internal record PipelineOutput(string Folder, DateTime Started, DateTime Finished)
    {
        public const string FlightsFolder = "flights";
        public const string SiteFolder = "site";

        private const string AirportFile = "ourairports.json";
        private const string SettingsFile = "flightcli.json";

        private static readonly string[] verbs = ["import", "process", "flog"];

        // what older versions, which --old can name, call the setting FlogFolder
        private const string OldSiteSetting = "JekyllFolder";

        // older versions don't create these
        private static readonly string[] siteFolders = ["_posts", "_data", "assets/api/flights"];

        /// <summary>
        /// Copies the flight data to the folder and runs the CLI on the copy.
        /// </summary>
        public static PipelineOutput Create(string cliFolder, FlightData data, string folder, CancellationToken cancellation)
        {
            Console.WriteLine("  copying the flights");
            data.CopyTo(Path.Combine(folder, FlightsFolder), Path.Combine(folder, AirportFile), cancellation);
            foreach (var siteFolder in siteFolders)
                Directory.CreateDirectory(Path.Combine(folder, SiteFolder, siteFolder));

            var settingsFile = Path.Combine(folder, SettingsFile);
            File.WriteAllText(settingsFile, JsonSerializer.Serialize(new Dictionary<string, string>
            {
                [Setting.FlightsFolder.Name] = FlightsFolder,
                [Setting.OurAirportFile.Name] = AirportFile,
                [Setting.FlogFolder.Name] = SiteFolder,
                [OldSiteSetting] = SiteFolder,
            }));

            var started = DateTime.UtcNow;
            foreach (var verb in verbs)
            {
                Console.WriteLine($"  running {verb}");
                ChildProcess.Run("dotnet", [Path.Combine(cliFolder, "flightcli.dll"), verb, "--settings", settingsFile], folder, cancellation);
            }

            return new PipelineOutput(folder, started, DateTime.UtcNow);
        }

        /// <summary>
        /// The paths of all files that belong to the flights or the site, relative to the folder and with forward slashes.
        /// </summary>
        public IEnumerable<string> GetFiles()
            => new[] { FlightsFolder, SiteFolder }
                .SelectMany(x => Directory.EnumerateFiles(Path.Combine(Folder, x), "*", SearchOption.AllDirectories))
                .Select(x => Path.GetRelativePath(Folder, x).Replace('\\', '/'));
    }
}
