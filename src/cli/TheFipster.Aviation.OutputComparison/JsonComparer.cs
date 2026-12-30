using System.Text.Json;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// Lists the values that differ between two JSON documents.
    /// </summary>
    internal static class JsonComparer
    {
        public static IEnumerable<string> Compare(JsonElement before, JsonElement after, string path = "")
        {
            if (before.ValueKind == JsonValueKind.Object && after.ValueKind == JsonValueKind.Object)
                return compareObjects(before, after, path);

            if (before.ValueKind == JsonValueKind.Array && after.ValueKind == JsonValueKind.Array)
                return compareArrays(before, after, path);

            return before.GetRawText() == after.GetRawText()
                ? []
                : [$"{path}: {before.GetRawText()} -> {after.GetRawText()}"];
        }

        private static IEnumerable<string> compareObjects(JsonElement before, JsonElement after, string path)
        {
            var prefix = path == string.Empty ? path : path + ".";

            foreach (var property in before.EnumerateObject())
                if (after.TryGetProperty(property.Name, out var other))
                    foreach (var difference in Compare(property.Value, other, prefix + property.Name))
                        yield return difference;
                else
                    yield return $"{prefix}{property.Name}: only old, {property.Value.GetRawText()}";

            foreach (var property in after.EnumerateObject())
                if (!before.TryGetProperty(property.Name, out _))
                    yield return $"{prefix}{property.Name}: only new, {property.Value.GetRawText()}";
        }

        private static IEnumerable<string> compareArrays(JsonElement before, JsonElement after, string path)
        {
            var (oldLength, newLength) = (before.GetArrayLength(), after.GetArrayLength());
            if (oldLength != newLength)
                yield return $"{path}: {oldLength} -> {newLength} items";

            var index = 0;
            foreach (var (oldItem, newItem) in before.EnumerateArray().Zip(after.EnumerateArray()))
                foreach (var difference in Compare(oldItem, newItem, $"{path}[{index++}]"))
                    yield return difference;
        }
    }
}
