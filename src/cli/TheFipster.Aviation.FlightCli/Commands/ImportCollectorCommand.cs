using TheFipster.Aviation.CoreCli;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Extensions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.Modules.SimToolkitPro;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class ImportCollectorCommand : IFlightRequiredCommand<ImportCollectorOptions>
    {
        private readonly FileOperations fileOperations;
        private readonly StkpOps stkpOps;

        public ImportCollectorCommand()
        {
            fileOperations = new FileOperations();
            stkpOps = new StkpOps();
        }

        public IEnumerable<Setting> RequiredSettings => [Setting.FlightsFolder, Setting.SimToolkitProDatabaseFile, Setting.NavigraphFolder, Setting.ScreenshotFolder];

        public void Run(ImportCollectorOptions options, Settings settings)
        {
            Console.WriteLine(ImportCollectorOptions.Welcome);

            var folder = options.GetFlightFolder(settings.FlightsFolder);

            // simtoolkitpro
            var stkpFlight = stkpOps.ReadFlight(settings.SimToolkitProDatabaseFile, options.DepartureAirport, options.ArrivalAirport);
            stkpOps.WriteFlight(folder, stkpFlight);

            // navigraph charts
            var chartFiles = fileOperations.CollectFiles(settings.NavigraphFolder, "*.pdf");
            fileOperations.MoveFiles(chartFiles, folder);

            // screenshots
            var imageFiles = fileOperations.CollectFiles(settings.ScreenshotFolder, "*.png");
            fileOperations.MoveScreenshots(imageFiles, folder, options.DepartureAirport, options.ArrivalAirport);
        }
    }
}
