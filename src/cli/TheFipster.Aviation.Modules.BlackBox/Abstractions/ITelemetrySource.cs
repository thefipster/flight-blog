using TheFipster.Aviation.Domain.BlackBox;

namespace TheFipster.Aviation.Modules.BlackBox.Abstractions
{
    /// <summary>
    /// Delivers the telemetry of the running simulator, one record at a time.
    /// </summary>
    public interface ITelemetrySource : IDisposable
    {
        /// <summary>
        /// Connects to the simulator. Can be called again after it failed.
        /// </summary>
        /// <exception cref="TelemetryException">The simulator can't be reached. The message tells the pilot why.</exception>
        void Connect();

        /// <summary>
        /// Reads the current values.
        /// </summary>
        /// <exception cref="TelemetryException">The connection dropped.</exception>
        Record Read();
    }
}
