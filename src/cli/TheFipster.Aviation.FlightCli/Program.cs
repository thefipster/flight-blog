using System.Reflection;
using CommandLine;
using TheFipster.Aviation.FlightCli;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Commands;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.Modules.BlackBox;

//args = new[] { "cmd" };
//   , "-d", "EDDL", "-a", "EDDL"
//   , "-i", "E:\\aviation\\Data\\OurAirports\\import", "-o", "E:\\aviation\\Data\\OurAirports\\export"
//   , "-w", "400", "-h", "300"
//args = new[] { "flog", "-d", "RJTT", "-a", "RJBE" };

const int Success = 0;
const int Failure = 1;

try
{
    return executeCommand(args);
}
catch (Exception ex) when (ex is SettingsException or SiteBuildException or RecordingException or TelemetryException)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine(ex.Message);
    return Failure;
}
catch (Exception ex)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine("Exception");
    Console.Error.WriteLine();
    Console.Error.WriteLine(ex.GetType().Name);
    Console.Error.WriteLine(ex.Message);
    Console.Error.WriteLine(ex.StackTrace);
    return Failure;
}

static IEnumerable<Type> findTypesByAttribute<T>() where T : Attribute
{
    foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
        if (type.GetCustomAttribute<T>(true) != null)
            yield return type;
}

static IEnumerable<Type> findTypesByInheritance<T>() where T : class
{
    foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
        if (typeof(T).IsAssignableFrom(type))
            yield return type;
}

static int executeCommand(string[] args)
{
    var optionTypes = findTypesByAttribute<VerbAttribute>().OrderBy(x => x.FullName).ToArray();
    var exitCode = Success;

    Parser.Default.ParseArguments(args, optionTypes)
        .WithParsed<NewManualFlightOptions>(options => run(new NewManualFlightCommand(), options))
        .WithParsed<CreateNavigraphFlightOptions>(options => runWithResult(new CreateNavigraphFlightCommand(), options))

        .WithParsed<NewDispatchFlightOptions>(options => run(new NewDispatchFlightCommand(), options))
        .WithParsed<CreateSimbriefFlightOptions>(options => runWithResult(new CreateSimbriefFlightCommand(), options))

        .WithParsed<BlackboxRecorderOptions>(options => run(new BlackboxRecorderCommand(), options))

        .WithParsed<ImportCollectorOptions>(options => run(new ImportCollectorCommand(), options))
        .WithParsed<ImportCombinerOptions>(options => run(new ImportCombinerCommand(), options))
        .WithParsed<ImportProcessorOptions>(options => run(new ImportProcessorCommand(), options))

        .WithParsed<JekyllCreateOptions>(options => run(new JekyllCreateCommand(), options))
        .WithParsed<JekyllBuildOptions>(options => run(new JekyllBuildCommand(), options))

        .WithParsed<OurAirportsFilterOptions>(options => run(new OurAirportsFilterCommand(), options))
        .WithParsed<ScanFolderOptions>(options => run(new ScanFolderCommand(), options))

        .WithNotParsed(errors => exitCode = errors.IsHelp() || errors.IsVersion() ? Success : Failure);

    return exitCode;
}

static void run<T>(ICommand<T> command, T options) where T : CommandOptions
{
    command.Run(options, prepareSettings(command, options));
    printFinished();
}

static void runWithResult<T, Tr>(ICommand<T, Tr> command, T options) where T : CommandOptions
{
    command.Run(options, prepareSettings(command, options));
    printFinished();
}

static Settings prepareSettings(ICommand command, CommandOptions options)
{
    var settings = new Settings(options.SettingsFile);
    settings.Check(command.RequiredSettings);
    return settings;
}

static void printFinished()
{
    Console.WriteLine();
    Console.WriteLine("Finished");
}
