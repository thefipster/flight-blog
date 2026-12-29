using TheFipster.Aviation.Domain;
using TheFipster.Aviation.FlightCli.Commands;
using TheFipster.Aviation.FlightCli.Options;

namespace TheFipster.Aviation.FlightCli.Services
{
    /// <summary>
    /// The steps every new flight goes through once its folder is created.
    /// </summary>
    internal static class FlightPipeline
    {
        /// <summary>
        /// The settings of all steps in <see cref="Run"/>.
        /// </summary>
        internal static IEnumerable<Setting> RequiredSettings =>
        [
            .. new BlackboxRecorderCommand().RequiredSettings,
            .. new ImportCollectorCommand().RequiredSettings,
            .. new ImportCombinerCommand().RequiredSettings,
            .. new ImportProcessorCommand().RequiredSettings,
            .. new JekyllCreateCommand().RequiredSettings,
            .. new JekyllBuildCommand().RequiredSettings,
        ];

        internal static void Run(Leg leg, Settings settings)
        {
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
