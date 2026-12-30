using CommandLine;
using TheFipster.Aviation.FlightCli;
using TheFipster.Aviation.OutputComparison;

// the same as diff
const int NoDifferences = 0;
const int Differences = 1;
const int Failure = 2;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    // stop in an orderly way, so that the copies are removed
    e.Cancel = true;
    cancellation.Cancel();
};

try
{
    return Parser.Default.ParseArguments<Options>(args).MapResult(
        options => new ComparisonRun(cancellation.Token).Execute(options) > 0 ? Differences : NoDifferences,
        errors => errors.IsHelp() || errors.IsVersion() ? NoDifferences : Failure);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Cancelled.");
    return Failure;
}
catch (Exception ex) when (ex is ComparisonException or SettingsException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine(ex.Message);
    return Failure;
}
catch (Exception ex)
{
    // an unhandled exception would leave the copies behind
    Console.Error.WriteLine();
    Console.Error.WriteLine(ex);
    return Failure;
}
