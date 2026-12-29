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
  - `TheFipster.Aviation.DirtyLittleHelper`: scratch console app for one-off jobs
- `src/flog/`: the Jekyll site. JavaScript sources are in `_scripts/`, Sass in `_styles/`.
- `docs/`: screenshots used by the README

## Build, test, run

CLI, from `src/cli/`:

```sh
dotnet build TheFipster.Aviation.FlightCli                          # needs HardcodedConfig.cs, see below
dotnet test TheFipster.Aviation.Tests.Common.CoreCli                # works in a fresh checkout
dotnet run --project TheFipster.Aviation.FlightCli -- <verb>        # --help lists the verbs
```

Site, from `src/flog/` (Node, plus Ruby with Bundler for Jekyll):

```sh
npm ci && bundle install
npm run build    # JavaScript, fonts, CSS, then Jekyll
npm run dev      # watch and serve
```

- **`HardcodedConfig.cs`** holds the local paths and the Simbrief pilot ID. It is gitignored, so a fresh checkout or
  worktree doesn't compile without it. Copy `HardcodedConfig.cs.template` next to itself without the `.template` suffix,
  uncomment it and rename `PilotId` to `SimbriefPilotId`; the template lags behind `IConfig.cs`. Keep the real file out of
  git.
- **`aviation.sln`** only builds where the MSFS SDK is installed at the path hard-coded in
  `TheFipster.Aviation.Modules.SimConnectClient.csproj`. Elsewhere, build single projects. `DirtyLittleHelper` needs the
  SDK too; `FlightCli` doesn't.
- **`Modules.FlightPlan`** is not in the solution and doesn't compile.

## Rules for this repository

- When you change `IConfig.cs`, change `HardcodedConfig.cs.template` with it.
- The site's flight data is output of `flightcli flog`, and `assets/js` and `assets/css` are output of the npm scripts.
  All of it is gitignored: change the exporter in `Modules.Jekyll`, `_scripts/` or `_styles/` instead.
