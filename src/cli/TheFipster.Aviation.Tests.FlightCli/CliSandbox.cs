using System.Diagnostics;
using System.Text.Json;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// A temporary folder to run the CLI in, the way the pilot does.
    /// </summary>
    public sealed class CliSandbox : IDisposable
    {
        private const string DefaultSettingsFile = "flightcli.json";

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

        public string AddSettings(object settings, string filename = DefaultSettingsFile)
            => AddFile(JsonSerializer.Serialize(settings), filename);

        public CliResult Run(params string[] args)
            => RunIn(Root, args);

        public CliResult RunIn(string workingDirectory, params string[] args)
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

            using var process = Process.Start(startInfo)!;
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

        public void Dispose() => Directory.Delete(Root, recursive: true);
    }

    public record CliResult(int ExitCode, string Output);
}
