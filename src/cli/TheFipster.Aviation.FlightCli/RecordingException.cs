namespace TheFipster.Aviation.FlightCli
{
    /// <summary>
    /// The flight couldn't be recorded. The message tells the pilot why.
    /// </summary>
    public class RecordingException(string message) : Exception(message);
}
