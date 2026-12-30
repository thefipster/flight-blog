using FluentAssertions;
using System.Diagnostics;

namespace TheFipster.Aviation.Tests.OutputComparison
{
    /// <summary>
    /// Comparisons that can't be made. They end with an exit code of their own and leave nothing behind.
    /// </summary>
    public class FailureTests : IDisposable
    {
        private const int Failure = 2;

        private readonly ComparisonSandbox sandbox = new();

        public void Dispose() => sandbox.Dispose();

        [Fact]
        public void FailedCommand_IsReportedWithItsOutput()
        {
            sandbox.AddRepository();
            sandbox.ChangeVersion("broken");

            var result = sandbox.Compare("--old", "one");

            result.ExitCode.Should().Be(Failure);
            result.Output.Should().Contain("process").And.Contain("The engine is on fire.").And.NotContain("   at ");
            sandbox.Leftovers.Should().BeEmpty();
        }

        // these would write to the paths compiled into them
        [Fact]
        public void VersionWithoutSettingsFile_IsRejected()
        {
            sandbox.AddRepository();
            File.Delete(sandbox.PathTo("repository/src/cli/flightcli.example.json"));
            sandbox.Commit("hardcoded");

            var result = sandbox.Compare("--old", "hardcoded", "--new", "one");

            result.ExitCode.Should().Be(Failure);
            result.Output.Should().Contain("hardcoded").And.Contain("settings file").And.NotContain("   at ");
        }

        [Fact]
        public void UnknownVersion_IsRejected()
        {
            sandbox.AddRepository();

            var result = sandbox.Compare("--old", "nonsense");

            result.ExitCode.Should().Be(Failure);
            result.Output.Should().Contain("nonsense").And.NotContain("   at ");
        }

        [Fact]
        public void TooLittleDiskSpace_FailsBeforeCopying()
        {
            sandbox.AddRepository();
            addHugeFile(sandbox.PathTo("tour/Worldtour/Flights/0023 - KTEX - KPGA/replay.fcr"));

            var result = sandbox.Compare("--old", "one");

            result.ExitCode.Should().Be(Failure);
            result.Output.Should().Contain("disk space").And.NotContain("   at ");
            sandbox.Leftovers.Should().BeEmpty();
        }

        // a sparse file, which has a size but doesn't use the disk
        private static void addHugeFile(string file)
        {
            const long tenTerabytes = 10L << 40;

            File.WriteAllText(file, string.Empty);
            using (var fsutil = Process.Start(new ProcessStartInfo("fsutil", ["sparse", "setflag", file]) { RedirectStandardOutput = true })!)
            {
                fsutil.WaitForExit();
                fsutil.ExitCode.Should().Be(0);
            }

            using var stream = File.OpenWrite(file);
            stream.SetLength(tenTerabytes);
        }
    }
}
