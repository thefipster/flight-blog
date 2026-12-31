using FluentAssertions;
using TheFipster.Aviation.Modules.BlackBox;
using Record = TheFipster.Aviation.Domain.BlackBox.Record;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// Converts values as the simulator reports them, without a simulator. The expected records follow the recordings
    /// made through FSUIPC7, so that old and new flights stay comparable.
    /// </summary>
    public class TelemetryConversionTests
    {
        /// <summary>
        /// Values read from MSFS 2024: the A32NX on runway 23L in Düsseldorf, with idling engines and flaps 1+F.
        /// </summary>
        private static readonly SimulatorValues onTheRunway = new()
        {
            IndicatedAirSpeedKnots = 25.646505,
            TrueAirSpeedKnots = 25.526251,
            GroundSpeedMps = 0.000002,
            VerticalSpeedMps = 0.000007,
            AltimeterFeet = 600.058289,
            RadioHeightMeters = 2.668441,
            GpsAltitudeMeters = 40.38826,
            GroundAltitudeMeters = 37.719816,
            LatitudeDegrees = 51.2941224,
            LongitudeDegrees = 6.7824588,
            WindSpeedKnots = 26.213166,
            WindDirectionDegrees = 219.988068,
            OutsideAirTemperatureCelsius = 5.971582,
            TotalAirTemperatureCelsius = 6.05773,
            BankDegrees = -0.430804,
            PitchDegrees = 0.443628,
            CompassDegrees = 230.112259,
            FlapsHandleFraction = 0.4,
            GearHandlePosition = 1,
            BrakeIndicator = 3,
            OnGround = 1,
            FuelGallons = 3116.992676,
            Engine1N1Percent = 19.381308,
            Engine1N2Percent = 67.254235,
            Engine2N1Percent = 19.381317,
            Engine2N2Percent = 67.254249,
            WeightPounds = 114582.75,
            ApuGeneratorActive = 0
        };

        [Fact]
        public void ValuesOfAParkedAircraft_BecomeARecordInTheRecordingFormat()
        {
            var record = onTheRunway.ToRecord(1798743466, pauseFlags: 0);

            record.Should().BeEquivalentTo(new
            {
                Timestamp = 1798743466L,
                IndicatedAirSpeedKnots = 26,
                TrueAirSpeedKnots = 26,
                GroundSpeedMps = 0,
                VerticalSpeedMps = 0,
                AltimeterFeet = 600,
                RadioAltimeterMeters = 2,
                GpsAltitudeMeters = 40,
                ElevationMeters = 37,
                LatitudeDecimals = 51.294122,
                LongitudeDecimals = 6.782459,
                WindSpeedKnots = 26,
                WindDirectionRadians = 220,
                OutsideAirTemperatureCelsius = 5,
                TotalAirTemperatureCelsius = 6,
                BankAngle = -0.4,
                PitchAngle = 0.4,
                CompassHeadingRadians = 230,
                FlapsConfig = "1+F",
                GearPosition = "down",
                BrakesActivated = "both",
                OnGroundFlag = true,
                // 3116 whole gallons
                FuelLiters = 11795,
                Engine1N1Percent = 19.4,
                Engine1N2Percent = 67.3,
                Engine2N1Percent = 19.4,
                Engine2N2Percent = 67.3,
                IsPaused = false,
                ApuActive = 0
            });
            record.PlaneWeightKg.Should().BeApproximately(51973.861, 0.001);
        }

        // the A32NX reports its positions 0, 1, 1+F, 2, 3 and FULL in steps of a fifth
        [Theory]
        [InlineData(0, "retracted")]
        [InlineData(0.2, "1")]
        [InlineData(0.4, "1+F")]
        [InlineData(0.6, "2")]
        [InlineData(0.8, "3")]
        [InlineData(1, "4")]
        public void FlapsHandle_BecomesTheConfigurationOfTheA320(double fraction, string expected)
            => convert(new() { FlapsHandleFraction = fraction }).FlapsConfig.Should().Be(expected);

        [Theory]
        [InlineData(0, "none")]
        [InlineData(1, "left")]
        [InlineData(2, "right")]
        [InlineData(3, "both")]
        [InlineData(4, "unknown")]
        public void BrakeIndicator_NamesTheBrakedSide(int indicator, string expected)
            => convert(new() { BrakeIndicator = indicator }).BrakesActivated.Should().Be(expected);

        // the flags of full pause, active pause, simulation pause and the menu
        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(4, true)]
        [InlineData(8, true)]
        [InlineData(16, true)]
        public void EveryKindOfPause_IsRecorded(uint pauseFlags, bool expected)
            => new SimulatorValues().ToRecord(1798743466, pauseFlags).IsPaused.Should().Be(expected);

        [Theory]
        [InlineData(1, 1)]
        [InlineData(0, 0)]
        public void ApuGenerator_IsRecordedAsANumber(int active, byte expected)
            => convert(new() { ApuGeneratorActive = active }).ApuActive.Should().Be(expected);

        [Theory]
        [InlineData(1, "down")]
        [InlineData(0, "up")]
        public void GearHandle_BecomesUpOrDown(int position, string expected)
            => convert(new() { GearHandlePosition = position }).GearPosition.Should().Be(expected);

        [Fact]
        public void BankAndPitch_KeepTheSignOfTheSimulator()
        {
            // a climbing right turn: earlier recordings have negative angles for both
            var record = convert(new() { BankDegrees = -25.04, PitchDegrees = -13.56 });

            record.BankAngle.Should().Be(-25);
            record.PitchAngle.Should().Be(-13.6);
        }

        [Fact]
        public void WholeNumbersOfEarlierRecordings_AreCutOffTowardsZero()
        {
            var record = convert(new()
            {
                AltimeterFeet = 30008.9,
                RadioHeightMeters = 2.9,
                GroundAltitudeMeters = 2757.9,
                WindSpeedKnots = 3.9,
                OutsideAirTemperatureCelsius = -5.9,
                TotalAirTemperatureCelsius = -3.9
            });

            record.AltimeterFeet.Should().Be(30008);
            record.RadioAltimeterMeters.Should().Be(2);
            record.ElevationMeters.Should().Be(2757);
            record.WindSpeedKnots.Should().Be(3);
            record.OutsideAirTemperatureCelsius.Should().Be(-5);
            record.TotalAirTemperatureCelsius.Should().Be(-3);
        }

        [Fact]
        public void SpeedsAndHeading_AreRounded()
        {
            var record = convert(new()
            {
                IndicatedAirSpeedKnots = 249.6,
                TrueAirSpeedKnots = 299.6,
                GroundSpeedMps = 153.6,
                VerticalSpeedMps = -9.6,
                GpsAltitudeMeters = 3047.6,
                WindDirectionDegrees = 269.6,
                CompassDegrees = 329.6
            });

            record.IndicatedAirSpeedKnots.Should().Be(250);
            record.TrueAirSpeedKnots.Should().Be(300);
            record.GroundSpeedMps.Should().Be(154);
            record.VerticalSpeedMps.Should().Be(-10);
            record.GpsAltitudeMeters.Should().Be(3048);
            record.WindDirectionRadians.Should().Be(270);
            record.CompassHeadingRadians.Should().Be(330);
        }

        private static Record convert(SimulatorValues values) => values.ToRecord(1798743466, pauseFlags: 0);
    }
}
