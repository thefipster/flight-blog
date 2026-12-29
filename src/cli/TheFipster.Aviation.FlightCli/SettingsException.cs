namespace TheFipster.Aviation.FlightCli
{
    /// <summary>
    /// The settings file is missing or unreadable, or one of its settings is missing or invalid.
    /// </summary>
    public class SettingsException : Exception
    {
        public SettingsException(string message) : base(message) { }
        public SettingsException(string message, Exception inner) : base(message, inner) { }
    }
}
