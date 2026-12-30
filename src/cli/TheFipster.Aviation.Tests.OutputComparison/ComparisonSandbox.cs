using System.Diagnostics;
using System.Text.Json;

namespace TheFipster.Aviation.Tests.OutputComparison
{
    /// <summary>
    /// Copies of the sample flights with settings that point to them, and a repository with a stand-in for flightcli.
    /// </summary>
    public sealed class ComparisonSandbox : IDisposable
    {
        private const string CliFolder = "repository/src/cli";
        private const string ProjectFolder = $"{CliFolder}/TheFipster.Aviation.FlightCli";

        public ComparisonSandbox()
        {
            Root = Directory.CreateTempSubdirectory("flightcompare-tests-").FullName;
            copyFolder("Samples", "tour");
            Directory.CreateDirectory(PathTo("site"));
            Directory.CreateDirectory(PathTo("temp"));
            File.WriteAllText(PathTo("flightcli.json"), JsonSerializer.Serialize(new { DataRoot = "tour", JekyllFolder = "site" }));
        }

        public string Root { get; }

        /// <summary>
        /// The files the comparison left in the folder for temporary files.
        /// </summary>
        public string[] Leftovers => Directory.GetFileSystemEntries(PathTo("temp"), "flightcompare-*");

        public string PathTo(string path) => Path.Combine(Root, path);

        /// <summary>
        /// Creates the repository, with its stand-in committed as version "one".
        /// </summary>
        public void AddRepository()
        {
            copyFolder("StandIn", ProjectFolder);
            File.WriteAllText(PathTo($"{CliFolder}/flightcli.example.json"), "{}");
            git("init", "--quiet");
            Commit("one");
        }

        /// <summary>
        /// Changes the stand-in without committing it.
        /// </summary>
        public void ChangeVersion(string version)
        {
            var file = PathTo($"{ProjectFolder}/Program.cs");
            File.WriteAllText(file, File.ReadAllText(file).Replace("Version = \"one\"", $"Version = \"{version}\""));
        }

        public void Commit(string tag)
        {
            git("add", ".");
            git("-c", "user.name=Test", "-c", "user.email=test@example.com", "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", tag);
            git("tag", "--no-sign", tag);
        }

        public ComparisonResult Compare(params string[] args)
            => CompareIn(PathTo("repository"), args);

        public ComparisonResult CompareIn(string workingDirectory, params string[] args)
            => run("dotnet", workingDirectory, [Path.Combine(AppContext.BaseDirectory, "flightcompare.dll"), "--settings", PathTo("flightcli.json"), .. args]);

        /// <summary>
        /// Path, content and times of all files that belong to the pilot.
        /// </summary>
        public Dictionary<string, string> Originals()
            => new[] { "tour", "site" }
                .SelectMany(x => Directory.GetFileSystemEntries(PathTo(x), "*", SearchOption.AllDirectories))
                .ToDictionary(x => x, x => File.Exists(x)
                    ? $"{File.GetLastWriteTimeUtc(x):O} {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(x)))}"
                    : "folder");

        public void Dispose()
        {
            // git marks its files read-only
            foreach (var file in Directory.GetFiles(Root, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(Root, recursive: true);
        }

        private void git(params string[] args)
        {
            var result = run("git", PathTo("repository"), args);
            if (result.ExitCode != 0)
                throw new InvalidOperationException(result.Output);
        }

        private ComparisonResult run(string program, string workingDirectory, string[] args)
        {
            var startInfo = new ProcessStartInfo(program, args)
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.Environment["TEMP"] = startInfo.Environment["TMP"] = startInfo.Environment["TMPDIR"] = PathTo("temp");

            using var process = Process.Start(startInfo)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(TimeSpan.FromMinutes(2)))
            {
                process.Kill(entireProcessTree: true);
                throw new TimeoutException($"{program} {string.Join(' ', args)} didn't finish.");
            }

            return new ComparisonResult(process.ExitCode, output.Result + error.Result);
        }

        private void copyFolder(string source, string target)
        {
            var folder = Path.Combine(AppContext.BaseDirectory, source);
            foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                var copy = Path.Combine(PathTo(target), Path.GetRelativePath(folder, file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(file, copy);
            }
        }
    }

    public record ComparisonResult(int ExitCode, string Output);
}
