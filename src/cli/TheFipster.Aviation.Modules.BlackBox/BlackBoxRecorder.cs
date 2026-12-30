using TheFipster.Aviation.Domain.BlackBox;
using TheFipster.Aviation.Modules.BlackBox.Abstractions;

namespace TheFipster.Aviation.Modules.BlackBox
{
    public class BlackBoxRecorder(ITelemetrySource source, TimeSpan interval)
    {
        /// <summary>
        /// Passes on one record per interval until it is stopped.
        /// </summary>
        /// <exception cref="TelemetryException">The connection to the source dropped.</exception>
        public void Record(Action<Record> onRecord, CancellationToken stop)
        {
            while (!stop.WaitHandle.WaitOne(interval))
                onRecord(source.Read());
        }
    }
}
