using FluentAssertions;

namespace TheFipster.Aviation.Tests.FlightCli
{
    public class SettingsTests : IDisposable
    {
        private const string FlightName = "0001 - EDDL - EDDF";

        private readonly CliSandbox sandbox = new();

        public void Dispose() => sandbox.Dispose();

        [Theory]
        [InlineData("new")]
        [InlineData("navigraph")]
        [InlineData("dispatch")]
        [InlineData("simbrief")]
        [InlineData("record", "-d", "EDDL", "-a", "EDDF")]
        [InlineData("collect", "-d", "EDDL", "-a", "EDDF")]
        [InlineData("import")]
        [InlineData("process")]
        [InlineData("flog")]
        [InlineData("build")]
        [InlineData("scan")]
        public void MissingSettingsFile_FailsAndNamesTheFile(params string[] command)
        {
            var result = sandbox.Run([.. command, "--settings", "nowhere.json"]);

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain(sandbox.PathTo("nowhere.json"));
            result.Output.Should().NotContain("   at ", "the pilot shouldn't have to read a stack trace");
            result.Output.Should().NotContain("Finished");
        }

        [Fact]
        public void MissingDefaultSettingsFile_FailsAndExplainsWhatToDo()
        {
            var result = sandbox.Run("scan");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("flightcli.json").And.Contain("flightcli.example.json").And.Contain("--settings");
        }

        [Fact]
        public void InvalidSettingsFile_FailsAndNamesTheFile()
        {
            var file = sandbox.AddFile("{ not json", "flightcli.json");

            var result = sandbox.Run("scan");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain(file);
            result.Output.Should().NotContain("   at ");
        }

        [Fact]
        public void EmptySettingsPath_FailsWithoutStackTrace()
        {
            var result = sandbox.Run("scan", "--settings", "");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("--settings").And.NotContain("   at ");
        }

        [Fact]
        public void UnreadableSettingsFile_FailsAndNamesTheFile()
        {
            var file = sandbox.AddSettings(new { DataRoot = "tour" });
            using var locked = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None);

            var result = sandbox.Run("scan");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain(file).And.NotContain("   at ");
        }

        [Fact]
        public void DotPrefixedSettingsFile_IsRead()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights", FlightName);
            sandbox.AddSettings(new { DataRoot = "tour" }, ".flightcli.json");

            var result = sandbox.Run("scan", "--settings", ".flightcli.json");

            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain(FlightName);
        }

        [Fact]
        public void DefaultSettingsFile_IsFoundFromSubfolders()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights", FlightName);
            sandbox.AddSettings(new { DataRoot = sandbox.PathTo("tour") });

            var result = sandbox.RunIn(sandbox.AddFolder("bin", "Debug"), "scan");

            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain(FlightName);
        }

        [Fact]
        public void PassedSettingsFile_WinsOverTheDefaultOne()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights", FlightName);
            sandbox.AddSettings(new { DataRoot = "elsewhere" });
            var file = sandbox.AddSettings(new { DataRoot = "tour" }, "other.json");

            var result = sandbox.Run("scan", "--settings", file);

            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain(FlightName);
        }

        [Fact]
        public void MissingSetting_FailsAndNamesTheSetting()
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights");
            sandbox.AddSettings(new { DataRoot = "tour", FlogFolder = " " });

            var result = sandbox.Run("build");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("'FlogFolder' is missing");
        }

        [Theory]
        [InlineData("flog")]
        [InlineData("build")]
        public void SettingWithItsOldName_FailsAndNamesBoth(string command)
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights");
            sandbox.AddFolder("site");
            sandbox.AddSettings(new { DataRoot = "tour", JekyllFolder = "site" });

            var result = sandbox.Run(command);

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("'FlogFolder' is missing").And.Contain("replaces 'JekyllFolder'");
            result.Output.Should().NotContain("   at ");
        }

        [Fact]
        public void MissingDataRoot_FailsAndNamesTheDataRoot()
        {
            sandbox.AddSettings(new { });

            var result = sandbox.Run("scan");

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("'DataRoot' is missing").And.Contain("'FlightsFolder'");
        }

        [Theory]
        [InlineData("scan", "FlightsFolder", "Worldtour", "Flights")]
        [InlineData("process", "OurAirportFile", "Data", "OurAirports", "export", "ourairports.json")]
        [InlineData("navigraph", "NavigraphFolder", "Data", "Navigraph")]
        public void ChangingTheDataRoot_MovesTheDerivedPaths(string command, string setting, params string[] derivedPath)
        {
            foreach (var root in new[] { "before", "after" })
            {
                if (setting != "FlightsFolder")
                    sandbox.AddFolder(root, "Worldtour", "Flights");
                sandbox.AddSettings(new { DataRoot = sandbox.PathTo(root) });

                var result = sandbox.Run(command);

                result.ExitCode.Should().NotBe(0);
                result.Output.Should().Contain($"'{setting}'").And.Contain(sandbox.PathTo([root, .. derivedPath]));
            }
        }

        [Fact]
        public void OverriddenPath_IsUsedInsteadOfTheDerivedOne()
        {
            const string otherFlight = "0002 - EDDF - LOWW";
            sandbox.AddFolder("tour", "Worldtour", "Flights", FlightName);
            sandbox.AddFolder("elsewhere", otherFlight);
            sandbox.AddSettings(new { DataRoot = sandbox.PathTo("tour"), FlightsFolder = sandbox.PathTo("elsewhere") });

            var result = sandbox.Run("scan");

            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain(otherFlight).And.NotContain(FlightName);
        }

        [Fact]
        public void RelativePaths_StartAtTheSettingsFile()
        {
            sandbox.AddFolder("config", "tour", "Worldtour", "Flights", FlightName);
            sandbox.AddFile("""{ "DataRoot": "tour" }""", "config", "settings.json");

            var result = sandbox.Run("scan", "--settings", Path.Combine("config", "settings.json"));

            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain(FlightName);
        }

        [Fact]
        public void CommandWithoutSettings_NeedsNoSettingsFile()
        {
            var result = sandbox.Run("ourairports", "-i", sandbox.PathTo("missing"), "-o", sandbox.Root, "--settings", "nowhere.json");

            result.Output.Should().Contain("importing csv files").And.NotContain("nowhere.json");
        }

        [Theory]
        [InlineData("new", "Manual flight planning mode")]
        [InlineData("dispatch", "Simbrief dispatcher mode")]
        public void CommandThatStartsOthers_ChecksTheirSettingsBeforeItStartsWork(string command, string welcome)
        {
            sandbox.AddFolder("tour", "Worldtour", "Flights");
            var route = sandbox.AddFile("", "tour", "Data", "Navigraph", "route.kml");
            sandbox.AddFile("[]", "tour", "Data", "OurAirports", "export", "ourairports.json");
            var database = sandbox.AddFile("", "userdata.db");
            sandbox.AddSettings(new
            {
                DataRoot = "tour",
                ScreenshotFolder = sandbox.AddFolder("captures"),
                SimToolkitProDatabaseFile = database,
                FlogFolder = sandbox.PathTo("no-site"),
                SimbriefPilotId = "0",
            });

            var result = sandbox.Run(command);

            result.ExitCode.Should().NotBe(0);
            result.Output.Should().Contain("'FlogFolder'").And.Contain(sandbox.PathTo("no-site"));
            result.Output.Should().NotContain(welcome);
            File.Exists(route).Should().BeTrue();
        }
    }
}
