using TheFipster.Aviation.FlightCli.Abstractions;

namespace TheFipster.Aviation.FlightCli.Services
{
    internal static class CommandRunner
    {
        internal static void ExecuteCommand<Tc, To>(Settings settings)
            where Tc : ICommand<To>, new()
            where To : CommandOptions, new()
        {
            var command = new Tc();
            var options = new To();

            command.Run(options, settings);
        }

        internal static Tr ExecuteCommand<Tc, To, Tr>(Settings settings)
            where Tc : ICommand<To, Tr>, new()
            where To : CommandOptions, new()
        {
            var command = new Tc();
            var options = new To();

            var result = command.Run(options, settings);
            return result;
        }

        internal static void ExecuteGenericFlightCommand<Tc, To>(string? departure, string? arrival, Settings settings)
            where Tc : IFlightCommand<To>, new()
            where To : FlightOptions, new()
        {
            var command = new Tc();
            var options = new To();

            options.DepartureAirport = departure;
            options.ArrivalAirport = arrival;

            command.Run(options, settings);
        }

        internal static void ExecuteRequiredFlightCommand<Tc, To>(string departure, string arrival, Settings settings)
            where Tc : IFlightRequiredCommand<To>, new()
            where To : FlightRequiredOptions, new()
        {
            var command = new Tc();
            var options = new To();

            options.DepartureAirport = departure;
            options.ArrivalAirport = arrival;

            command.Run(options, settings);
        }
    }
}
