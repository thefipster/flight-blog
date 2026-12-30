using ImageMagick;
using System.Text.Json;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// A file that isn't the same in both outputs.
    /// </summary>
    /// <param name="Kind">Whether the file changed or exists in one output only.</param>
    /// <param name="File">Path in the output.</param>
    /// <param name="Details">What changed inside the file.</param>
    internal record Difference(string Kind, string File, IReadOnlyList<string> Details);

    /// <summary>
    /// Compares the files of two outputs. Images are compared by width and height, because their encoding depends on the image
    /// library.
    /// </summary>
    internal class OutputComparer(PipelineOutput before, PipelineOutput after)
    {
        // the export writes these in random order, which makes no difference to the map
        private const string UnorderedFile = $"{PipelineOutput.SiteFolder}/assets/api/airports-planned.json";

        private static readonly HashSet<string> imageTypes = new([".png", ".jpg", ".gif"], StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> textTypes = new([".csv", ".html", ".json", ".kml", ".pln", ".txt", ".xml", ".yml"], StringComparer.OrdinalIgnoreCase);

        public IEnumerable<Difference> Compare(CancellationToken cancellation)
        {
            var oldFiles = before.GetFiles().ToHashSet();
            var newFiles = after.GetFiles().ToHashSet();

            return oldFiles.Union(newFiles)
                .Order(StringComparer.Ordinal)
                .AsParallel().AsOrdered().WithCancellation(cancellation)
                .Select(x => !newFiles.Contains(x) ? new Difference("only old", x, [])
                    : !oldFiles.Contains(x) ? new Difference("only new", x, [])
                    : compareFile(x))
                .OfType<Difference>();
        }

        private Difference? compareFile(string file)
        {
            var oldFile = new FileInfo(Path.Combine(before.Folder, file));
            var newFile = new FileInfo(Path.Combine(after.Folder, file));

            // both are still copies of the same original
            if (oldFile.Length == newFile.Length && oldFile.LastWriteTimeUtc == newFile.LastWriteTimeUtc)
                return null;

            var details = imageTypes.Contains(oldFile.Extension) ? compareImages(oldFile, newFile)
                : textTypes.Contains(oldFile.Extension) ? compareTexts(file, oldFile, newFile)
                : compareBytes(oldFile, newFile);

            return details.Count == 0 ? null : new Difference("changed", file, details);
        }

        private static List<string> compareImages(FileInfo oldFile, FileInfo newFile)
        {
            var (oldSize, newSize) = (getImageSize(oldFile), getImageSize(newFile));
            return oldSize == newSize ? [] : [$"size: {oldSize} -> {newSize}"];
        }

        private static string getImageSize(FileInfo file)
        {
            try
            {
                var image = new MagickImageInfo(file);
                return $"{image.Width}x{image.Height}";
            }
            catch (MagickException)
            {
                return "unreadable";
            }
        }

        private static List<string> compareBytes(FileInfo oldFile, FileInfo newFile)
        {
            if (oldFile.Length != newFile.Length)
                return [$"length: {oldFile.Length} -> {newFile.Length} bytes"];

            using var oldStream = new BufferedStream(oldFile.OpenRead(), 1 << 20);
            using var newStream = new BufferedStream(newFile.OpenRead(), 1 << 20);
            for (var position = 0L; position < oldFile.Length; position++)
                if (oldStream.ReadByte() != newStream.ReadByte())
                    return [$"content differs from byte {position}"];

            return [];
        }

        private List<string> compareTexts(string file, FileInfo oldFile, FileInfo newFile)
        {
            var oldText = RunTimes.Remove(File.ReadAllText(oldFile.FullName), before);
            var newText = RunTimes.Remove(File.ReadAllText(newFile.FullName), after);
            if (oldText == newText)
                return [];

            if (oldFile.Extension != ".json")
                return compareLines(oldText, newText);

            try
            {
                var (oldJson, newJson) = (JsonSerializer.Deserialize<JsonElement>(oldText), JsonSerializer.Deserialize<JsonElement>(newText));
                if (file == UnorderedFile)
                {
                    (oldJson, newJson) = (sortItems(oldJson), sortItems(newJson));
                    return JsonComparer.Compare(oldJson, newJson).ToList();
                }

                var details = JsonComparer.Compare(oldJson, newJson).ToList();
                return details.Count > 0 ? details : ["the values are the same, but their order or formatting differs"];
            }
            catch (JsonException)
            {
                return compareLines(oldText, newText);
            }
        }

        private static JsonElement sortItems(JsonElement json)
            => json.ValueKind == JsonValueKind.Array
                ? JsonSerializer.SerializeToElement(json.EnumerateArray().OrderBy(x => x.GetRawText(), StringComparer.Ordinal))
                : json;

        /// <summary>
        /// Lists the lines between the first and the last difference.
        /// </summary>
        private static List<string> compareLines(string oldText, string newText)
        {
            var (oldLines, newLines) = (oldText.Split('\n'), newText.Split('\n'));
            var shorter = Math.Min(oldLines.Length, newLines.Length);

            var start = 0;
            while (start < shorter && oldLines[start] == newLines[start])
                start++;

            var end = 0;
            while (end < shorter - start && oldLines[^(end + 1)] == newLines[^(end + 1)])
                end++;

            return
            [
                .. oldLines[start..^end].Select(x => $"- {x.TrimEnd()}"),
                .. newLines[start..^end].Select(x => $"+ {x.TrimEnd()}"),
            ];
        }
    }
}
