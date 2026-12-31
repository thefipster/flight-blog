# Record telemetry with FSUIPC7 instead of SimConnect

Superseded by [ADR 0002](0002-record-telemetry-with-simconnect.md).

The recorder reads its telemetry from FSUIPC7, although Microsoft's SimConnect would need no additional program next to
the simulator. All existing recordings were made through FSUIPC, FSUIPC7 supports both MSFS 2020 and MSFS 2024, and its
client library is a NuGet package, so the solution builds without the simulator SDK. A SimConnect client was started and
removed again: it needed the SDK to build and was never finished.

The recorder only knows the interface `ITelemetrySource`, which delivers one telemetry record at a time. FSUIPC7 is its
only production implementation, and the only code that uses the FSUIPC library.

## Consequences

- The pilot has to install and run FSUIPC7. It is a separate process, so the recorder has to notice both a missing
  FSUIPC7 and an FSUIPC7 without a simulator.
- A SimConnect source can be added later without changing the recorder. It has to deliver the units of the recording
  format, so that old and new flights stay comparable.
