namespace TheFipster.Aviation.FlightCli
{
    /// <summary>
    /// The site couldn't be built. The message tells the pilot which step failed.
    /// </summary>
    public class SiteBuildException(string message) : Exception(message);
}
