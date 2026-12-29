using TheFipster.Aviation.Domain;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.FlightCli.Services;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class NewDispatchFlightCommand : ICommand<NewDispatchFlightOptions>
    {
        public IEnumerable<Setting> RequiredSettings => [.. new CreateSimbriefFlightCommand().RequiredSettings, .. FlightPipeline.RequiredSettings];

        public void Run(NewDispatchFlightOptions options, Settings settings)
        {
            Console.WriteLine(NewDispatchFlightOptions.Welcome);

            // initiate the flight by downloading the latest simbrief dispatch
            var leg = CommandRunner.ExecuteCommand<CreateSimbriefFlightCommand, CreateSimbriefFlightOptions, Leg>(settings);

            FlightPipeline.Run(leg, settings);
        }
    }
}
