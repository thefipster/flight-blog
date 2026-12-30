using TheFipster.Aviation.FlightCli;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// The pilot's flights and airports. They are only read.
    /// </summary>
    internal class FlightData
    {
        // Output of the import. Every version has to write its own: the import keeps values it finds in an existing file, which
        // would hide what a version no longer writes.
        private const string FlightFileEnding = " - Flight.json";

        // the source and build output of two versions, with room to spare
        private const long SpaceForBuilds = 1_000_000_000;

        private readonly string airportFile;
        private readonly string flightsFolder;
        private readonly List<FileInfo> files;

        public FlightData(Settings settings)
        {
            settings.Check([Setting.FlightsFolder, Setting.OurAirportFile]);
            airportFile = settings.OurAirportFile;
            flightsFolder = settings.FlightsFolder;
            files = new DirectoryInfo(flightsFolder)
                .EnumerateFiles("*", SearchOption.AllDirectories)
                .Where(x => !x.Name.EndsWith(FlightFileEnding))
                .ToList();
            Flights = Directory.GetDirectories(flightsFolder).Select(x => Path.GetFileName(x)).ToList();
        }

        /// <summary>
        /// The names of the flight folders.
        /// </summary>
        public IReadOnlyList<string> Flights { get; }

        /// <summary>
        /// Throws if there isn't enough space for copies of the data and the site files that are made from them.
        /// </summary>
        public void CheckDiskSpace(string folder, int copies)
        {
            // the export copies the replays and converts the screenshots, so it writes less than what is there
            var required = copies * (2 * files.Sum(x => x.Length) + new FileInfo(airportFile).Length) + SpaceForBuilds;
            var available = new DriveInfo(folder).AvailableFreeSpace;

            if (available < required)
                throw new ComparisonException($"There isn't enough disk space for the copies: they need up to {inGigabytes(required)}, but only {inGigabytes(available)} are free in {folder}. Set TEMP to a folder on another drive.");
        }

        public void CopyTo(string targetFlightsFolder, string targetAirportFile, CancellationToken cancellation)
        {
            // also flights without files, which the export has to cope with
            foreach (var flight in Flights)
                Directory.CreateDirectory(Path.Combine(targetFlightsFolder, flight));

            foreach (var file in files)
            {
                cancellation.ThrowIfCancellationRequested();
                copy(file, Path.Combine(targetFlightsFolder, Path.GetRelativePath(flightsFolder, file.FullName)));
            }

            copy(new FileInfo(airportFile), targetAirportFile);
        }

        private static void copy(FileInfo file, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            file.CopyTo(target);

            // a read-only copy could be neither changed nor removed
            File.SetAttributes(target, FileAttributes.Normal);

            // screenshots are matched to a position by the earlier one of the two
            File.SetCreationTimeUtc(target, file.CreationTimeUtc);
            File.SetLastWriteTimeUtc(target, file.LastWriteTimeUtc);
        }

        private static string inGigabytes(long bytes)
            => $"{bytes / 1e9:0.0} GB";
    }
}
