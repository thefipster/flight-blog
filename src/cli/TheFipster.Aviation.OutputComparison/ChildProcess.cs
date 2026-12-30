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
        {
            var output = string.Empty;
            run(program, args, workingDirectory, stream => output = new StreamReader(stream).ReadToEnd(), () => output, cancellation);
            return output;
        }

        /// <summary>
        /// Runs a program to its end while its output is read as a stream. Throws if it fails.
        /// </summary>
        public static void Run(string program, IEnumerable<string> args, string workingDirectory, Action<Stream> read, CancellationToken cancellation)
            => run(program, args, workingDirectory, read, () => string.Empty, cancellation);

        private static void run(string program, IEnumerable<string> args, string workingDirectory, Action<Stream> read, Func<string> getOutput, CancellationToken cancellation)
        {
            using var process = start(program, args, workingDirectory);
            using var killOnCancel = cancellation.Register(() => process.Kill(entireProcessTree: true));

            var error = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.BaseStream;
            read(output);
            // a reader can stop before the end, which would leave the program waiting
            output.CopyTo(Stream.Null);
            process.WaitForExit();
            cancellation.ThrowIfCancellationRequested();

            if (process.ExitCode != 0)
                throw new ComparisonException($"'{program} {string.Join(' ', args)}' failed with exit code {process.ExitCode}.{Environment.NewLine}{getOutput()}{error.Result}");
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
