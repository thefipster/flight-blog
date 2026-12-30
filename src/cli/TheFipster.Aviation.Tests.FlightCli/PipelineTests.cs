using System.Text.Json;
using FluentAssertions;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// Runs import, process and flog on the sample flights and checks the files written. The expected values come from the
    /// samples: SimToolkitPro's logbook, the extremes of the recording and the waypoints
    /// of the planned route.
    /// </summary>
    public class PipelineTests(PipelineRun run) : IClassFixture<PipelineRun>
    {
        // the track is thinned out, which shortens it a little
        private const double KmTolerance = 5;

        private static readonly string[] flightsInOrder = ["EGLL - EIDW", "KTEX - KPGA", "KSEA - CYBL"];

        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, 51.47389, -0.44557, 53.42577, -6.24487, 524)]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, 37.95394, -107.90167, 36.92736, -111.45057, 438)]
        [InlineData(PipelineRun.RecordingOnly, 47.44251, -122.3045, 49.95276, -125.27096, 368)]
        public void Track_RunsFromParkingToParking(string flight, double startLat, double startLon, double endLat, double endLon, double km)
        {
            var track = run.Flight(flight).GetProperty("Track").EnumerateArray()
                .Select(x => new[] { x.GetProperty("Latitude").GetDouble(), x.GetProperty("Longitude").GetDouble() })
                .ToList();

            shouldBeAt(track.First(), startLat, startLon);
            shouldBeAt(track.Last(), endLat, endLon);
            track.Should().HaveCountGreaterThan(20);
            stat(flight, "TrackDistance").Should().BeApproximately(km, KmTolerance);
        }

        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, 4650, 2665, 1985, 4315)]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, 8588, 7007, 1581, 3338)]
        [InlineData(PipelineRun.RecordingOnly, 10063, 8630, 1433, 0)]
        public void Statistics_ContainFuelAndFlightTime(string flight, int ramp, int shutdown, int used, int seconds)
        {
            stat(flight, "FuelRamp").Should().Be(ramp);
            stat(flight, "FuelShutdown").Should().Be(shutdown);
            stat(flight, "FuelUsed").Should().Be(used);
            stat(flight, "FlightTime").Should().Be(seconds, "only SimToolkitPro knows the flight time");
        }

        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, 0, 0, 0, 0)]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, 11045, 216, 19, -23)]
        [InlineData(PipelineRun.RecordingOnly, 9184, 258, 24, -13)]
        public void Statistics_ContainExtremesOfTheRecording(string flight, int altitude, int groundspeed, int climb, int descent)
        {
            stat(flight, "MaxAltitudeM").Should().Be(altitude);
            stat(flight, "MaxGroundspeedMps").Should().Be(groundspeed);
            stat(flight, "MaxClimbMps").Should().Be(climb);
            stat(flight, "MaxDescentMps").Should().Be(descent);
        }

        // the route runs straight from waypoint to waypoint, so it can be shorter than the one Simbrief states
        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, 449, 526)]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, 333, 340)]
        [InlineData(PipelineRun.RecordingOnly, 353, 359)]
        public void Statistics_ContainPlannedDistances(string flight, double greatCircleKm, double routeKm)
        {
            stat(flight, "GreatCircleDistance").Should().Be(greatCircleKm);
            stat(flight, "RouteDistance").Should().BeApproximately(routeKm, KmTolerance);
        }

        [Theory]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, "KTEX", "KPGA")]
        [InlineData(PipelineRun.RecordingOnly, "KSEA", "CYBL")]
        public void Recording_ShowsWhereTheFlightTookOffAndLanded(string flight, string departure, string arrival)
        {
            var result = run.Flight(flight);

            result.GetProperty("ActualDeparture").GetProperty("Airport").GetString().Should().Be(departure);
            result.GetProperty("ActualArrival").GetProperty("Airport").GetString().Should().Be(arrival);
            result.GetProperty("Events").EnumerateArray().Select(x => x.GetProperty("Name").GetString())
                .Should().ContainSingle(x => x == "Takeoff").And.ContainSingle(x => x == "Landing");
        }

        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, "2", "EGLL - EIDW", "2113", 1985, 449)]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, "23", "KTEX - KPGA", "2204", 1581, 333)]
        [InlineData(PipelineRun.RecordingOnly, "31", "KSEA - CYBL", "2206", 1433, 353)]
        public void Post_DescribesTheFlight(string flight, string leg, string title, string airac, int fuel, int greatCircleKm)
        {
            var post = run.Post(flight);

            post.First().Should().Be("---");
            post.Last().Should().Be("---");
            post.Should().Contain(
            [
                "layout: post",
                $"title: {title}",
                $"legNo: {leg}",
                $"fuelBurned: {fuel}",
                $"greatCircleKm: {greatCircleKm}",
            ]);
            post.Should().ContainSingle(x => x.StartsWith("airacCycle:") && x.Contains(airac));
        }

        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, "EGLL CPT3F CPT UL9 KENET N14 MEDOG L18 ABLIN ABLI2L EIDW")]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, "KTEX DCT ETL DCT DVC KPGA")]
        [InlineData(PipelineRun.RecordingOnly, "KSEA SEA8 SEA DCT ORCUS DCT CFQWB DCT YYJ DCT ARRUE DCT CYBL")]
        public void Post_ContainsTheRoute(string flight, string route)
            => run.Post(flight).Should().Contain($"route: {route}");

        // from the time in the Created file
        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, 1642009500)]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, 1652453700)]
        [InlineData(PipelineRun.RecordingOnly, 1657720800)]
        public void Post_ContainsTheDispatchDate(string flight, long unixSeconds)
            => run.Post(flight).Should().Contain($"dispatchDate: {unixSeconds}");

        [Theory]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, 1652455589, 1652458338)]
        [InlineData(PipelineRun.RecordingOnly, 1657723667, 1657725805)]
        public void Post_ContainsTakeoffAndTouchdownTimes(string flight, long takeoff, long touchdown)
            => run.Post(flight).Should()
                .ContainInConsecutiveOrder($"- timestamp: {takeoff}", "  name: Takeoff")
                .And.ContainInConsecutiveOrder($"- timestamp: {touchdown}", "  name: Touchdown");

        [Theory]
        [InlineData(PipelineRun.SimToolkitProOnly, "EGLL", "EIDW", 51.47389, -0.44557)]
        [InlineData(PipelineRun.RecordingAndSimToolkitPro, "KTEX", "KPGA", 37.95394, -107.90167)]
        [InlineData(PipelineRun.RecordingOnly, "KSEA", "CYBL", 47.44251, -122.3045)]
        public void FlightMap_ShowsTrackAndWaypoints(string flight, string departure, string arrival, double startLat, double startLon)
        {
            var gps = run.Gps(flight);

            shouldBeAt(numbers(gps.GetProperty("trk")[0]), startLat, startLon);
            var waypoints = names(gps.GetProperty("wp"));
            waypoints.First().Should().Be(departure);
            waypoints.Last().Should().Be(arrival);
        }

        [Fact]
        public void Screenshot_IsConvertedAndPlacedOnTheFlightMap()
        {
            var image = run.Gps(PipelineRun.RecordingAndSimToolkitPro).GetProperty("img").EnumerateArray()
                .Should().ContainSingle().Subject;

            image.GetProperty("uri").GetString().Should().Be("/assets/caps/23/001.jpg");
            numbers(image.GetProperty("latlon")).Should().Equal(PipelineRun.ScreenshotPosition);
            File.Exists(run.PathInSite("assets", "caps", "23", "001.jpg")).Should().BeTrue();
            File.Exists(run.PathInSite("assets", "caps", "23", "tn", "001.jpg")).Should().BeTrue();
        }

        [Fact]
        public void LandingReplay_IsCopiedToTheSite()
            => File.ReadAllText(run.PathInSite("assets", "replay", "23-landing.mp4")).Should().Be(PipelineRun.LandingReplay);

        [Fact]
        public void WorldMap_ShowsAllFlightsInOrder()
        {
            var tracks = run.Api("track-flown.json").EnumerateArray().ToList();

            tracks.Select(x => x.GetProperty("flt").GetString()).Should().Equal(flightsInOrder);
            tracks.Select(x => x.GetProperty("uri").GetString()).Should().Equal(
                "/flights/2-EGLL-EIDW.html", "/flights/23-KTEX-KPGA.html", "/flights/31-KSEA-CYBL.html");
            tracks.Should().OnlyContain(x => x.GetProperty("gps").GetArrayLength() > 20);
        }

        [Fact]
        public void PlannedAirports_IncludeAlternates()
            => names(run.Api("airports-planned.json")).Should().BeEquivalentTo(
                "EGLL", "EIDW", "EGGP", "KTEX", "KPGA", "KPHX", "KSEA", "CYBL", "CYVR");

        // the sample airports, in the format that _airportmap.js reads
        [Fact]
        public void AirportMap_ShowsAllAirports()
            => run.Api("airports-all.json").EnumerateArray()
                .Select(x => (
                    Icao: x.GetProperty("i").GetString(),
                    Type: x.GetProperty("t").GetInt32(),
                    Latitude: x.GetProperty("p")[0].GetDouble(),
                    Longitude: x.GetProperty("p")[1].GetDouble()))
                .Should().BeEquivalentTo(
                [
                    ("CYBL", 1, 49.9508, -125.271),
                    ("CYVR", 2, 49.1939, -123.184),
                    ("EGGP", 1, 53.3336, -2.8497),
                    ("EGLL", 2, 51.4706, -0.4619),
                    ("EIDW", 2, 53.4287, -6.2621),
                    ("KPGA", 1, 36.9242, -111.4477),
                    ("KPHX", 2, 33.4353, -112.0059),
                    ("KSEA", 2, 47.4479, -122.3103),
                    ("KTEX", 1, 37.9538, -107.908),
                ]);

        [Fact]
        public void Aircraft_IsParkedWhereTheLastFlightEnded()
        {
            var aircraft = File.ReadAllLines(run.PathInSite("_data", "aircraft.yml"));

            aircraft.Should().Contain(["flights: 3", "  ident: CYBL", "  fuelUsed: 4999"]);
            aircraft.Should().Contain(["- GB", "- IE", "- US", "- CA"]);
            shouldBeAt(numbers(run.Api("park-position.json")), 49.95276, -125.27096);
        }

        [Fact]
        public void Charts_ShowFuelAndSpeedPerFlight()
        {
            var fuel = run.Api("line-milage.json");
            var speed = run.Api("line-groundspeed.json");

            fuel.GetProperty("x").EnumerateArray().Select(x => x.GetString()).Should().Equal(flightsInOrder);
            speed.GetProperty("x").EnumerateArray().Select(x => x.GetString()).Should().Equal(flightsInOrder);
            numbers(speed.GetProperty("y")).Should().Equal(0, 778, 929);

            // kg per 100 km
            numbers(fuel.GetProperty("y")).Should().Equal([379, 361, 389], (actual, expected) => Math.Abs(actual - expected) <= 5);
        }

        [Fact]
        public void WorldMap_DoesNotDependOnTheNameOfTheDataRoot()
        {
            using var otherRun = PipelineRun.InDataRoot("tour 42");

            otherRun.Api("track-flown.json").GetArrayLength().Should().Be(3);
        }

        private double stat(string flight, string name)
            => run.Flight(flight).GetProperty("Stats").GetProperty(name).GetDouble();

        private static double[] numbers(JsonElement array)
            => array.EnumerateArray().Select(x => x.GetDouble()).ToArray();

        private static List<string?> names(JsonElement locations)
            => locations.EnumerateArray().Select(x => x.GetProperty("name").GetString()).ToList();

        private static void shouldBeAt(double[] position, double latitude, double longitude)
        {
            position[0].Should().BeApproximately(latitude, 0.00001);
            position[1].Should().BeApproximately(longitude, 0.00001);
        }
    }
}
