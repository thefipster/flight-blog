using System.Text.Json;
using FluentAssertions;
using TheFipster.Aviation.FlightCli;
using TheFipster.Aviation.FlightCli.Commands;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.Modules.BlackBox;
using Record = TheFipster.Aviation.Domain.BlackBox.Record;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// Records made-up telemetry. The command runs inside the test process, because it needs the telemetry source of the test.
    /// </summary>
    public class RecordTests : IDisposable
    {
        private const string Departure = "KSEA";
        private const string Arrival = "CYBL";

        private readonly CliSandbox sandbox = new();
        private readonly TextReader originalInput = Console.In;
        private readonly TextWriter originalOutput = Console.Out;
        private readonly StringWriter output = new();
        private readonly Pilot pilot = new();

        public RecordTests()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights", $"0031 - {Departure} - {Arrival}");
            Console.SetIn(pilot);
            Console.SetOut(output);
        }

        public void Dispose()
        {
            Console.SetIn(originalInput);
            Console.SetOut(originalOutput);
            sandbox.Dispose();
        }

        [Fact]
        public void StoppedRecording_ContainsTheTelemetryInOrder()
        {
            pilot.PressEnter();

            record(new MadeUpTelemetry(climb(3)) { AfterLastRecord = pilot.PressEnter });

            // the last record repeats until the recorder notices that the pilot pressed Enter
            recordedTimestamps().Distinct().Should().Equal(1652455001, 1652455002, 1652455003);
        }

        [Fact]
        public void DroppedConnection_KeepsTheRecordsInTheRecordingFormat()
        {
            pilot.PressEnter();

            record(new MadeUpTelemetry(climb(1)) { OnDrop = pilot.PressEnter });

            File.ReadAllText(pathInFlight("BlackBox.json")).Should().Be(
                """{"Origin":"KSEA","Destination":"CYBL","Records":[{"t":1652455001,"ias":250,"tas":300,"gs":154,"vs":10,"alt":10000,"ra":3000,"ga":3048,"ele":120,"lat":47.5,"lon":-122.25,"ws":20,"wd":270,"oat":-5,"tat":3,"ba":-1.5,"pa":2.5,"hdg":330,"flp":"1\u002BF","gr":"up","brk":"none","gnd":false,"fl":9000,"1n1":85.5,"1n2":90.1,"2n1":85.6,"2n2":90.2,"pwk":65000.5,"psd":false,"apu":1}],"FileType":"BlackBoxJson"}""");
            File.ReadAllLines(pathInFlight("BlackBox.csv")).Should().Equal(
                "Timestamp;Altimeter;Bank Angle;Brakes;Heading;Elevation;Engine1N1;Engine1N2;Engine2N1;Engine2N2;Flaps;Fuel;Gear;GpsAltitude;GS;IAS;Lat;Lon;OnGround;OAT;Pitch;RadioAltimeter;TAT;TAS;VS;WindDirection;WindSpeed",
                "1652455001;10000;-1.5;none;330;120;85.5;90.1;85.6;90.2;1+F;9000;up;3048;154;250;47.5;-122.25;False;-5;2.5;3000;3;300;10;270;20");
            output.ToString().Should().Contain("The simulator was closed.").And.Contain("1 record");
        }

        [Fact]
        public void ConnectionDroppedBeforeTheFirstRecord_FailsWithoutFiles()
        {
            pilot.PressEnter();

            var act = () => record(new MadeUpTelemetry() { OnDrop = pilot.PressEnter });

            act.Should().Throw<RecordingException>().WithMessage("*The simulator was closed.*");
            File.Exists(pathInFlight("BlackBox.json")).Should().BeFalse();
        }

        [Fact]
        public void SimulatorNotRunning_SaysSoAndTriesAgain()
        {
            pilot.PressEnter();
            pilot.PressEnter();

            record(new MadeUpTelemetry(climb(1)) { FailingConnects = 1, AfterLastRecord = pilot.PressEnter });

            output.ToString().Should().Contain("The simulator isn't running.").And.Contain("try again");
            recordedTimestamps().Should().Contain(1652455001);
        }

        [Fact]
        public void SimulatorNotRunningWithoutAPilot_FailsWithoutFiles()
        {
            pilot.Leave();

            var act = () => record(new MadeUpTelemetry(climb(1)) { FailingConnects = 1 });

            act.Should().Throw<TelemetryException>().WithMessage("The simulator isn't running.");
            File.Exists(pathInFlight("BlackBox.json")).Should().BeFalse();
        }

        [Fact]
        public void FlightWithARecording_IsNotRecordedAgain()
        {
            // the files are never overwritten, so a second recording would be lost
            File.WriteAllText(pathInFlight("BlackBox.json"), "recorded");

            var act = () => record(new MadeUpTelemetry(climb(1)));

            act.Should().Throw<RecordingException>().WithMessage($"*{pathInFlight("BlackBox.json")}*");
            File.ReadAllText(pathInFlight("BlackBox.json")).Should().Be("recorded");
        }

        [Fact]
        public void Help_DoesNotLimitRecordingToOneSimulatorVersion()
        {
            sandbox.Run("--help").Output.Should().Contain("Record a flight").And.NotContain("2020");
        }

        private void record(MadeUpTelemetry source)
        {
            var settings = new Settings(sandbox.AddSettings(new { DataRoot = "tour" }));
            var options = new BlackboxRecorderOptions { DepartureAirport = Departure, ArrivalAirport = Arrival };

            new BlackboxRecorderCommand(() => source, TimeSpan.FromMilliseconds(1)).Run(options, settings);
        }

        private string pathInFlight(string file)
            => sandbox.PathTo("tour", "Worldtour", "Flights", $"0031 - {Departure} - {Arrival}", $"{Departure} - {Arrival} - {file}");

        private long[] recordedTimestamps()
            => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(pathInFlight("BlackBox.json")))
                .GetProperty("Records").EnumerateArray().Select(x => x.GetProperty("t").GetInt64()).ToArray();

        private static Record[] climb(int seconds)
            => Enumerable.Range(1, seconds).Select(second => new Record
            {
                Timestamp = 1652455000 + second,
                IndicatedAirSpeedKnots = 250,
                TrueAirSpeedKnots = 300,
                GroundSpeedMps = 154,
                VerticalSpeedMps = 10,
                AltimeterFeet = 10000,
                RadioAltimeterMeters = 3000,
                GpsAltitudeMeters = 3048,
                ElevationMeters = 120,
                LatitudeDecimals = 47.5,
                LongitudeDecimals = -122.25,
                WindSpeedKnots = 20,
                WindDirectionRadians = 270,
                OutsideAirTemperatureCelsius = -5,
                TotalAirTemperatureCelsius = 3,
                BankAngle = -1.5,
                PitchAngle = 2.5,
                CompassHeadingRadians = 330,
                FlapsConfig = "1+F",
                GearPosition = "up",
                BrakesActivated = "none",
                FuelLiters = 9000,
                Engine1N1Percent = 85.5,
                Engine1N2Percent = 90.1,
                Engine2N1Percent = 85.6,
                Engine2N2Percent = 90.2,
                PlaneWeightKg = 65000.5,
                ApuActive = 1,
            }).ToArray();
    }
}
