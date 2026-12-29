using System.Diagnostics;
using TheFipster.Aviation.CoreCli;
using TheFipster.Aviation.Domain;
using TheFipster.Aviation.Domain.Simbrief;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.Modules.Simbrief;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class CreateSimbriefFlightCommand : ICommand<CreateSimbriefFlightOptions, Leg>
    {
        private readonly SimbriefDownloader downloader;
        private readonly FileOperations fileOperations;
        private readonly JsonWriter<SimbriefImport> simbriefWriter;

        public CreateSimbriefFlightCommand()
        {
            downloader = new SimbriefDownloader();
            fileOperations = new FileOperations();
            simbriefWriter = new JsonWriter<SimbriefImport>();
        }

        public IEnumerable<Setting> RequiredSettings => [Setting.FlightsFolder, Setting.SimbriefPilotId];

        public Leg Run(CreateSimbriefFlightOptions options, Settings settings)
        {
            Console.WriteLine(CreateSimbriefFlightOptions.Welcome);

            Process.Start("chrome.exe", "https://dispatch.simbrief.com/options/new");

            SimbriefImport flightPlan;
            while (true)
            {
                Console.WriteLine("Please file the flight plan and press ENTER when it is created.");
                Console.ReadLine();

                flightPlan = downloader.DownloadJson(settings.SimbriefPilotId);
                var msg = $"Found flight: {flightPlan.Origin.IcaoCode} - {flightPlan.Destination.IcaoCode}. Is this correct?";
                var confirmation = StdOut.YesNoDecision(msg, false);
                if (confirmation)
                    break;
            }

            Console.WriteLine();
            Console.WriteLine($"Your chosen flight plan will be from {flightPlan.Origin.IcaoCode} to {flightPlan.Destination.IcaoCode}");

            var flightNo = Directory.GetDirectories(settings.FlightsFolder).Count() + 1;
            Leg leg = new Leg(flightNo, flightPlan.Origin.IcaoCode, flightPlan.Destination.IcaoCode);

            var flightPath = fileOperations.CreateFlightFolder(settings.FlightsFolder, leg);
            downloader.DownloadXml(flightPath, settings.SimbriefPilotId);
            downloader.DownloadJson(flightPath, settings.SimbriefPilotId);
            downloader.DownloadKml(flightPath);
            downloader.DownloadMaps(flightPath);
            downloader.DownloadPdf(flightPath);

            return leg;
        }
    }
}
