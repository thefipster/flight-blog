using CommandLine;
using TheFipster.Aviation.FlightCli.Abstractions;

namespace TheFipster.Aviation.FlightCli.Options
{
    [Verb("record", HelpText = "Record a flight in Microsoft Flight Simulator via FSUIPC7.")]
    public class BlackboxRecorderOptions : FlightRequiredOptions { }
}
