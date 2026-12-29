using TheFipster.Aviation.Domain;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.FlightCli.Services;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class NewManualFlightCommand : ICommand<NewManualFlightOptions>
    {
        public IEnumerable<Setting> RequiredSettings => [.. new CreateNavigraphFlightCommand().RequiredSettings, .. FlightPipeline.RequiredSettings];

        public void Run(NewManualFlightOptions options, Settings settings)
        {
            Console.WriteLine(NewManualFlightOptions.Welcome);

            // initiate the flight with on of the hand crafted kml exports created with navigraph
            var leg = CommandRunner.ExecuteCommand<CreateNavigraphFlightCommand, CreateNavigraphFlightOptions, Leg>(settings);

            FlightPipeline.Run(leg, settings);
        }
    }
}
