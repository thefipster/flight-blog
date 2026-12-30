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

        // collect writes database nulls as empty text
        private static int? parse(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : int.Parse(value);
    }
}
