using TheFipster.Aviation.CoreCli;
using TheFipster.Aviation.Domain;
using TheFipster.Aviation.Domain.BlackBox;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;
using TheFipster.Aviation.Modules.BlackBox;
using TheFipster.Aviation.Modules.BlackBox.Abstractions;
using TheFipster.Aviation.Modules.BlackBox.Components;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class BlackboxRecorderCommand : IFlightRequiredCommand<BlackboxRecorderOptions>
    {
        private readonly Func<ITelemetrySource> createSource;
        private readonly TimeSpan interval;
        private readonly BlackboxOperations blackboxOps = new();
        private readonly FlightFinder finder = new();

        public BlackboxRecorderCommand()
            : this(() => new SimConnectTelemetrySource(), TimeSpan.FromSeconds(1)) { }

        public BlackboxRecorderCommand(Func<ITelemetrySource> createSource, TimeSpan interval)
        {
            this.createSource = createSource;
            this.interval = interval;
        }

        public IEnumerable<Setting> RequiredSettings => [Setting.FlightsFolder];

        public void Run(BlackboxRecorderOptions options, Settings settings)
        {
            var folder = finder.GetFlightFolder(settings.FlightsFolder, options.DepartureAirport, options.ArrivalAirport);
            checkForExistingRecording(folder);

            var flight = new BlackBoxFlight(options.DepartureAirport, options.ArrivalAirport);

            using var source = createSource();
            connect(source);

            using var stop = new CancellationTokenSource();
            var enter = Task.Run(() =>
            {
                Console.ReadLine();
                stop.Cancel();
            });

            var connectionLoss = recordAndSave(source, flight, folder, stop.Token);

            if (flight.Records.Count == 0)
                throw new RecordingException($"Nothing was recorded. {connectionLoss?.Message}".TrimEnd());

            if (connectionLoss != null)
            {
                Console.WriteLine();
                Console.WriteLine($"The recording ended early. {connectionLoss.Message}");
                Console.WriteLine($"{flight.Records.Count} record(s) were saved. Press Enter to continue");
                // the task still waits for the Enter that would have stopped the recording
                enter.Wait();
            }
        }

        private void checkForExistingRecording(string folder)
        {
            // the files are never overwritten, so a second recording would be lost
            var existing = blackboxOps.FindRecording(folder);
            if (existing != null)
                throw new RecordingException($"The flight already has a recording: {existing}. Move its BlackBox files out of the flight folder to record it again.");
        }

        private static void connect(ITelemetrySource source)
        {
            Console.WriteLine("Press Enter to start recording");
            while (true)
            {
                var answer = Console.ReadLine();
                try
                {
                    source.Connect();
                    return;
                }
                // without an answer nobody is there to start the simulator
                catch (TelemetryException ex) when (answer != null)
                {
                    Console.WriteLine();
                    Console.WriteLine(ex.Message);
                    Console.WriteLine("Press Enter to try again, or Ctrl+C to cancel");
                }
            }
        }

        /// <summary>
        /// Returns the reason if the connection dropped; null if the pilot stopped the recording.
        /// </summary>
        private TelemetryException? recordAndSave(ITelemetrySource source, BlackBoxFlight flight, string folder, CancellationToken stop)
        {
            try
            {
                new BlackBoxRecorder(source, interval).Record(record => add(flight, record), stop);
                return null;
            }
            catch (TelemetryException ex)
            {
                return ex;
            }
            finally
            {
                // whatever ends the recording, the flight can't be repeated
                save(folder, flight);
            }
        }

        private void save(string folder, BlackBoxFlight flight)
        {
            if (flight.Records.Count == 0)
                return;

            blackboxOps.WriteJson(folder, flight);
            blackboxOps.WriteCsv(folder, flight);
        }

        private static void add(BlackBoxFlight flight, Record record)
        {
            flight.Records.Add(record);

            // there is no screen to clear when the output goes to a file
            if (!Console.IsOutputRedirected)
                Console.Clear();
            record.Print();
            Console.WriteLine();
            Console.WriteLine();
            Console.WriteLine("Press Enter to stop recording");
        }
    }
}
