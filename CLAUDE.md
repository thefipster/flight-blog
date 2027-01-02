# aviation

A blog-like tracker for Microsoft Flight Simulator flights. A .NET 10 CLI (`flightcli`) records flights, imports data from
external tools (Simbrief, SimToolkitPro, Navigraph, OurAirports) and exports it for a Jekyll site, the "flog" (flight
log).

## Layout

- `src/cli/`: the .NET solution, `aviation.sln`
  - `TheFipster.Aviation.FlightCli`: entry point. Each verb is an `Options/*Options.cs` with a `[Verb]` attribute plus a
    `Commands/*Command.cs`, wired up by hand in `Program.cs`.
  - `TheFipster.Aviation.Modules.*`: one project per data source or output
  - `TheFipster.Aviation.CoreCli`: shared file, JSON and GPS helpers; `TheFipster.Aviation.Domain`: models
  - `TheFipster.Aviation.OutputComparison`: `flightcompare`, see [Compare real flights](#compare-real-flights)
- `src/flog/`: the Jekyll site. JavaScript sources are in `_scripts/`, Sass in `_styles/`.
- `docs/`: screenshots used by the README, and the decision records in `adr/`

## Build, test, run

CLI, from `src/cli/`:

```sh
dotnet build aviation.sln
dotnet test aviation.sln
dotnet run --project TheFipster.Aviation.FlightCli -- <verb>        # --help lists the verbs
```

Site, from `src/flog/` (Node, plus a running Docker for Jekyll; no Ruby):

```sh
npm ci
npm run build    # JavaScript, fonts, CSS, then Jekyll
npm run dev      # watch and serve on http://localhost:4000; build once before, it doesn't copy the fonts
```

`flightcli build` checks that Docker is running, then runs `npm run build` in the `FlogFolder`.

- **`flightcli.json`** holds the local paths and the Simbrief pilot ID. It is gitignored; only the commands need it, not
  the build or the tests. Copy `src/cli/flightcli.example.json` to `src/cli/flightcli.json` and fill it in. The CLI
  searches it in the current folder and its parents, or takes its path with `--settings <path>`.
- **`TheFipster.Aviation.Tests.FlightCli`** runs the CLI as a process against a temporary folder with its own settings
  file, and checks output, files and exit code. The site build tests need `npm` on the PATH, but no Docker: they put a
  stand-in for `docker` first on the PATH.
- **`RecordTests`** are the exception: they run the `record` command inside the test process, with made-up telemetry
  instead of the simulator.
- **`TelemetryConversionTests`** check the conversion from simulator values to a telemetry record. They don't notice a wrong
  name, unit or type in the `[SimConnect]` attributes of `SimulatorValues`: after a change there, run `record` against a
  running simulator.
- **`PipelineTests`** run `import`, `process` and `flog` on the sample flights in
  `TheFipster.Aviation.Tests.FlightCli/Samples`, which is laid out like a data root. They need no network, simulator or
  Docker. Run only them with `dotnet test TheFipster.Aviation.Tests.FlightCli --filter PipelineTests`.

### Compare real flights

The sample flights don't cover everything. `flightcompare` runs `import`, `process` and `flog` of two versions of the CLI
on copies of all real flights and lists the differences per flight. It needs the flight data, so it runs only on the
maintainer's PC.

Run it before you open a pull request that touches what these commands read or write, and after package or .NET upgrades.
From the root of the checkout with the change:

```sh
dotnet run --project src/cli/TheFipster.Aviation.OutputComparison -- --old origin/main --settings <path of flightcli.json>
```

- **Versions:** `--old` and `--new` take a branch, tag or commit whose CLI reads the JSON settings file. Without `--new`,
  it uses the files in the current checkout, committed or not. The settings file it writes for them also has the former
  name of a renamed setting (`JekyllFolder`, now `FlogFolder`), because older versions know only that one.
- **Exit code:** 0 without differences, 1 with differences, 2 if the comparison failed.
- **Result:** every difference has to be one you intended. List the intended ones in the pull request, but don't paste the
  report: it can contain personal details from the flight files.
- **Copies:** they go to the folder for temporary files and are removed afterwards. If the disk is too small, set `TEMP` to
  a folder on another drive. The original flights and the site folder are never written to.
- **What it compares:** images by presence, width and height; all other files by content. Timestamps of the run itself and
  the order of `airports-planned.json` don't count. The copies start without `Flight.json`, because `import` would keep
  its old values and hide what a version no longer writes. So it doesn't show whether a version can still read an old
  `Flight.json`.
- **`TheFipster.Aviation.Tests.OutputComparison`** tests it with a small stand-in for the CLI and with the sample flights.
  The tests need Windows and `git`, and build the versions they compare.

## Rules for this repository

- The repository is public. The sample flights are shortened real flights without personal details: never copy an original
  file into them, because Simbrief and SimToolkitPro files contain the pilot ID, names and remarks.
- When you add or rename a setting in `Setting.cs`, change `flightcli.example.json` and the README with it.
- A command lists the settings it uses in `RequiredSettings`. They are checked before it runs.
- Ruby is pinned in `src/flog/Dockerfile`, the gems in `src/flog/Gemfile.lock`. After a change to the `Gemfile`, update
  the lock file from `src/flog/` with `docker run --rm -v .:/site -w /site <image> bundle lock`, where `<image>` is the
  one in the `Dockerfile`. Add `--update` for newer gems. The next build picks it up.
- The site's flight data is output of `flightcli flog`, and `assets/js` and `assets/css` are output of the npm scripts.
  All of it is gitignored: change the exporter in `Modules.Flog`, `_scripts/` or `_styles/` instead.
