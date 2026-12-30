namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// Shortens values so that they fit in the report.
    /// </summary>
    internal static class Excerpt
    {
        private const int MaxLength = 80;
        private const int LengthBeforeDifference = 20;
        private const string Omission = "...";

        public static string Of(string value) => cut(value, 0);

        /// <summary>
        /// Shortens two values to the part where they start to differ.
        /// </summary>
        public static (string Old, string New) OfDifference(string before, string after)
        {
            if (before.Length <= MaxLength && after.Length <= MaxLength)
                return (before, after);

            var start = Math.Max(0, before.AsSpan().CommonPrefixLength(after) - LengthBeforeDifference);
            return (cut(before, start), cut(after, start));
        }

        private static string cut(string value, int start)
        {
            var rest = value[start..];
            return (start > 0 ? Omission : string.Empty)
                + (rest.Length > MaxLength ? rest[..MaxLength] + Omission : rest);
        }
    }
}
