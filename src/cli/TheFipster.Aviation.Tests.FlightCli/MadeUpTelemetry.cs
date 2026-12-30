using TheFipster.Aviation.Modules.BlackBox;
using TheFipster.Aviation.Modules.BlackBox.Abstractions;
using Record = TheFipster.Aviation.Domain.BlackBox.Record;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// Delivers the given records and repeats the last one, unless the connection drops.
    /// </summary>
    public sealed class MadeUpTelemetry(params Record[] records) : ITelemetrySource
    {
        private int delivered;

        /// <summary>
        /// How many attempts to connect fail, because the simulator isn't running yet.
        /// </summary>
        public int FailingConnects { get; set; }

        /// <summary>
        /// Drops the connection when all records are delivered. Runs when that happens.
        /// </summary>
        public Action? OnDrop { get; init; }

        /// <summary>
        /// Runs once, when the last record is read.
        /// </summary>
        public Action? AfterLastRecord { get; init; }

        public void Connect()
        {
            if (FailingConnects-- > 0)
                throw new TelemetryException("The simulator isn't running.");
        }

        public Record Read()
        {
            if (delivered >= records.Length && OnDrop != null)
            {
                OnDrop();
                throw new TelemetryException("The simulator was closed.");
            }

            delivered++;
            if (delivered == records.Length)
                AfterLastRecord?.Invoke();

            return records[Math.Min(delivered, records.Length) - 1];
        }

        public void Dispose() { }
    }
}
