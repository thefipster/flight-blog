using FluentAssertions;

namespace TheFipster.Aviation.Tests.FlightCli
{
    public class ExitCodeTests : IDisposable
    {
        private readonly CliSandbox sandbox = new();

        public void Dispose() => sandbox.Dispose();

        [Fact]
        public void SuccessfulCommand_ReturnsZero()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights");
            sandbox.AddSettings(new { DataRoot = "tour" });

            var result = sandbox.Run("scan");

            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain("Finished");
        }

        [Fact]
        public void FailedCommand_ReturnsNonZero()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights");
            sandbox.AddSettings(new { DataRoot = "tour" });

            var result = sandbox.Run("scan", "-d", "EDDL", "-a", "EDDF");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("Couldn't find flight from EDDL to EDDF").And.NotContain("Finished");
        }

        [Theory]
        [InlineData("exit 0", true)]
        [InlineData("exit 3", false)]
        public void SiteBuild_PassesOnTheResultOfNpm(string buildScript, bool succeeds)
        {
            sandbox.AddFile($$"""{ "scripts": { "build": "{{buildScript}}" } }""", "site", "package.json");
            sandbox.AddSettings(new { JekyllFolder = "site" });

            var result = sandbox.Run("jekyll");

            (result.ExitCode == 0).Should().Be(succeeds, result.Output);
        }

        [Theory]
        [InlineData("--help", true)]
        [InlineData("--version", true)]
        [InlineData("nonsense", false)]
        public void ArgumentsWithoutCommand_FailUnlessHelpWasAskedFor(string argument, bool succeeds)
        {
            var result = sandbox.Run(argument);

            (result.ExitCode == 0).Should().Be(succeeds, result.Output);
        }
    }
}
