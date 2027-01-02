# Aviation

The software around a world tour in Microsoft Flight Simulator: it records flights, processes them and publishes them as
a flight log.

## Language

**Flog**:
The flight log: the site that shows the flights of the tour. Names in the CLI use this word, not the tool that builds the
site.
_Avoid_: Jekyll site, blog

**Telemetry record**:
The position, speeds, altitudes, fuel, engine and aircraft state at one moment of a flight.
_Avoid_: tick, sample

**Telemetry source**:
Where the recorder gets its telemetry records from. In production this is the simulator itself, through SimConnect.
_Avoid_: telemetry provider

**Recording**:
All telemetry records of one flight, stored in its flight folder as the BlackBox files.
_Avoid_: capture, log
