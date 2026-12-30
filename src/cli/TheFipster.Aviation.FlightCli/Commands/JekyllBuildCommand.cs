using System.Diagnostics;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class JekyllBuildCommand : ICommand<JekyllBuildOptions>
    {
        /// <summary>
        /// Asks the Docker server for its version, which fails if only the client is there.
        /// </summary>
        private const string DockerCheck = "docker version --format \"Docker {{.Server.Version}}\"";
        private const string SiteBuild = "npm run build";

        public IEnumerable<Setting> RequiredSettings => [Setting.JekyllFolder];

        public void Run(JekyllBuildOptions options, Settings settings)
        {
            Console.WriteLine(JekyllBuildOptions.Welcome);
            Console.WriteLine();

            if (runTerminalCommand(DockerCheck, settings.JekyllFolder) != 0)
                throw new SiteBuildException("Docker isn't running or isn't installed. Start Docker Desktop and try again.");

            var exitCode = runTerminalCommand(SiteBuild, settings.JekyllFolder);
            if (exitCode != 0)
                throw new SiteBuildException($"'{SiteBuild}' failed with exit code {exitCode}.");
        }

        private static int runTerminalCommand(string command, string workingDirectory)
        {
            var startInfo = new ProcessStartInfo("cmd.exe", $"/c {command}")
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false
            };

            using var cmd = Process.Start(startInfo)!;
            cmd.WaitForExit();

            return cmd.ExitCode;
        }
    }
}
