// Stands in for flightcli in the comparison tests. The tests replace the version to get one with different output.
using System.Text;
using System.Text.Json;

const string Version = "one";

// a version that ignored --settings would work on the real flights
if (args is not [var verb, "--settings", var settingsFile])
    return 1;

var changed = Version == "two";
var settings = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(settingsFile))!;
var root = Path.GetDirectoryName(settingsFile)!;
var flights = Path.GetFullPath(settings["FlightsFolder"], root);
var site = Path.GetFullPath(settings["JekyllFolder"], root);

if (Version == "broken" && verb == "process")
{
    Console.Error.WriteLine("The engine is on fire.");
    return 1;
}

foreach (var flight in Directory.GetDirectories(flights))
{
    var name = Path.GetFileName(flight);
    var leg = int.Parse(name[..4]);
    var route = name[7..];
    var flightFile = Path.Combine(flight, $"{route} - Flight.json");

    if (verb == "import")
    {
        // like flightcli, keep what an earlier import found
        if (!File.Exists(flightFile))
            File.WriteAllText(flightFile, JsonSerializer.Serialize(new
            {
                Imported = DateTime.UtcNow,
                ImportedLocal = DateTime.Now,
                ImportedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Started = "2022-05-13T14:55:00",
                Fuel = new { Used = changed && leg == 23 ? 1582 : 1581 },
                ScreenshotTimes = Directory.GetFiles(flight, "*.png").Select(x => File.GetCreationTimeUtc(x).Year),
            }));
        if (changed && leg == 31)
            File.Delete(Path.Combine(flight, $"{route} - Created.txt"));
    }

    if (verb == "flog")
    {
        write($"_posts/2022-5-13-{leg}-{route.Replace(" ", "")}.html", post(changed && leg == 2));
        if (changed && leg == 2)
            write("assets/replay/2-landing.mp4", "video");

        // the extra byte at the end changes the encoding, not the picture
        var jpg = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "image.jpg"));
        if (changed && leg == 23)
            write("assets/caps/23/001.jpg", (byte[])[.. jpg, 0]);
        else if (changed && leg == 31)
            write("assets/caps/31/001.jpg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "wider.jpg")));
        else
            write($"assets/caps/{leg}/001.jpg", jpg);
    }
}

if (verb == "flog" && changed)
{
    var newFlight = Directory.CreateDirectory(Path.Combine(flights, "0099 - RCTP - VHHH")).FullName;
    File.WriteAllText(Path.Combine(newFlight, "RCTP - VHHH - Created.txt"), "2024-06-01");
}

if (verb == "flog")
{
    var airports = new[] { "EGLL", "EIDW", "KTEX", "KPGA", "KSEA", "CYBL" }.Select(x => new { name = x }).ToArray();
    Random.Shared.Shuffle(airports);
    write("assets/api/airports-planned.json", JsonSerializer.Serialize(airports));
    File.WriteAllText(Path.Combine(site, "_data", "aircraft.yml"), "flights: 3", new UTF8Encoding(encoderShouldEmitUTF8Identifier: changed));
    write("assets/api/line-milage.json", changed ? """{"x":["EGLL - EIDW"],"y":[380]}""" : """{"x":["EGLL - EIDW"],"y":[379]}""");
}

return 0;

static string post(bool changed)
{
    var lines = Enumerable.Range(1, 20).Select(x => $"waypoint: {x}").ToList();
    lines[0] = changed ? "airac: 2113" : "airac: 2112";
    lines[18] = $"route: {new string('X', 300)} {(changed ? "KENET" : "MEDOG")}";
    if (changed)
        lines.Add("fuel: 1985");
    return string.Join('\n', lines);
}

void write(string path, object content)
{
    var file = Path.Combine(site, path);

    // older versions of flightcli create only these folders themselves
    if (path.StartsWith("assets/caps") || path.StartsWith("assets/replay"))
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

    if (content is byte[] bytes)
        File.WriteAllBytes(file, bytes);
    else
        File.WriteAllText(file, (string)content);
}
