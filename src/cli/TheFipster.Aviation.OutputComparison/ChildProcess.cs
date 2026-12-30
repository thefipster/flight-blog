using System.ComponentModel;
using System.Diagnostics;

namespace TheFipster.Aviation.OutputComparison
{
    internal static class ChildProcess
    {
        /// <summary>
        /// Runs a program to its end and returns what it printed. Throws with its output if it fails.
        /// </summary>
        public static string Run(string program, IEnumerable<string> args, string workingDirectory, CancellationToken cancellation)
            => Run(program, args, workingDirectory, stream => new StreamReader(stream).ReadToEnd(), cancellation);

        /// <param name="read">Reads the standard output of the program to its end.</param>
        public static T Run<T>(string program, IEnumerable<string> args, string workingDirectory, Func<Stream, T> read, CancellationToken cancellation)
        {
            using var process = start(program, args, workingDirectory);
            using var killOnCancel = cancellation.Register(() => process.Kill(entireProcessTree: true));

            var error = process.StandardError.ReadToEndAsync();
            var output = read(process.StandardOutput.BaseStream);
            // a reader can stop before the end, which would leave the program waiting
            process.StandardOutput.BaseStream.CopyTo(Stream.Null);
            process.WaitForExit();
            cancellation.ThrowIfCancellationRequested();

            if (process.ExitCode != 0)
                throw new ComparisonException($"'{program} {string.Join(' ', args)}' failed with exit code {process.ExitCode}.{Environment.NewLine}{output as string}{error.Result}");

            return output;
        }

        private static Process start(string program, IEnumerable<string> args, string workingDirectory)
        {
            var startInfo = new ProcessStartInfo(program, args)
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            try
            {
                return Process.Start(startInfo)!;
            }
            catch (Win32Exception ex)
            {
                throw new ComparisonException($"'{program}' can't be started. {ex.Message}");
            }
        }
    }
}
