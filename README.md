# aviation

Bloglike Microsoft Flight Simulator Tracking System

## Flight Cli

Command line interface to track your flight and output data for the flog, the site that shows your flights.

### Setup

The CLI needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Copy `src/cli/flightcli.example.json` to `src/cli/flightcli.json`. Git ignores the copy.
2. Set `DataRoot` to the folder with your flight data. These paths are derived from it, and each can be overridden:

   | Setting | Default inside the data root |
   |---|---|
   | `FlightsFolder` | `Worldtour/Flights` |
   | `OurAirportFile` | `Data/OurAirports/export/ourairports.json` |
   | `NavigraphFolder` | `Data/Navigraph` |

3. Fill in the settings outside the data root: `ScreenshotFolder`, `FlogFolder` and `SimbriefPilotId`. A command checks
   only the settings it uses, so you can leave out what you don't need yet. `FlogFolder` used to be called `JekyllFolder`:
   rename it if your file still has the old name. `SimToolkitProDatabaseFile` is optional:
   without SimToolkitPro data, `collect` prints a warning and new flights have no landing details.
4. From `src/cli/`, run `dotnet run --project TheFipster.Aviation.FlightCli -- --help` to list the commands.

The CLI searches `flightcli.json` in the current folder and its parents. To use another file, pass its path to any command
with `--settings <path>`. Relative paths in the file start at the file's own folder.

### Record a flight

Start the simulator and load the flight, then run `record -d <departure> -a <arrival>` on the same PC. Press Enter to start
and to stop. The CLI reads the telemetry through SimConnect, which is part of the simulator, so nothing else has to be
installed. If the connection drops, the CLI saves the records collected so far and stops recording. It never overwrites a
recording: to record a flight again, move its BlackBox files out of the flight folder first.

## Flight Blog

Jekyll static page generator using the cli output to generate the flog (flight log).

It needs Node.js and [Docker Desktop](https://www.docker.com/products/docker-desktop/). Jekyll runs in a container, so you
don't have to install Ruby.

### Build

1. From `src/flog/`, run `npm ci` once.
2. Start Docker Desktop.
3. From `src/cli/`, run `dotnet run --project TheFipster.Aviation.FlightCli -- build`. It needs the `FlogFolder` setting.
   `npm run build` in `src/flog/` does the same without the CLI.

The site is written to `src/flog/_site`. The first build takes longer, because it creates the container image.

### Preview

1. Build the site once, so that the fonts are in place.
2. From `src/flog/`, run `npm run dev` and open <http://localhost:4000>.

Changes to pages, scripts and styles show up without a restart, and the browser reloads by itself. With all flights
exported, that takes up to half a minute. Stop the preview with Ctrl+C. A change to `_config.yml` or a new
export of the flights needs a restart.

## Showcase

### Landing page
![Landing Page](https://raw.githubusercontent.com/thefipster/aviation/master/docs/landing.png)

### Flight Log
![Flight Log](https://raw.githubusercontent.com/thefipster/aviation/master/docs/flightlog.png)

### Worldmap
![Worldmap](https://raw.githubusercontent.com/thefipster/aviation/master/docs/worldmap.png)

### Aircraft
![Aircraft](https://raw.githubusercontent.com/thefipster/aviation/master/docs/aircraft.png)

### Airports
![Airports](https://raw.githubusercontent.com/thefipster/aviation/master/docs/airports.png)

## Contributions

Thanks to

* Jekyll
* Forty Theme
* OurAirports
* Simbrief
* SimToolkitPro
* Navigraph
* Asobo
* Microsoft
* SimConnect.NET
* and probably more stuff I'm using