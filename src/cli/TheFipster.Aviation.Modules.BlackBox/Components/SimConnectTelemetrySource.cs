using SimConnect.NET;
using SimConnect.NET.Events;
using TheFipster.Aviation.Domain.BlackBox;
using TheFipster.Aviation.Modules.BlackBox.Abstractions;

namespace TheFipster.Aviation.Modules.BlackBox.Components
{
    /// <summary>
    /// Reads the telemetry directly from the simulator through SimConnect.
    /// </summary>
    public sealed class SimConnectTelemetrySource : ITelemetrySource
    {
        private const uint PauseEventId = 1;

        // the simulator can hang for 10 seconds and more, and that must not end the recording
        private static readonly TimeSpan responseTimeout = TimeSpan.FromSeconds(30);

        private SimConnectClient? client;
        private CancellationTokenSource simulatorClosed = new();
        private volatile uint pauseFlags;

        public void Connect()
        {
            Dispose();
            simulatorClosed = new CancellationTokenSource();
            pauseFlags = 0;

            // by default, the library writes every message to a log file that it never shortens
            SimConnectLogger.Configure(SimConnectLogger.LogLevel.Warning);

            client = new SimConnectClient("flightcli");
            client.RawMessageReceived += onMessage;
            client.SystemEventReceived += onSystemEvent;

            try
            {
                client.ConnectAsync().GetAwaiter().GetResult();
            }
            catch (SimConnectException ex)
            {
                throw new TelemetryException("The simulator isn't running. Start it and load the flight.", ex);
            }

            client.SimVars.RequestTimeout = responseTimeout;

            // the simulator reports the current state right away, and every change afterwards
            waitFor(client.SubscribeToEventAsync("Pause_EX1", PauseEventId));

            // only an answer shows that the simulator delivers telemetry
            Read();
        }

        public Record Read()
        {
            if (client == null)
                throw new InvalidOperationException("Connect to the simulator before reading.");

            var values = waitFor(client.SimVars.GetAsync<SimulatorValues>(cancellationToken: simulatorClosed.Token));
            return values.ToRecord(DateTimeOffset.Now.ToUnixTimeSeconds(), pauseFlags);
        }

        public void Dispose()
        {
            client?.Dispose();
            client = null;
            simulatorClosed.Dispose();
        }

        private static void waitFor(Task answer)
        {
            try
            {
                answer.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException ex)
            {
                throw new TelemetryException("The simulator was closed.", ex);
            }
            catch (TimeoutException ex)
            {
                throw new TelemetryException("The simulator doesn't respond.", ex);
            }
            catch (SimConnectException ex)
            {
                throw new TelemetryException("The connection to the simulator was lost.", ex);
            }
        }

        private static T waitFor<T>(Task<T> answer)
        {
            waitFor((Task)answer);
            return answer.Result;
        }

        private void onMessage(object? sender, RawSimConnectMessageEventArgs message)
        {
            if (message.MessageId == SimConnectRecvId.Quit)
                simulatorClosed.Cancel();
        }

        private void onSystemEvent(object? sender, SimSystemEventReceivedEventArgs systemEvent)
        {
            if (systemEvent.EventId == PauseEventId)
                pauseFlags = systemEvent.Data;
        }
    }
}
