using TheFipster.Aviation.Domain;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.FlightCli.Services;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class NewManualFlightCommand : ICommand<NewManualFlightOptions>
    {
        public IEnumerable<Setting> RequiredSettings =>
        [
            .. new CreateNavigraphFlightCommand().RequiredSettings,
            .. new BlackboxRecorderCommand().RequiredSettings,
            .. new ImportCollectorCommand().RequiredSettings,
            .. new ImportCombinerCommand().RequiredSettings,
            .. new ImportProcessorCommand().RequiredSettings,
            .. new JekyllCreateCommand().RequiredSettings,
            .. new JekyllBuildCommand().RequiredSettings,
        ];

        public void Run(NewManualFlightOptions options, Settings settings)
        {
            Console.WriteLine(NewManualFlightOptions.Welcome);

            // initiate the flight with on of the hand crafted kml exports created with navigraph
            var leg = CommandRunner.ExecuteCommand<CreateNavigraphFlightCommand, CreateNavigraphFlightOptions, Leg>(settings);

            // record the flight
            CommandRunner.ExecuteRequiredFlightCommand<BlackboxRecorderCommand, BlackboxRecorderOptions>(leg.From, leg.To, settings);

            // get everything together
            CommandRunner.ExecuteRequiredFlightCommand<ImportCollectorCommand, ImportCollectorOptions>(leg.From, leg.To, settings);
            CommandRunner.ExecuteGenericFlightCommand<ImportCombinerCommand, ImportCombinerOptions>(leg.From, leg.To, settings);
            CommandRunner.ExecuteGenericFlightCommand<ImportProcessorCommand, ImportProcessorOptions>(leg.From, leg.To, settings);

            // generate the flog
            CommandRunner.ExecuteGenericFlightCommand<JekyllCreateCommand, JekyllCreateOptions>(leg.From, leg.To, settings);
            CommandRunner.ExecuteCommand<JekyllBuildCommand, JekyllBuildOptions>(settings);
        }
    }
}
