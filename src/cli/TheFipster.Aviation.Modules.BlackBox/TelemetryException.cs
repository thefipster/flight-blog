namespace TheFipster.Aviation.Modules.BlackBox
{
    /// <summary>
    /// The telemetry source can't be reached. The message tells the pilot what isn't running.
    /// </summary>
    public class TelemetryException : Exception
    {
        public TelemetryException(string message) : base(message) { }
        public TelemetryException(string message, Exception inner) : base(message, inner) { }
    }
}
