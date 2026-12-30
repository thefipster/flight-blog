using System.Text.RegularExpressions;
using TheFipster.Aviation.CoreCli;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// Prints the differences per flight.
    /// </summary>
    internal partial class Report(IReadOnlyList<string> flights)
    {
        private const string AllFlights = "All flights";
        private const int MaxDetails = 10;
        private const int MaxDetailLength = 160;

        private readonly Dictionary<int, string> flightsByLeg = flights
            .GroupBy(new FlightMeta().GetLeg)
            .ToDictionary(x => x.Key, x => x.First());

        public void Print(IReadOnlyCollection<Difference> differences)
        {
            var groups = differences.GroupBy(x => getFlight(x.File)).ToDictionary(x => x.Key);

            foreach (var name in flights.Order(StringComparer.Ordinal).Append(AllFlights))
                if (groups.TryGetValue(name, out var group))
                    print(name, group);

            Console.WriteLine();
            Console.WriteLine(differences.Count == 0
                ? $"No differences in {flights.Count} flights."
                : $"{differences.Count} files differ. Compared {flights.Count} flights, {groups.Keys.Count(x => x != AllFlights)} of them have differences.");
        }

        private static void print(string name, IEnumerable<Difference> differences)
        {
            Console.WriteLine();
            Console.WriteLine(name);
            foreach (var difference in differences)
            {
                Console.WriteLine($"  {difference.Kind,-8}  {difference.File}");
                foreach (var detail in difference.Details.Take(MaxDetails))
                    Console.WriteLine($"      {(detail.Length > MaxDetailLength ? detail[..MaxDetailLength] + "..." : detail)}");
                if (difference.Details.Count > MaxDetails)
                    Console.WriteLine($"      and {difference.Details.Count - MaxDetails} more");
            }
        }

        private string getFlight(string file)
        {
            var segments = file.Split('/');
            if (segments[0] == PipelineOutput.FlightsFolder)
                return segments.Length > 2 ? segments[1] : AllFlights;

            var match = siteFileOfFlight().Match(file);
            return match.Success && flightsByLeg.TryGetValue(int.Parse(match.Groups["leg"].Value), out var flight)
                ? flight
                : AllFlights;
        }

        [GeneratedRegex(@"^site/(_posts/\d+-\d+-\d+-|assets/api/flights/|assets/caps/|assets/replay/)(?<leg>\d+)[-/]")]
        private static partial Regex siteFileOfFlight();
    }
}
