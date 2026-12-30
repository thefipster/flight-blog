using TheFipster.Aviation.Domain;
using TheFipster.Aviation.Domain.SimToolkitPro;

namespace TheFipster.Aviation.Modules.SimToolkitPro.Components
{
    public class SimToolkitProScanner
    {
        public LogbookStats Scan(SimToolkitProFlight simToolkitPro)
        {
            var logbook = simToolkitPro.Logbook;

            return new LogbookStats
            {
                DepartureTime = parse(logbook.ActualDep),
                ArrivalTime = parse(logbook.ActualArr),
                FuelRamp = parse(logbook.FuelRamp),
                FuelShutdown = parse(logbook.FuelShutdown),
            };
        }

        /// <returns>The names of the values that processing uses, but the logbook doesn't have.</returns>
        public IReadOnlyList<string> FindMissingValues(SimToolkitProFlight simToolkitPro)
        {
            var stats = Scan(simToolkitPro);
            var track = new SimToolkitProTrackExtracter().FromText(simToolkitPro.Logbook.TrackedGeoJson);
            var missing = new List<string>();

            if (stats.DepartureTime == null)
                missing.Add("departure time");
            if (stats.ArrivalTime == null)
                missing.Add("arrival time");
            if (stats.FuelRamp == null)
                missing.Add("ramp fuel");
            if (stats.FuelShutdown == null)
                missing.Add("shutdown fuel");
            if (track == null)
                missing.Add("track");

            return missing;
        }

        // collect writes database nulls as empty text
        private static int? parse(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : int.Parse(value);
    }
}
