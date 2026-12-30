using FluentAssertions;

namespace TheFipster.Aviation.Tests.OutputComparison
{
    /// <summary>
    /// Compares the real CLI on the sample flights. The other tests use a stand-in.
    /// </summary>
    public class RealCliTests : IDisposable
    {
        private readonly ComparisonSandbox sandbox = new();

        public void Dispose() => sandbox.Dispose();

        [Fact]
        public void RealCli_ComparedWithItself_HasNoDifferences()
        {
            var result = sandbox.CompareIn(AppContext.BaseDirectory, "--old", "HEAD", "--new", "HEAD");

            result.ExitCode.Should().Be(0, result.Output);
            result.Output.Should().Contain("No differences in 3 flights");
        }
    }
}
