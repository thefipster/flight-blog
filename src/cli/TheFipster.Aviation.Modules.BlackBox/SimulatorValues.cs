using SimConnect.NET;
using TheFipster.Aviation.Domain.BlackBox;

namespace TheFipster.Aviation.Modules.BlackBox
{
    /// <summary>
    /// The values of one telemetry record as the simulator reports them. SimConnect fills the fields by their attributes.
    /// </summary>
    /// <remarks>
    /// The variables are those FSUIPC7 read for the earlier recordings, according to its "Offsets Status" document.
    /// </remarks>
    public struct SimulatorValues
    {
        private const double LitersPerGallon = 3.78541;
        private const double KilogramsPerPound = 0.45359237;

        // FSUIPC7 delivered the flaps handle on this scale, and the limits between the positions refer to it
        private const int FullFlaps = 16383;

        // Speeds
        [SimConnect("AIRSPEED INDICATED", "knots")] public double IndicatedAirSpeedKnots;
        [SimConnect("AIRSPEED TRUE", "knots")] public double TrueAirSpeedKnots;
        [SimConnect("GROUND VELOCITY", "meters per second")] public double GroundSpeedMps;
        [SimConnect("VERTICAL SPEED", "meters per second")] public double VerticalSpeedMps;

        // Altitudes and elevation
        [SimConnect("INDICATED ALTITUDE", "feet")] public double AltimeterFeet;
        [SimConnect("RADIO HEIGHT", "meters")] public double RadioHeightMeters;
        [SimConnect("GPS POSITION ALT", "meters")] public double GpsAltitudeMeters;
        [SimConnect("GROUND ALTITUDE", "meters")] public double GroundAltitudeMeters;

        // Position
        [SimConnect("GPS POSITION LAT", "degrees")] public double LatitudeDegrees;
        [SimConnect("GPS POSITION LON", "degrees")] public double LongitudeDegrees;

        // Weather
        [SimConnect("AMBIENT WIND VELOCITY", "knots")] public double WindSpeedKnots;
        [SimConnect("AMBIENT WIND DIRECTION", "degrees")] public double WindDirectionDegrees;
        [SimConnect("AMBIENT TEMPERATURE", "celsius")] public double OutsideAirTemperatureCelsius;
        [SimConnect("TOTAL AIR TEMPERATURE", "celsius")] public double TotalAirTemperatureCelsius;

        // Angles
        [SimConnect("ATTITUDE INDICATOR BANK DEGREES", "degrees")] public double BankDegrees;
        [SimConnect("ATTITUDE INDICATOR PITCH DEGREES", "degrees")] public double PitchDegrees;
        [SimConnect("WISKEY COMPASS INDICATION DEGREES", "degrees")] public double CompassDegrees;

        // States; the library can't fill a bool
        [SimConnect("FLAPS HANDLE PERCENT", "percent over 100")] public double FlapsHandleFraction;
        [SimConnect("GEAR HANDLE POSITION", "bool")] public int GearHandlePosition;
        [SimConnect("BRAKE INDICATOR", "position")] public int BrakeIndicator;
        [SimConnect("SIM ON GROUND", "bool")] public int OnGround;
        [SimConnect("APU GENERATOR ACTIVE", "bool")] public int ApuGeneratorActive;

        // Fuel, engines and weight
        [SimConnect("FUEL TOTAL QUANTITY", "gallons")] public double FuelGallons;
        [SimConnect("TURB ENG N1:1", "percent")] public double Engine1N1Percent;
        [SimConnect("TURB ENG N2:1", "percent")] public double Engine1N2Percent;
        [SimConnect("TURB ENG N1:2", "percent")] public double Engine2N1Percent;
        [SimConnect("TURB ENG N2:2", "percent")] public double Engine2N2Percent;
        [SimConnect("TOTAL WEIGHT", "pounds")] public double WeightPounds;

        /// <summary>
        /// Converts the values to the recording format. Where FSUIPC7 delivered whole numbers, the decimals are cut off
        /// instead of rounded, as in the earlier recordings.
        /// </summary>
        /// <param name="pauseFlags">One flag for each kind of pause, such as active pause or the menu; 0 if not paused.</param>
        public readonly Record ToRecord(long timestamp, uint pauseFlags) => new()
        {
            Timestamp = timestamp,

            IndicatedAirSpeedKnots = round(IndicatedAirSpeedKnots),
            TrueAirSpeedKnots = round(TrueAirSpeedKnots),
            GroundSpeedMps = round(GroundSpeedMps),
            VerticalSpeedMps = round(VerticalSpeedMps),

            AltimeterFeet = (int)AltimeterFeet,
            RadioAltimeterMeters = (int)RadioHeightMeters,
            GpsAltitudeMeters = round(GpsAltitudeMeters),
            ElevationMeters = (int)GroundAltitudeMeters,

            LatitudeDecimals = Math.Round(LatitudeDegrees, 6),
            LongitudeDecimals = Math.Round(LongitudeDegrees, 6),

            WindSpeedKnots = (int)WindSpeedKnots,
            WindDirectionRadians = round(WindDirectionDegrees),
            OutsideAirTemperatureCelsius = (int)OutsideAirTemperatureCelsius,
            TotalAirTemperatureCelsius = (int)TotalAirTemperatureCelsius,

            BankAngle = Math.Round(BankDegrees, 1),
            PitchAngle = Math.Round(PitchDegrees, 1),
            CompassHeadingRadians = round(CompassDegrees),

            FlapsConfig = getFlapsConfig(),
            GearPosition = GearHandlePosition != 0 ? "down" : "up",
            BrakesActivated = getBrakesActivated(),
            OnGroundFlag = OnGround != 0,

            FuelLiters = round((int)FuelGallons * LitersPerGallon),
            Engine1N1Percent = Math.Round(Engine1N1Percent, 1),
            Engine1N2Percent = Math.Round(Engine1N2Percent, 1),
            Engine2N1Percent = Math.Round(Engine2N1Percent, 1),
            Engine2N2Percent = Math.Round(Engine2N2Percent, 1),
            PlaneWeightKg = WeightPounds * KilogramsPerPound,

            IsPaused = pauseFlags != 0,
            ApuActive = (byte)ApuGeneratorActive
        };

        private static int round(double value) => (int)Math.Round(value);

        private readonly string getBrakesActivated() => BrakeIndicator switch
        {
            0 => "none",
            1 => "left",
            2 => "right",
            3 => "both",
            _ => "unknown"
        };

        // The A32NX divides the handle's way into fifths, because 1 and 1+F count as positions of their own
        private readonly string getFlapsConfig() => (FlapsHandleFraction * FullFlaps) switch
        {
            > 14000 => "4",
            > 10000 => "3",
            > 7000 => "2",
            > 4000 => "1+F",
            > 50 => "1",
            _ => "retracted"
        };
    }
}
