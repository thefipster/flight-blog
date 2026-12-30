namespace TheFipster.Aviation.Domain.SimToolkitPro
{
    /// <summary>
    /// The times and fuel of a logbook. Values that the logbook doesn't have are null.
    /// </summary>
    public class LogbookStats
    {
        public int? DepartureTime { get; set; }
        public int? ArrivalTime { get; set; }
        public int? FuelRamp { get; set; }
        public int? FuelShutdown { get; set; }

        /// <summary>
        /// Null if one of the times is missing.
        /// </summary>
        public int? FlightTime => ArrivalTime - DepartureTime;

        /// <summary>
        /// Null if one of the fuel values is missing.
        /// </summary>
        public int? FuelUsed => FuelRamp - FuelShutdown;
    }
}
