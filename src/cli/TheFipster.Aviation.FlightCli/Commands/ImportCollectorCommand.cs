using System.Data.Common;
using TheFipster.Aviation.CoreCli;
using TheFipster.Aviation.Domain;
using TheFipster.Aviation.Domain.Enums;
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
        private readonly FlightFileScanner scanner;

        public ImportCollectorCommand()
        {
            fileOperations = new FileOperations();
            stkpOps = new StkpOps();
            scanner = new FlightFileScanner();
        }

        public IEnumerable<Setting> RequiredSettings => [Setting.FlightsFolder, Setting.SimToolkitProDatabaseFile, Setting.NavigraphFolder, Setting.ScreenshotFolder];

        public void Run(ImportCollectorOptions options, Settings settings)
        {
            Console.WriteLine(ImportCollectorOptions.Welcome);

            var folder = options.GetFlightFolder(settings.FlightsFolder);

            collectSimToolkitPro(options, settings.SimToolkitProDatabaseFile, folder);

            // navigraph charts
            var chartFiles = fileOperations.CollectFiles(settings.NavigraphFolder, "*.pdf");
            fileOperations.MoveFiles(chartFiles, folder);

            // screenshots
            var imageFiles = fileOperations.CollectFiles(settings.ScreenshotFolder, "*.png");
            fileOperations.MoveScreenshots(imageFiles, folder, options.DepartureAirport, options.ArrivalAirport);
        }

        private void collectSimToolkitPro(ImportCollectorOptions options, string? databaseFile, string folder)
        {
            if (scanner.GetFiles(folder, FileTypes.SimToolkitProJson).Any())
            {
                StdOut.Write(1, Emoji.GreenCircle, "The flight already has a SimToolkitPro export.");
                return;
            }

            if (databaseFile == null)
            {
                warnAboutMissingLandingDetails($"The setting '{Setting.SimToolkitProDatabaseFile.Name}' is not set.");
                return;
            }

            if (!File.Exists(databaseFile))
            {
                warnAboutMissingLandingDetails($"The database doesn't exist: {databaseFile}");
                return;
            }

            try
            {
                var stkpFlight = stkpOps.ReadFlight(databaseFile, options.DepartureAirport, options.ArrivalAirport);
                if (stkpFlight == null)
                {
                    warnAboutMissingLandingDetails($"The database has no flight from {options.DepartureAirport} to {options.ArrivalAirport}.");
                    return;
                }

                if (stkpFlight.Landing == null)
                    warnAboutMissingLandingDetails("The database has no landing for the flight.");

                stkpOps.WriteFlight(folder, stkpFlight);
            }
            catch (DbException ex)
            {
                warnAboutMissingLandingDetails($"The database can't be read: {databaseFile} ({ex.Message})");
            }
        }

        private static void warnAboutMissingLandingDetails(string reason)
            => StdOut.Write(1, Emoji.YellowCircle, $"The landing details will be missing. {reason}");
    }
}
