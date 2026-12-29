using TheFipster.Aviation.Domain;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.FlightCli.Services;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class NewDispatchFlightCommand : ICommand<NewDispatchFlightOptions>
    {
        public IEnumerable<Setting> RequiredSettings =>
        [
            .. new CreateSimbriefFlightCommand().RequiredSettings,
            .. new BlackboxRecorderCommand().RequiredSettings,
            .. new ImportCollectorCommand().RequiredSettings,
            .. new ImportCombinerCommand().RequiredSettings,
            .. new ImportProcessorCommand().RequiredSettings,
            .. new JekyllCreateCommand().RequiredSettings,
            .. new JekyllBuildCommand().RequiredSettings,
        ];

        public void Run(NewDispatchFlightOptions options, Settings settings)
        {
            Console.WriteLine(NewDispatchFlightOptions.Welcome);

            // initiate the flight by downloading the latest simbrief dispatch
            var leg = CommandRunner.ExecuteCommand<CreateSimbriefFlightCommand, CreateSimbriefFlightOptions, Leg>(settings);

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
