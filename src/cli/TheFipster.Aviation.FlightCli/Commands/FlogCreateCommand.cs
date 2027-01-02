using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Extensions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.Modules.Flog;

namespace TheFipster.Aviation.FlightCli.Commands
{
    /// <summary>
    /// Takes every file it needs to generate the output files for the flog.
    /// </summary>
    internal class FlogCreateCommand : IFlightCommand<FlogCreateOptions>
    {
        public IEnumerable<Setting> RequiredSettings => [Setting.FlightsFolder, Setting.FlogFolder, Setting.OurAirportFile];

        public void Run(FlogCreateOptions options, Settings settings)
        {
            Console.WriteLine("Generating output for the flog.");

            var folders = options.GetFlightFolders(settings.FlightsFolder);
            var flogExporter = new FlogExporter(settings.FlogFolder, settings.OurAirportFile);

            Console.WriteLine("Generating combined output.");
            flogExporter.ExportCombined(settings.FlightsFolder);

            Console.WriteLine("Generating per flight output.");
            Parallel.ForEach(folders, folder =>
            {

                try
                {
                    flogExporter.ExportFlight(folder);
                    Console.WriteLine($"\t {folder}");
                }
                catch (FileNotFoundException) when (!options.HasFlight())
                {
                    Console.WriteLine($"\t {folder} - skipping, files missing");
                }
            });
        }
    }
}
