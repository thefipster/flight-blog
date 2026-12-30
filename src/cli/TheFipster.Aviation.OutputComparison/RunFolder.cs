namespace TheFipster.Aviation.OutputComparison
{
    /// <summary>
    /// A temporary folder for everything the comparison writes. It is removed with all its content.
    /// </summary>
    internal sealed class RunFolder : IDisposable
    {
        private readonly string root = Directory.CreateTempSubdirectory("flightcompare-").FullName;

        public string PathTo(string name) => Path.Combine(root, name);

        public void Dispose()
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"The copies in {root} couldn't be removed. Please delete the folder yourself. {ex.Message}");
            }
        }
    }
}
