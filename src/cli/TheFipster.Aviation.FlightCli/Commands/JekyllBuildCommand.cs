using System.Diagnostics;
using TheFipster.Aviation.FlightCli.Abstractions;
using TheFipster.Aviation.FlightCli.Options;

namespace TheFipster.Aviation.FlightCli.Commands
{
    public class JekyllBuildCommand : ICommand<JekyllBuildOptions>
    {
        public IEnumerable<Setting> RequiredSettings => [Setting.JekyllFolder];

        public void Run(JekyllBuildOptions options, Settings settings)
        {
            Console.WriteLine(JekyllBuildOptions.Welcome);
            Console.WriteLine();

            runTerminalCommand("npm run build", settings.JekyllFolder);
        }

        private static void runTerminalCommand(string command, string workingDirectory)
        {
            var startInfo = new ProcessStartInfo("cmd.exe", $"/c {command}")
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false
            };

            using var cmd = Process.Start(startInfo)!;
            cmd.WaitForExit();

            if (cmd.ExitCode != 0)
                throw new ApplicationException($"'{command}' failed with exit code {cmd.ExitCode}.");
        }
    }
}
