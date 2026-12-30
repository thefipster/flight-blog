using System.Collections.Concurrent;

namespace TheFipster.Aviation.Tests.FlightCli
{
    /// <summary>
    /// Console input that waits for the test to press Enter, the way the CLI waits for the pilot.
    /// </summary>
    public sealed class Pilot : TextReader
    {
        private readonly BlockingCollection<string> lines = [];

        public void PressEnter() => lines.Add(string.Empty);

        /// <summary>
        /// Ends the input, as in a script that doesn't answer.
        /// </summary>
        public void Leave() => lines.CompleteAdding();

        public override string? ReadLine()
            => lines.TryTake(out var line, TimeSpan.FromSeconds(5)) ? line : null;
    }
}
