using System.Data.SQLite;
using System.Text.Json;
using FluentAssertions;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// Collects the files for a flight that has a recording, with and without a usable SimToolkitPro database.
    /// </summary>
    public class CollectTests : IDisposable
    {
        private const string Departure = "KSEA";
        private const string Arrival = "CYBL";
        private const string Warning = "landing details will be missing";

        private const string Track = """{"type":"FeatureCollection","features":[{"type":"Feature","geometry":{"type":"LineString","coordinates":[[-122.3045,47.44251],[-123.5,48.5],[-125.27096,49.95276]]}}]}""";

        // accepts the charts and the screenshots that were found
        private const string AcceptAll = "\n\n";

        private readonly CliSandbox sandbox = new();
        private string flightFolder => sandbox.PathTo("tour", "Worldtour", "Flights", PipelineRun.RecordingOnly);

        public CollectTests()
        {
            sandbox.AddSamples("tour");
            sandbox.AddFile("chart", "tour", "Data", "Navigraph", "Approach.pdf");
            sandbox.AddFile("screenshot", "captures", "capture.png");
            sandbox.AddFolder("site");
        }

        public void Dispose() => sandbox.Dispose();

        [Fact]
        public void DatabaseNotConfigured_WarnsAndCollectsTheOtherFiles()
        {
            addSettings(database: null);

            shouldWarnAndCollectTheOtherFiles("SimToolkitProDatabaseFile");
        }

        [Fact]
        public void DatabaseMissing_WarnsAndCollectsTheOtherFiles()
        {
            addSettings("userdata.db");

            shouldWarnAndCollectTheOtherFiles($"doesn't exist: {sandbox.PathTo("userdata.db")}");
            File.Exists(sandbox.PathTo("userdata.db")).Should().BeFalse();
        }

        [Theory]
        [InlineData("this is not a database")]
        [InlineData("")]
        public void DatabaseUnreadable_WarnsAndCollectsTheOtherFiles(string content)
        {
            var database = sandbox.AddFile(content, "userdata.db");
            addSettings(database);

            shouldWarnAndCollectTheOtherFiles($"can't be read: {database}");
        }

        [Fact]
        public void DatabaseLocked_WarnsAndCollectsTheOtherFiles()
        {
            var database = sandbox.AddFile("", "userdata.db");
            addSettings(database);
            using var locked = File.Open(database, FileMode.Open, FileAccess.Read, FileShare.None);

            shouldWarnAndCollectTheOtherFiles($"can't be read: {database}");
        }

        [Fact]
        public void NoMatchingFlight_WarnsAndCollectsTheOtherFiles()
        {
            addSettings(addDatabase("EDDL", "EDDF"));

            shouldWarnAndCollectTheOtherFiles("no flight from KSEA to CYBL");
        }

        [Fact]
        public void MatchingFlight_IsImported()
        {
            addSettings(addDatabase(Departure, Arrival));

            var result = collect();

            result.ExitCode.Should().Be(0, result.Output);
            result.Output.Should().NotContain(Warning);
            shouldHaveCollectedChartAndScreenshot();

            sandbox.RunSuccessfully("import");
            sandbox.RunSuccessfully("process");
            var flight = readFlight();
            // only SimToolkitPro knows the flight time
            flight.GetProperty("Stats").GetProperty("FlightTime").GetDouble().Should().Be(3338);
            var stkp = flight.GetProperty("SimToolkitPro");
            var logbook = stkp.GetProperty("Logbook");
            logbook.GetProperty("LocalId").GetString().Should().Be("82");
            logbook.GetProperty("Dep").GetString().Should().Be(Departure);
            logbook.GetProperty("Arr").GetString().Should().Be(Arrival);
            logbook.GetProperty("FuelRamp").GetString().Should().Be("8585");
            stkp.GetProperty("Landing").GetProperty("TouchdownVerticalSpeed").GetString().Should().Be("-422");
        }

        [Fact]
        public void MatchingFlightWithoutLanding_WarnsAndIsImported()
        {
            addSettings(addDatabase(Departure, Arrival, flightIdOfLanding: 81));

            var result = collect();

            result.ExitCode.Should().Be(0, result.Output);
            result.Output.Should().Contain(Warning).And.Contain("no landing for the flight");
            File.Exists(pathInFlight("SimToolkitPro.json")).Should().BeTrue();
            shouldHaveCollectedChartAndScreenshot();
        }

        [Fact]
        public void ExistingExport_IsKeptWithoutWarning()
        {
            addSettings(database: null);
            const string export = """{ "Logbook": { "LocalId": "82" } }""";
            File.WriteAllText(pathInFlight("SimToolkitPro.json"), export);

            var result = collect();

            result.ExitCode.Should().Be(0, result.Output);
            result.Output.Should().NotContain(Warning);
            File.ReadAllText(pathInFlight("SimToolkitPro.json")).Should().Be(export);
            shouldHaveCollectedChartAndScreenshot();
        }

        [Fact]
        public void FlightWithoutSimToolkitPro_GetsTrackStatisticsAndPost()
        {
            addSettings(database: null);
            // a valid image, because flog converts the screenshots
            sandbox.AddPng("captures", "capture.png");

            collect().ExitCode.Should().Be(0);
            // all flights, because flog combines them
            sandbox.RunSuccessfully("import");
            sandbox.RunSuccessfully("process");
            sandbox.RunSuccessfully("flog");

            var flight = readFlight();
            flight.GetProperty("SimToolkitPro").ValueKind.Should().Be(JsonValueKind.Null);
            flight.GetProperty("Track").GetArrayLength().Should().BeGreaterThan(20);
            flight.GetProperty("Stats").GetProperty("FuelUsed").GetDouble().Should().Be(1433);
            flight.GetProperty("Stats").GetProperty("MaxAltitudeM").GetDouble().Should().Be(9184);
            Directory.GetFiles(sandbox.PathTo("site", "_posts"), "*-31-KSEA-CYBL.html").Should().ContainSingle();
        }

        private string addDatabase(string departure, string arrival, int flightIdOfLanding = 82)
        {
            var file = sandbox.PathTo("userdata.db");
            using var connection = new SQLiteConnection($"Data Source={file}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                CREATE TABLE logbook (id INTEGER, dep TEXT, arr TEXT, actualDep INTEGER, actualArr INTEGER, fuelRamp INTEGER, fuelShutdown INTEGER, trackedGeoJson TEXT);
                CREATE TABLE landings (id INTEGER, flightId INTEGER, touchdownVerticalSpeed INTEGER);
                INSERT INTO logbook VALUES (82, '{departure}', '{arrival}', 1652455267, 1652458605, 8585, 7032, '{Track}');
                INSERT INTO landings VALUES (44, {flightIdOfLanding}, -422);
                """;
            command.ExecuteNonQuery();
            return file;
        }

        private void shouldWarnAndCollectTheOtherFiles(string reason)
        {
            var result = collect();

            result.ExitCode.Should().Be(0, result.Output);
            result.Output.Should().Contain(Warning).And.Contain(reason).And.Contain("Finished").And.NotContain("   at ");
            File.Exists(pathInFlight("SimToolkitPro.json")).Should().BeFalse();
            shouldHaveCollectedChartAndScreenshot();
        }

        private void shouldHaveCollectedChartAndScreenshot()
        {
            File.ReadAllText(Path.Combine(flightFolder, "Approach.pdf")).Should().Be("chart");
            File.ReadAllText(pathInFlight("Screenshot - 1.png")).Should().Be("screenshot");
        }

        private CliResult collect()
            => sandbox.RunWithInput(AcceptAll, "collect", "-d", Departure, "-a", Arrival);

        private JsonElement readFlight()
            => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(pathInFlight("Flight.json")));

        private string pathInFlight(string file)
            => Path.Combine(flightFolder, $"{Departure} - {Arrival} - {file}");

        private void addSettings(string? database)
            => sandbox.AddSettings(new
            {
                DataRoot = "tour",
                ScreenshotFolder = "captures",
                JekyllFolder = "site",
                SimToolkitProDatabaseFile = database,
            });
    }
}
