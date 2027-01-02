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

        [Fact]
        public void ProcessingANamedFlightWithoutImport_Fails()
        {
            addFlightWithoutImport();

            var result = sandbox.Run("process", "-d", "EDDL", "-a", "EDDF");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().NotContain("Finished");
        }

        [Fact]
        public void ProcessingAllFlights_SkipsThoseWithoutImport()
        {
            addFlightWithoutImport();

            var result = sandbox.Run("process");

            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain("skipping");
        }

        [Fact]
        public void ExportingAnUnknownAirportType_NamesTheAirport()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights");
            sandbox.AddFolder("site");
            sandbox.AddFile("""[{ "Ident": "EDDL", "Type": "balloonport" }]""", "tour", "Data", "OurAirports", "export", "ourairports.json");
            sandbox.AddSettings(new { DataRoot = "tour", FlogFolder = "site" });

            var result = sandbox.Run("flog");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("EDDL").And.Contain("balloonport");
        }

        [Fact]
        public void SuccessfulSiteBuild_ReturnsZero()
        {
            addSite(buildScript: "exit 0");

            var result = sandbox.Run("build");

            result.ExitCode.Should().Be(0, result.Output);
        }

        [Fact]
        public void FailedSiteBuild_ReturnsNonZero()
        {
            addSite(buildScript: "exit 3");

            var result = sandbox.Run("build");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("failed with exit code 3").And.NotContain("Finished");
        }

        [Fact]
        public void FailedSiteBuild_ShowsTheOutputOfTheFailedStep()
        {
            addSite(buildScript: "echo page.html is broken 1>&2 && exit 3");

            var result = sandbox.Run("build");

            result.ExitCode.Should().NotBe(0);
            result.Output.Split('\n').Should().Contain(line => line.Trim() == "page.html is broken");
        }

        [Fact]
        public void SiteBuildWithoutDocker_SaysThatDockerIsNotRunning()
        {
            addSite(buildScript: "echo npm was started");
            sandbox.AddProgram("docker", "echo failed to connect to the docker API 1>&2\r\nexit /b 1");

            var result = sandbox.Run("build");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("Docker isn't running")
                .And.Contain("failed to connect to the docker API")
                .And.NotContain("npm was started")
                .And.NotContain("Finished");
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

        [Fact]
        public void FormerBuildCommand_IsUnknown()
        {
            addSite(buildScript: "echo npm was started");

            var result = sandbox.Run("jekyll");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("'jekyll' is not recognized").And.NotContain("npm was started");
        }

        private void addFlightWithoutImport()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights", "0001 - EDDL - EDDF");
            sandbox.AddFile("[]", "tour", "Data", "OurAirports", "export", "ourairports.json");
            sandbox.AddSettings(new { DataRoot = "tour" });
        }

        private void addSite(string buildScript)
        {
            sandbox.AddFile($$"""{ "scripts": { "build": "{{buildScript}}" } }""", "site", "package.json");
            sandbox.AddSettings(new { FlogFolder = "site" });
            sandbox.AddProgram("docker", "exit /b 0");
        }
    }
}
