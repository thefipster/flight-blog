using System.Diagnostics;
using System.Text.Json;
using FluentAssertions;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// A temporary folder to run the CLI in, the way the pilot does.
    /// </summary>
    public sealed class CliSandbox : IDisposable
    {
        private const string DefaultSettingsFile = "flightcli.json";
        private const string ProgramFolder = "programs";
        private const string OnePixelPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

        public CliSandbox()
        {
            Root = Directory.CreateTempSubdirectory("flightcli-tests-").FullName;
        }

        public string Root { get; }

        public string PathTo(params string[] segments)
            => Path.Combine([Root, .. segments]);

        public string AddFolder(params string[] segments)
            => Directory.CreateDirectory(PathTo(segments)).FullName;

        public string AddFile(string content, params string[] segments)
        {
            var path = PathTo(segments);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            return path;
        }

        /// <summary>
        /// Adds a valid image of one pixel.
        /// </summary>
        public string AddPng(params string[] segments)
        {
            var path = AddFile(string.Empty, segments);
            File.WriteAllBytes(path, Convert.FromBase64String(OnePixelPng));
            return path;
        }

        /// <summary>
        /// A file of a flight like "0002 - EGLL - EIDW", whose name starts with the airports.
        /// </summary>
        public string PathInFlight(string dataRoot, string flight, string file)
        {
            var airports = flight["0002 - ".Length..];
            return PathTo(dataRoot, "Worldtour", "Flights", flight, $"{airports} - {file}");
        }

        public void AddScreenshot(string dataRoot, string flight, long takenAtUnixSeconds)
        {
            var file = AddPng(PathInFlight(dataRoot, flight, "Screenshot - 1.png"));
            File.SetLastWriteTimeUtc(file, DateTimeOffset.FromUnixTimeSeconds(takenAtUnixSeconds).UtcDateTime);
        }

        public static JsonElement ReadJson(string file)
            => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(file));

        /// <summary>
        /// Copies the sample flights and airports, laid out like the pilot's data root.
        /// </summary>
        public void AddSamples(params string[] dataRoot)
        {
            var samples = Path.Combine(AppContext.BaseDirectory, "Samples");
            foreach (var file in Directory.GetFiles(samples, "*", SearchOption.AllDirectories))
            {
                var target = PathTo([.. dataRoot, Path.GetRelativePath(samples, file)]);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
        }

        public string AddSettings(object settings, string filename = DefaultSettingsFile)
            => AddFile(JsonSerializer.Serialize(settings), filename);

        /// <summary>
        /// Adds a batch file that the CLI finds before any installed program with the same name.
        /// </summary>
        public void AddProgram(string name, string script)
            => AddFile($"@echo off\r\n{script}\r\n", ProgramFolder, $"{name}.cmd");

        public CliResult Run(params string[] args)
            => RunIn(Root, args);

        public CliResult RunIn(string workingDirectory, params string[] args)
            => run(workingDirectory, input: string.Empty, args);

        /// <summary>
        /// Runs a command that asks questions and answers them with the input, one line per question.
        /// </summary>
        public CliResult RunWithInput(string input, params string[] args)
            => run(Root, input, args);

        /// <summary>
        /// Runs a command that is a step of the test and has to succeed.
        /// </summary>
        public void RunSuccessfully(string verb)
        {
            var result = Run(verb);
            result.ExitCode.Should().Be(0, $"{verb} should succeed, but printed: {result.Output}");
        }

        public void Dispose() => Directory.Delete(Root, recursive: true);

        private CliResult run(string workingDirectory, string input, string[] args)
        {
            var startInfo = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "flightcli.dll"));
            foreach (var arg in args)
                startInfo.ArgumentList.Add(arg);
            startInfo.Environment["PATH"] = PathTo(ProgramFolder) + Path.PathSeparator + startInfo.Environment["PATH"];

            using var process = Process.Start(startInfo)!;
            process.StandardInput.Write(input);
            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(TimeSpan.FromSeconds(60)))
            {
                process.Kill(entireProcessTree: true);
                throw new TimeoutException($"flightcli {string.Join(' ', args)} didn't finish.");
            }

            return new CliResult(process.ExitCode, output.Result + error.Result);
        }
    }

    public record CliResult(int ExitCode, string Output);
}
