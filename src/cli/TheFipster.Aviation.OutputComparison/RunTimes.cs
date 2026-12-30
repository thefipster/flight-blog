using System.Globalization;
using System.Text.RegularExpressions;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// Recognises timestamps of the run itself, which differ every time. Those of the flights are older and stay.
    /// </summary>
    internal static partial class RunTimes
    {
        private const string Placeholder = "(time of the run)";

        // a number, so that JSON stays valid
        private const string NumberPlaceholder = "0";

        /// <summary>
        /// Replaces every timestamp between start and end of the run.
        /// </summary>
        public static string Remove(string text, PipelineOutput output)
        {
            // timestamps are often cut to full seconds
            var from = output.Started.AddSeconds(-1);
            var to = output.Finished.AddSeconds(1);

            text = isoTime().Replace(text, x => isDuringRun(parseIso(x.Value)) ? Placeholder : x.Value);
            return unixTime().Replace(text, x => isDuringRun(parseUnix(x.Value)) ? NumberPlaceholder : x.Value);

            bool isDuringRun(IEnumerable<DateTime> times) => times.Any(x => x >= from && x <= to);
        }

        // without an offset it can be meant as UTC or as local time
        private static IEnumerable<DateTime> parseIso(string value)
        {
            foreach (var assumed in new[] { DateTimeStyles.AssumeUniversal, DateTimeStyles.AssumeLocal })
                if (DateTime.TryParse(value, CultureInfo.InvariantCulture, assumed | DateTimeStyles.AdjustToUniversal, out var time))
                    yield return time;
        }

        private static IEnumerable<DateTime> parseUnix(string value)
        {
            var number = long.Parse(value, CultureInfo.InvariantCulture);
            yield return (value.Length == 13 ? DateTimeOffset.FromUnixTimeMilliseconds(number) : DateTimeOffset.FromUnixTimeSeconds(number)).UtcDateTime;
        }

        [GeneratedRegex(@"\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}:\d{2}(\.\d+)?(Z|[+-]\d{2}:\d{2})?")]
        private static partial Regex isoTime();

        [GeneratedRegex(@"(?<![\d.])(\d{13}|\d{10})(?![\d.])")]
        private static partial Regex unixTime();
    }
}
