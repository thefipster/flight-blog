using TheFipster.Aviation.FlightCli;

namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// Runs two versions of the CLI on copies of all flights and reports what differs in their output.
    /// </summary>
    internal class ComparisonRun(CancellationToken cancellation)
    {
        /// <summary>
        /// Returns the number of files that differ.
        /// </summary>
        public int Execute(Options options)
        {
            var data = new FlightData(new Settings(options.SettingsFile));
            var repository = new Repository(cancellation);
            var oldCommit = repository.FindCommit(options.Old);
            var newCommit = options.New == null ? null : repository.FindCommit(options.New);

            using var folder = new RunFolder();
            data.CheckDiskSpace(folder.PathTo(string.Empty), copies: 2);

            // build both first, because it fails faster than the rest
            Console.WriteLine($"Building the old version: {options.Old} ({oldCommit[..7]})");
            Console.WriteLine($"Building the new version: {(newCommit == null ? "the current checkout" : $"{options.New} ({newCommit[..7]})")}");
            var oldCli = folder.PathTo("old-cli");
            var newCli = newCommit == oldCommit ? oldCli : folder.PathTo("new-cli");
            var oldBuild = Task.Run(() => repository.BuildCommit(oldCommit, folder.PathTo("old-source"), oldCli));
            var newBuild = Task.Run(() =>
            {
                if (newCommit == null)
                    repository.BuildCheckout(newCli);
                else if (newCommit != oldCommit)
                    repository.BuildCommit(newCommit, folder.PathTo("new-source"), newCli);
            });
            Task.WhenAll(oldBuild, newBuild).GetAwaiter().GetResult();

            Console.WriteLine("Old version");
            var before = PipelineOutput.Create(oldCli, data, folder.PathTo("old"), cancellation);
            Console.WriteLine("New version");
            var after = PipelineOutput.Create(newCli, data, folder.PathTo("new"), cancellation);

            Console.WriteLine("Comparing the output");
            var differences = new OutputComparer(before, after).Compare(cancellation).ToList();
            new Report(data.Flights).Print(differences);
            return differences.Count;
        }
    }
}
