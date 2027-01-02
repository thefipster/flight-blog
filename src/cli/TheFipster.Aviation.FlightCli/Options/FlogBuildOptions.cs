using CommandLine;
using TheFipster.Aviation.FlightCli.Abstractions;

namespace TheFipster.Aviation.FlightCli.Options
{
    [Verb(Verb, HelpText = Help)]
    public class FlogBuildOptions : CommandOptions
    {
        public const string Verb = "build";
        public const string Help = "Builds the flog from the exported data.";
        public const string Welcome = "Building the flog";
    }
}
