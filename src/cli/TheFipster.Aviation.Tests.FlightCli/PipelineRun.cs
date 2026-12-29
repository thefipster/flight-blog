using System.Text.Json;
using FluentAssertions;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// The files that import, process and flog write for the sample flights.
    /// </summary>
    public sealed class PipelineRun : IDisposable
    {
        public const string SimToolkitProOnly = "0002 - EGLL - EIDW";
        public const string RecordingAndSimToolkitPro = "0023 - KTEX - KPGA";
        public const string RecordingOnly = "0031 - KSEA - CYBL";

        /// <summary>
        /// Where the plane was at <see cref="ScreenshotTime"/>, according to the recording.
        /// </summary>
        public static readonly double[] ScreenshotPosition = [37.613, -109.3904];

        /// <summary>
        /// Time of a record in the middle of <see cref="RecordingAndSimToolkitPro"/>.
        /// </summary>
        private const long ScreenshotTime = 1652456750;

        private const string OnePixelPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

        private readonly CliSandbox sandbox = new();
        private readonly string dataRoot;

        public PipelineRun() : this("tour") { }

        private PipelineRun(string dataRoot)
        {
            this.dataRoot = dataRoot;

            try
            {
                sandbox.AddSamples(dataRoot);
                addScreenshot();
                addSiteFolders();
                sandbox.AddSettings(new { DataRoot = dataRoot, JekyllFolder = "site" });

                runCommand("import");
                runCommand("process");
                runCommand("flog");
            }
            catch
            {
                sandbox.Dispose();
                throw;
            }
        }

        public static PipelineRun InDataRoot(string name) => new(name);

        public void Dispose() => sandbox.Dispose();

        /// <summary>
        /// The flight file of a sample flight.
        /// </summary>
        public JsonElement Flight(string flight)
            => readJson(PathInFlight(flight, "Flight.json"));

        /// <summary>
        /// The lines of the only post for a sample flight.
        /// </summary>
        public string[] Post(string flight)
            => File.ReadAllLines(Directory.GetFiles(PathInSite("_posts"), $"*-{shortName(flight)}.html").Should().ContainSingle().Subject);

        public JsonElement Gps(string flight)
            => Api("flights", $"{shortName(flight)}-gps.json");

        public JsonElement Api(params string[] segments)
            => readJson(PathInSite(["assets", "api", .. segments]));

        public string PathInSite(params string[] segments)
            => sandbox.PathTo(["site", .. segments]);

        private string PathInFlight(string flight, string file)
            => sandbox.PathTo(dataRoot, "Worldtour", "Flights", flight, $"{withoutLeg(flight)} - {file}");

        private void addScreenshot()
        {
            var file = PathInFlight(RecordingAndSimToolkitPro, "Screenshot - 1.png");
            File.WriteAllBytes(file, Convert.FromBase64String(OnePixelPng));
            File.SetLastWriteTimeUtc(file, DateTimeOffset.FromUnixTimeSeconds(ScreenshotTime).UtcDateTime);
        }

        // flog doesn't create these yet
        private void addSiteFolders()
        {
            sandbox.AddFolder("site", "_posts");
            sandbox.AddFolder("site", "_data");
            sandbox.AddFolder("site", "assets", "api", "flights");
        }

        private void runCommand(string verb)
        {
            var result = sandbox.Run(verb);
            result.ExitCode.Should().Be(0, $"{verb} should succeed, but printed: {result.Output}");
        }

        private static string withoutLeg(string flight)
            => flight["0002 - ".Length..];

        // "0002 - EGLL - EIDW" is "2-EGLL-EIDW" on the site
        private static string shortName(string flight)
            => flight.Replace(" ", string.Empty).TrimStart('0');

        private static JsonElement readJson(string file)
            => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(file));
    }
}
