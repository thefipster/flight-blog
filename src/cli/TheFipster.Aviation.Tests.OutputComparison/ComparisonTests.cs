using FluentAssertions;

namespace TheFipster.Aviation.Tests.OutputComparison
{
    /// <summary>
    /// Runs the comparison the way the pilot does and checks its report and exit code.
    /// </summary>
    public class ComparisonTests : IDisposable
    {
        private const int NoDifferences = 0;
        private const int Differences = 1;

        private readonly ComparisonSandbox sandbox = new();

        public void Dispose() => sandbox.Dispose();

        // the stand-in writes the current time and a list in random order
        [Fact]
        public void SameVersion_HasNoDifferences()
        {
            sandbox.AddRepository();

            var result = sandbox.Compare("--old", "one", "--new", "HEAD");

            result.ExitCode.Should().Be(NoDifferences, result.Output);
            result.Output.Should().Contain("No differences in 3 flights");
            sandbox.Leftovers.Should().BeEmpty();
        }

        [Fact]
        public void ChangedOutput_IsListedPerFlight()
        {
            sandbox.AddRepository();
            sandbox.ChangeVersion("two");
            // from an earlier run; it must not hide what the new version changes
            File.WriteAllText(sandbox.PathTo("tour/Worldtour/Flights/0023 - KTEX - KPGA/KTEX - KPGA - Flight.json"), """{"Fuel":{"Used":1}}""");
            var originals = sandbox.Originals();

            var result = sandbox.Compare("--old", "one");

            result.ExitCode.Should().Be(Differences, result.Output);
            report(result, "0002 - EGLL - EIDW").Should().Equal(
                "changed   site/_posts/2022-5-13-2-EGLL-EIDW.html",
                "- airac: 2112",
                "+ airac: 2113",
                "- ...XXXXXXXXXXXXXXXXXXX MEDOG",
                "+ ...XXXXXXXXXXXXXXXXXXX KENET",
                "+ fuel: 1985",
                "only new  site/assets/replay/2-landing.mp4");
            report(result, "0023 - KTEX - KPGA").Should().Equal(
                "changed   flights/0023 - KTEX - KPGA/KTEX - KPGA - Flight.json",
                "Fuel.Used: 1581 -> 1582");
            report(result, "0031 - KSEA - CYBL").Should().Equal(
                "only old  flights/0031 - KSEA - CYBL/KSEA - CYBL - Created.txt",
                "changed   site/assets/caps/31/001.jpg",
                "size: 4x3 -> 8x3");
            report(result, "0099 - RCTP - VHHH").Should().Equal(
                "only new  flights/0099 - RCTP - VHHH/RCTP - VHHH - Created.txt");
            report(result, "All flights").Should().Equal(
                "changed   site/_data/aircraft.yml",
                "the text is the same, but its encoding differs",
                "changed   site/assets/api/line-milage.json",
                "y[0]: 379 -> 380");
            sandbox.Originals().Should().Equal(originals);
            sandbox.Leftovers.Should().BeEmpty();
        }

        // flightcli called the setting JekyllFolder before it was named after the flog
        [Fact]
        public void VersionWithTheOldSettingName_IsComparedWithTheNewOne()
        {
            sandbox.AddRepository();
            var file = sandbox.PathTo("repository/src/cli/TheFipster.Aviation.FlightCli/Program.cs");
            File.WriteAllText(file, File.ReadAllText(file).Replace("FlogFolder", "JekyllFolder"));
            sandbox.Commit("before");

            var result = sandbox.Compare("--old", "before", "--new", "one");

            result.ExitCode.Should().Be(NoDifferences, result.Output);
            result.Output.Should().Contain("No differences in 3 flights");
        }

        // the export takes the earlier one of the two times as the time a screenshot was taken
        [Fact]
        public void Copies_KeepTheCreationTime()
        {
            sandbox.AddRepository();
            var screenshot = sandbox.PathTo("tour/Worldtour/Flights/0023 - KTEX - KPGA/KTEX - KPGA - Screenshot - 1.png");
            File.WriteAllText(screenshot, "");
            File.SetCreationTimeUtc(screenshot, new DateTime(2022, 5, 13, 0, 0, 0, DateTimeKind.Utc));
            var file = sandbox.PathTo("repository/src/cli/TheFipster.Aviation.FlightCli/Program.cs");
            File.WriteAllText(file, File.ReadAllText(file).Replace("(x).Year", "(x).Year + 1"));

            var result = sandbox.Compare("--old", "one");

            report(result, "0023 - KTEX - KPGA").Should().Contain("ScreenshotTimes[0]: 2022 -> 2023");
        }

        /// <summary>
        /// The lines between the name of a flight and the next empty line.
        /// </summary>
        private static IEnumerable<string> report(ComparisonResult result, string flight)
            => result.Output.Split('\n').Select(x => x.Trim())
                .SkipWhile(x => x != flight).Skip(1)
                .TakeWhile(x => x != string.Empty);
    }
}
