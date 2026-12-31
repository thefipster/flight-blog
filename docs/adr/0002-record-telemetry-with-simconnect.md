# Record telemetry with SimConnect instead of FSUIPC7

The recorder reads its telemetry directly from the simulator through SimConnect. This supersedes
[ADR 0001](0001-record-telemetry-with-fsuipc7.md), which chose FSUIPC7 because a SimConnect client seemed to need the
simulator SDK to build. The NuGet package [SimConnect.NET](https://www.nuget.org/packages/SimConnect.NET) removes that
reason: it contains the native `SimConnect.dll`, so a fresh clone builds and tests without the simulator or its SDK.

We switched before the first leg in MSFS 2024, so that only one telemetry source has to be checked there. The alternatives
were a layer of our own over the native library, which would repeat what the package does, and Microsoft's managed wrapper,
which comes with the SDK.

## Consequences

- The pilot starts only the simulator. There is no second program that can be missing or lose its connection.
- The recording format stays as it is, so old and new flights are processed by the same code. `SimulatorValues` reads the
  simulator variables that FSUIPC7 read for the earlier recordings and repeats its conversions. That includes odd ones:
  some values are cut off instead of rounded, and fuel is counted in whole gallons.
- SimConnect.NET is a young package that still changes its interface. Only `SimConnectTelemetrySource` and
  `SimulatorValues` use it, so it can be replaced without changing the recorder.
- The package doesn't act on the simulator's closing message, so `SimConnectTelemetrySource` reads the raw messages to
  notice it.
- Recording works only on 64-bit Windows, because the package has no other native library.
