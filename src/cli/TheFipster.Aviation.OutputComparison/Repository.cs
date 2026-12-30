using System.Formats.Tar;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// Builds versions of the CLI from the git repository in the current folder.
    /// </summary>
    internal class Repository
    {
        private const string SourceFolder = "src/cli";
        private const string CliProject = "TheFipster.Aviation.FlightCli";

        // came with the JSON settings file
        private const string ExampleSettings = $"{SourceFolder}/flightcli.example.json";

        private readonly CancellationToken cancellation;
        private readonly string root;

        public Repository(CancellationToken cancellation)
        {
            this.cancellation = cancellation;
            root = git(Directory.GetCurrentDirectory(), "rev-parse", "--show-toplevel");
        }

        /// <summary>
        /// Returns the commit a branch, tag or commit stands for. Throws if its CLI doesn't read the JSON settings file,
        /// because it would work on the paths compiled into it instead of on the copies.
        /// </summary>
        public string FindCommit(string version)
        {
            var commit = git(root, "rev-parse", "--verify", "--end-of-options", $"{version}^{{commit}}");

            if (git(root, "ls-tree", "--name-only", commit, "--", ExampleSettings) == string.Empty)
                throw new ComparisonException($"Version '{version}' can't be compared, because its CLI doesn't read the JSON settings file yet.");

            return commit;
        }

        public void BuildCommit(string commit, string sourceFolder, string outputFolder)
        {
            Directory.CreateDirectory(sourceFolder);
            ChildProcess.Run("git", ["archive", "--format=tar", commit, "--", SourceFolder], root, stream =>
            {
                TarFile.ExtractToDirectory(stream, sourceFolder, overwriteFiles: false);
                return true;
            }, cancellation);

            build(sourceFolder, outputFolder);
        }

        public void BuildCheckout(string outputFolder)
            => build(root, outputFolder);

        private void build(string folder, string outputFolder)
            // build servers would keep files open that have to be removed afterwards
            => ChildProcess.Run(
                "dotnet",
                ["build", Path.GetFullPath(Path.Combine(folder, SourceFolder, CliProject)), "--configuration", "Release", "--output", outputFolder, "--disable-build-servers", "-verbosity:quiet", "-consoleLoggerParameters:ErrorsOnly"],
                folder,
                cancellation);

        private string git(string folder, params string[] args)
            => ChildProcess.Run("git", args, folder, cancellation).Trim();
    }
}
