# aviation

Bloglike Microsoft Flight Simulator Tracking System

## Flight Cli

Command line interface to track your flight and output data to be used by jekyll.

### Setup

1. Copy `src/cli/flightcli.example.json` to `src/cli/flightcli.json`. Git ignores the copy.
2. Set `DataRoot` to the folder with your flight data. These paths are derived from it, and each can be overridden:

   | Setting | Default inside the data root |
   |---|---|
   | `FlightsFolder` | `Worldtour/Flights` |
   | `OurAirportFile` | `Data/OurAirports/export/ourairports.json` |
   | `NavigraphFolder` | `Data/Navigraph` |

3. Fill in the settings outside the data root: `ScreenshotFolder`, `SimToolkitProDatabaseFile`, `JekyllFolder` and
   `SimbriefPilotId`. A command checks only the settings it uses, so you can leave out what you don't need yet.
4. From `src/cli/`, run `dotnet run --project TheFipster.Aviation.FlightCli -- --help` to list the commands.

The CLI searches `flightcli.json` in the current folder and its parents. To use another file, pass its path to any command
with `--settings <path>`. Relative paths in the file start at the file's own folder.

## Flight Blog

Jekyll static page generator using the cli output to generate the flog (flight log).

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
* FSUIPC
* and probably more stuff I'm using