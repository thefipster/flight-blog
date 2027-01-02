namespace TheFipster.Aviation.FlightCli
{
    public enum SettingKind
    {
        Text,
        Folder,
        File
    }

    /// <summary>
    /// Describes a value in the settings file.
    /// </summary>
    /// <param name="Name">Key in the settings file.</param>
    /// <param name="Kind">What the value has to be to be valid.</param>
    /// <param name="PathInDataRoot">Default location inside the data root; null if the setting has no default.</param>
    /// <param name="IsOptional">Whether commands run without a valid value. They handle a missing one themselves.</param>
    /// <param name="FormerName">Key the setting had before it was renamed. It isn't read, only named when the setting is missing.</param>
    public sealed record Setting(string Name, SettingKind Kind, string? PathInDataRoot = null, bool IsOptional = false, string? FormerName = null)
    {
        /// <summary>
        /// The folder that contains the flight data. The settings with a default path are derived from it.
        /// </summary>
        public static readonly Setting DataRoot = new("DataRoot", SettingKind.Folder);

        /// <summary>
        /// This is where all the flights are stored. Each flight gets its own folder.
        /// </summary>
        public static readonly Setting FlightsFolder = new("FlightsFolder", SettingKind.Folder, "Worldtour/Flights");

        /// <summary>
        /// Processed output of the OurAirports data set.
        /// </summary>
        public static readonly Setting OurAirportFile = new("OurAirportFile", SettingKind.File, "Data/OurAirports/export/ourairports.json");

        /// <summary>
        /// Folder for the Navigraph routes and charts.
        /// </summary>
        public static readonly Setting NavigraphFolder = new("NavigraphFolder", SettingKind.Folder, "Data/Navigraph");

        /// <summary>
        /// Folder where the simulator puts the screenshots.
        /// </summary>
        public static readonly Setting ScreenshotFolder = new("ScreenshotFolder", SettingKind.Folder);

        /// <summary>
        /// Root folder of the flog, the site that shows the flights.
        /// </summary>
        public static readonly Setting FlogFolder = new("FlogFolder", SettingKind.Folder, FormerName: "JekyllFolder");

        /// <summary>
        /// SimToolkitPro database, usually called userdata.db. Without it, new flights have no landing details.
        /// </summary>
        public static readonly Setting SimToolkitProDatabaseFile = new("SimToolkitProDatabaseFile", SettingKind.File, IsOptional: true);

        /// <summary>
        /// Pilot ID of the Simbrief account.
        /// </summary>
        public static readonly Setting SimbriefPilotId = new("SimbriefPilotId", SettingKind.Text);
    }
}
