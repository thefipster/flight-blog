namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// Lists the lines that differ between two texts.
    /// </summary>
    internal static class TextComparer
    {
        // the table for the comparison needs this many entries at most
        private const long MaxTableSize = 25_000_000;

        public static IEnumerable<string> Compare(string before, string after)
        {
            var oldLines = before.Split('\n');
            var newLines = after.Split('\n');

            // most of the text is the same, so this leaves little to compare
            var shorter = Math.Min(oldLines.Length, newLines.Length);
            var start = 0;
            while (start < shorter && oldLines[start] == newLines[start])
                start++;
            var end = 0;
            while (end < shorter - start && oldLines[^(end + 1)] == newLines[^(end + 1)])
                end++;

            return compareLines(oldLines[start..^end], newLines[start..^end]);
        }

        private static IEnumerable<string> compareLines(string[] oldLines, string[] newLines)
        {
            if ((long)oldLines.Length * newLines.Length > MaxTableSize)
                return describe(oldLines, newLines);

            var common = countCommonLines(oldLines, newLines);
            var details = new List<string>();
            var removed = new List<string>();
            var added = new List<string>();
            var (i, j) = (0, 0);
            while (i < oldLines.Length || j < newLines.Length)
            {
                if (i < oldLines.Length && j < newLines.Length && oldLines[i] == newLines[j])
                {
                    details.AddRange(describe(removed, added));
                    removed.Clear();
                    added.Clear();
                    i++;
                    j++;
                }
                else if (j == newLines.Length || (i < oldLines.Length && common[i + 1, j] >= common[i, j + 1]))
                    removed.Add(oldLines[i++]);
                else
                    added.Add(newLines[j++]);
            }

            details.AddRange(describe(removed, added));
            return details;
        }

        /// <summary>
        /// Counts how many lines the texts have in common, in the same order, from every pair of lines to the end.
        /// </summary>
        private static int[,] countCommonLines(string[] oldLines, string[] newLines)
        {
            var common = new int[oldLines.Length + 1, newLines.Length + 1];
            for (var i = oldLines.Length - 1; i >= 0; i--)
                for (var j = newLines.Length - 1; j >= 0; j--)
                    common[i, j] = oldLines[i] == newLines[j]
                        ? common[i + 1, j + 1] + 1
                        : Math.Max(common[i + 1, j], common[i, j + 1]);

            return common;
        }

        // removed and added lines in the same place are usually the same line before and after
        private static IEnumerable<string> describe(IReadOnlyList<string> removed, IReadOnlyList<string> added)
        {
            for (var i = 0; i < Math.Max(removed.Count, added.Count); i++)
            {
                if (i < removed.Count && i < added.Count)
                {
                    var (oldLine, newLine) = Excerpt.OfDifference(removed[i], added[i]);
                    yield return $"- {oldLine}";
                    yield return $"+ {newLine}";
                }
                else if (i < removed.Count)
                    yield return $"- {Excerpt.Of(removed[i])}";
                else
                    yield return $"+ {Excerpt.Of(added[i])}";
            }
        }
    }
}
