# aviation

A blog-like tracker for Microsoft Flight Simulator flights. A .NET 8 CLI (`flightcli`) records flights, imports data from
external tools (Simbrief, SimToolkitPro, Navigraph, OurAirports) and exports it for a Jekyll site, the "flog" (flight
log).

## Layout

- `src/cli/`: the .NET solution, `aviation.sln`
  - `TheFipster.Aviation.FlightCli`: entry point. Each verb is an `Options/*Options.cs` with a `[Verb]` attribute plus a
    `Commands/*Command.cs`, wired up by hand in `Program.cs`.
  - `TheFipster.Aviation.Modules.*`: one project per data source or output
  - `TheFipster.Aviation.CoreCli`: shared file, JSON and GPS helpers; `TheFipster.Aviation.Domain`: models
- `src/flog/`: the Jekyll site. JavaScript sources are in `_scripts/`, Sass in `_styles/`.
- `docs/`: screenshots used by the README

## Build, test, run

CLI, from `src/cli/`:

```sh
dotnet build aviation.sln
dotnet test aviation.sln
dotnet run --project TheFipster.Aviation.FlightCli -- <verb>        # --help lists the verbs
```

Site, from `src/flog/` (Node, plus Ruby with Bundler for Jekyll):

```sh
npm ci && bundle install
npm run build    # JavaScript, fonts, CSS, then Jekyll
npm run dev      # watch and serve
```

- **`flightcli.json`** holds the local paths and the Simbrief pilot ID. It is gitignored; only the commands need it, not
  the build or the tests. Copy `src/cli/flightcli.example.json` to `src/cli/flightcli.json` and fill it in. The CLI
  searches it in the current folder and its parents, or takes its path with `--settings <path>`.
- **`TheFipster.Aviation.Tests.FlightCli`** runs the CLI as a process against a temporary folder with its own settings
  file, and checks output, files and exit code. The site build tests need `npm` on the PATH.
- **`PipelineTests`** run `import`, `process` and `flog` on the sample flights in
  `TheFipster.Aviation.Tests.FlightCli/Samples`, which is laid out like a data root. They need no network, simulator or
  Docker. Run only them with `dotnet test TheFipster.Aviation.Tests.FlightCli --filter PipelineTests`.

## Rules for this repository

- The repository is public. The sample flights are shortened real flights without personal details: never copy an original
  file into them, because Simbrief and SimToolkitPro files contain the pilot ID, names and remarks.
- When you add or rename a setting in `Setting.cs`, change `flightcli.example.json` and the README with it.
- A command lists the settings it uses in `RequiredSettings`. They are checked before it runs.
- The site's flight data is output of `flightcli flog`, and `assets/js` and `assets/css` are output of the npm scripts.
  All of it is gitignored: change the exporter in `Modules.Jekyll`, `_scripts/` or `_styles/` instead.
