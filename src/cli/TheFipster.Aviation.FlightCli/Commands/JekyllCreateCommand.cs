using TheFipster.Aviation.Domain.Exceptions;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Extensions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.Modules.Jekyll;

namespace TheFipster.Aviation.FlightCli.Commands
{
    /// <summary>
    /// Takes every file it needs to generate the output files for jekyll.
    /// </summary>
    internal class JekyllCreateCommand : IFlightCommand<JekyllCreateOptions>
    {
        public IEnumerable<Setting> RequiredSettings => [Setting.FlightsFolder, Setting.JekyllFolder, Setting.OurAirportFile];

        public void Run(JekyllCreateOptions options, Settings settings)
        {
            Console.WriteLine("Generating output for Jekyll.");

            var folders = options.GetFlightFolders(settings.FlightsFolder);
            var jekyllExporter = new JekyllExporter(settings.JekyllFolder, settings.OurAirportFile);

            Console.WriteLine("Generating combined output.");
            jekyllExporter.ExportCombined(settings.FlightsFolder);

            Console.WriteLine("Generating per flight output.");
            Parallel.ForEach(folders, folder =>
            {

                try
                {
                    jekyllExporter.ExportFlight(folder);
                    Console.WriteLine($"\t {folder}");
                }
                catch (FileNotFoundException)
                {
                    Console.WriteLine($"\t {folder} - skipping, files missing");
                }
            });
        }
    }
}
