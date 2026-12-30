using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// Runs import, process and flog on sample flights whose SimToolkitPro export lacks values or is missing.
    /// </summary>
    public class IncompleteLogbookTests : IDisposable
    {
        private const string DataRoot = "tour";

        private const string WithRecording = PipelineRun.RecordingAndSimToolkitPro;
        private const string WithoutRecording = PipelineRun.SimToolkitProOnly;

        private const string Warning = "logbook is incomplete";
        private const string NoTrack = "no track found";

        // while the logbook of the flight without a recording runs
        private const long DuringFlight = 1642016000;
        // before the recording and the logbook of the other flight start
        private const long BeforeFlight = 1652450000;

        private readonly CliSandbox sandbox = new();

        public IncompleteLogbookTests()
        {
            sandbox.AddSamples(DataRoot);
            sandbox.AddFolder("site");
            sandbox.AddSettings(new { DataRoot, JekyllFolder = "site" });
        }

        public void Dispose() => sandbox.Dispose();

        [Theory]
        [InlineData(new[] { "ActualDep", "ActualArr" }, "departure time, arrival time", 0)]
        [InlineData(new[] { "FuelRamp", "FuelShutdown" }, "ramp fuel, shutdown fuel", 3338)]
        [InlineData(new[] { "TrackedGeoJson" }, "track", 3338)]
        [InlineData(new[] { "ActualDep", "ActualArr", "FuelRamp", "FuelShutdown", "TrackedGeoJson" }, "departure time, arrival time, ramp fuel, shutdown fuel, track", 0)]
        public void WithRecording_GetsTrackStatisticsAndPost(string[] missing, string named, int flightTime)
        {
            editLogbook(WithRecording, null, missing);
            sandbox.AddScreenshot(DataRoot, WithRecording, BeforeFlight);

            var output = runPipeline();

            shouldWarn(output, WithRecording, named);
            output.Should().NotContain(NoTrack);
            var flight = readFlight(WithRecording);
            flight.GetProperty("Track").GetArrayLength().Should().BeGreaterThan(20);
            // from the recording, the logbook has 8585 and 7032
            shouldHaveStats(flight, ramp: 8588, shutdown: 7007, used: 1581, flightTime);
            shouldHavePost("23-KTEX-KPGA");
            flightsOnWorldMap().Should().Equal("EGLL - EIDW", "KTEX - KPGA", "KSEA - CYBL");
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void BlankValues_AreMissing(string blank)
        {
            editLogbook(WithoutRecording, blank, "ActualDep", "ActualArr", "FuelRamp", "FuelShutdown", "TrackedGeoJson");

            var output = process();

            shouldWarn(output, WithoutRecording, "departure time, arrival time, ramp fuel, shutdown fuel, track");
            output.Should().Contain(NoTrack);
            shouldHaveStats(readFlight(WithoutRecording), ramp: 0, shutdown: 0, used: 0, flightTime: 0);
        }

        [Theory]
        [InlineData("ActualDep", "departure time", 4650, 2665, 1985, 0, 0)]
        [InlineData("ActualArr", "arrival time", 4650, 2665, 1985, 0, 0)]
        [InlineData("FuelRamp", "ramp fuel", 0, 2665, 0, 4315, 1)]
        [InlineData("FuelShutdown", "shutdown fuel", 4650, 0, 0, 4315, 1)]
        public void SingleMissingValue_LeavesTheDifferenceAtZero(string missing, string named, int ramp, int shutdown, int used, int flightTime, int placedScreenshots)
        {
            editLogbook(WithoutRecording, null, missing);
            sandbox.AddScreenshot(DataRoot, WithoutRecording, DuringFlight);

            var output = process();

            shouldWarn(output, WithoutRecording, named);
            var flight = readFlight(WithoutRecording);
            shouldHaveStats(flight, ramp, shutdown, used, flightTime);
            shouldHavePlacedScreenshots(flight, placedScreenshots);
        }

        [Fact]
        public void CompleteLogbook_PlacesScreenshotsWithoutWarning()
        {
            sandbox.AddScreenshot(DataRoot, WithoutRecording, DuringFlight);

            var output = process();

            output.Should().NotContain(Warning).And.NotContain(NoTrack);
            shouldHavePlacedScreenshots(readFlight(WithoutRecording), 1);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("""{"type":"FeatureCollection"}""")]
        [InlineData("""{"type":"FeatureCollection","features":null}""")]
        [InlineData("""{"type":"FeatureCollection","features":[]}""")]
        [InlineData("""{"type":"FeatureCollection","features":[{"type":"Feature","geometry":null}]}""")]
        [InlineData("""{"type":"FeatureCollection","features":[{"type":"Feature","geometry":{"type":"LineString","coordinates":null}}]}""")]
        [InlineData("""{"type":"FeatureCollection","features":[{"type":"Feature","geometry":{"type":"LineString","coordinates":[]}}]}""")]
        public void WithoutAnyTrack_IsLeftOffTheWorldMapOnly(string? track)
        {
            editLogbook(WithoutRecording, track, "TrackedGeoJson");

            var output = runPipeline();

            shouldWarn(output, WithoutRecording, "track");
            shouldBeLeftOffTheWorldMapOnly(output);
        }

        [Fact]
        public void WithoutRecordingAndExport_IsLeftOffTheWorldMapOnly()
        {
            File.Delete(pathInFlight(WithoutRecording, "SimToolkitPro.json"));

            var output = runPipeline();

            output.Should().NotContain(Warning);
            shouldBeLeftOffTheWorldMapOnly(output);
        }

        [Fact]
        public void NoFlightHasATrack_ParksTheAircraftAtTheLastAirport()
        {
            Directory.Delete(sandbox.PathTo(DataRoot, "Worldtour", "Flights", WithRecording), recursive: true);
            Directory.Delete(sandbox.PathTo(DataRoot, "Worldtour", "Flights", PipelineRun.RecordingOnly), recursive: true);
            editLogbook(WithoutRecording, null, "TrackedGeoJson");

            runPipeline();

            flightsOnWorldMap().Should().BeEmpty();
            var position = readApi("park-position.json");
            position[0].GetDouble().Should().BeApproximately(53.4287, 0.001);
            position[1].GetDouble().Should().BeApproximately(-6.2621, 0.001);
        }

        private string process()
        {
            sandbox.RunSuccessfully("import");
            var result = sandbox.Run("process");
            result.ExitCode.Should().Be(0, result.Output);
            return result.Output;
        }

        /// <returns>The output of process.</returns>
        private string runPipeline()
        {
            var output = process();
            sandbox.RunSuccessfully("flog");
            return output;
        }

        private static void shouldWarn(string output, string flight, string named)
            => output.Split('\n').Should().ContainSingle(x => x.Contains(Warning))
                .Which.TrimEnd().Should().Contain(flight).And.EndWith($"missing: {named}");

        private void shouldBeLeftOffTheWorldMapOnly(string output)
        {
            output.Should().Contain($"{WithoutRecording}: {NoTrack}");
            shouldHavePost("2-EGLL-EIDW");
            flightsOnWorldMap().Should().Equal("KTEX - KPGA", "KSEA - CYBL");
            // without a distance there is no consumption per 100 km
            var fuel = readApi("line-milage.json");
            fuel.GetProperty("x")[0].GetString().Should().Be("EGLL - EIDW");
            fuel.GetProperty("y")[0].GetInt32().Should().Be(0);
        }

        private static void shouldHavePlacedScreenshots(JsonElement flight, int count)
        {
            var geotags = flight.GetProperty("Geotags");
            var placed = geotags.ValueKind == JsonValueKind.Null ? 0 : geotags.GetArrayLength();
            placed.Should().Be(count);
        }

        private void shouldHavePost(string name)
            => Directory.GetFiles(sandbox.PathTo("site", "_posts"), $"*-{name}.html").Should().ContainSingle();

        private static void shouldHaveStats(JsonElement flight, int ramp, int shutdown, int used, int flightTime)
        {
            var stats = flight.GetProperty("Stats");
            stats.GetProperty("FuelRamp").GetInt32().Should().Be(ramp);
            stats.GetProperty("FuelShutdown").GetInt32().Should().Be(shutdown);
            stats.GetProperty("FuelUsed").GetInt32().Should().Be(used);
            stats.GetProperty("FlightTime").GetInt32().Should().Be(flightTime);
        }

        private IEnumerable<string?> flightsOnWorldMap()
            => readApi("track-flown.json").EnumerateArray().Select(x => x.GetProperty("flt").GetString());

        private void editLogbook(string flight, string? value, params string[] names)
        {
            var file = pathInFlight(flight, "SimToolkitPro.json");
            var export = JsonNode.Parse(File.ReadAllText(file))!;
            foreach (var name in names)
                export["Logbook"]![name] = value;
            File.WriteAllText(file, export.ToJsonString());
        }

        private JsonElement readFlight(string flight)
            => CliSandbox.ReadJson(pathInFlight(flight, "Flight.json"));

        private JsonElement readApi(string file)
            => CliSandbox.ReadJson(sandbox.PathTo("site", "assets", "api", file));

        private string pathInFlight(string flight, string file)
            => sandbox.PathInFlight(DataRoot, flight, file);
    }
}
