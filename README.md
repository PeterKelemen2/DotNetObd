# DotNetObd

A full-stack .NET + Vue 3 solution for reading OBD-II data from a car via an ELM327 Bluetooth/serial adapter, visualising it on a real-time dashboard, and exposing it through a REST + Server-Sent Events API.

<p align="center">
  <img src="assets/ui_screenshot.png"
       alt="The gauge cluster of the Vue dashboard: RPM and speed dials in the middle, intake, coolant, MAF and throttle dials at the sides, throttle and fuel bars on top.">
</p>

<p align="center">
  <em>The gauge cluster at /dash-test. The values come from the API's simulation mode, not from a car.</em>
</p>

---

## Repository layout

```
DotNetObd/                  Core OBD-II library (NuGet-publishable)
DotNetObd.Analyzers/        Roslyn source-code analyser for the library
DotNetObd.Api/              ASP.NET 10 minimal-API backend + Razor test UI
DotNetObd.Tests/            NUnit test project
SimpleConsole/              Standalone console demo
dashboard-frontend/         Vue 3 + Vite real-time dashboard
```

---

## Projects

### `DotNetObd` — Core library

The heart of the solution. A .NET 10 library, whose only package is `System.IO.Ports`, that abstracts communication with an ELM327 OBD-II adapter.

**Key concepts**

| Layer | Type / namespace | Description |
|---|---|---|
| Transport | `ITransport`, `SerialTransport` | Raw byte I/O over a serial or Bluetooth COM port |
| ELM327 | `Elm327Client`, `Elm327Parser`, `Elm327Response` | Sends AT commands, initialises the adapter, parses responses (NO DATA, ERROR, hex frames) |
| OBD client | `ObdClient` | Low-level typed PID queries. Supports single-PID and batched multi-PID commands (the scheduler queries one PID at a time) |
| Service | `ObdService` | High-level façade with an in-memory value cache and a polling scheduler |
| PIDs | `StandardPids`, `CalculatedPids` | Built-in Mode-01 PIDs (RPM, speed, coolant temp, throttle, MAF, engine load, fuel level) and derived calculations (fuel flow L/h, fuel consumption L/100 km) |
| Scheduler | `PidSchedule`, `PidTrigger` | Groups PIDs by poll interval (ms); supports *triggers* that temporarily promote PIDs to the fastest interval when a watched PID changes by a configurable delta |
| Models | `ObdPid<T>`, `CalculatedPid<T>`, `PidSnapshot` | Strongly-typed PID definitions with unit, format hint, and decoder delegate |

**Scheduler trigger example**

```csharp
var schedule = new PidSchedule()
    .AddGroup(200, StandardPids.EngineRpm, StandardPids.VehicleSpeed)
    .AddGroup(2000, StandardPids.CoolantTemp, StandardPids.MassAirFlow, CalculatedPids.FuelFlowPid)
    // On a sharp RPM rise → poll fuel sensors at the 200 ms rate for 3 s
    .AddTrigger(StandardPids.EngineRpm,
        deltaThreshold: 600, DeltaDirection.Increase, durationMs: 3000,
        StandardPids.MassAirFlow, CalculatedPids.FuelPer100KmPid);
```

The library is designed to be published as a NuGet package (`PackageId: DotNetObd`, MIT licence).

---

### `DotNetObd.Analyzers` — Roslyn analyser

A compile-time Roslyn diagnostic analyser (`netstandard2.0`) that validates `PidSchedule` construction in consuming code. It is referenced as an `Analyzer` by `DotNetObd`, `DotNetObd.Api` and `SimpleConsole` and never shipped as a runtime dependency.

**Diagnostics emitted**

| ID | Severity | Description |
|---|---|---|
| `DOBD001` | Warning | A `CalculatedPid` is scheduled but one of its ECU-PID dependencies is missing from every group, so the calculated value is always null |
| `DOBD002` | Warning | A PID referenced in an `AddTrigger` affected-PIDs list is not present in any schedule group, so it can never be promoted |
| `DOBD003` | Warning | Two or more triggers watch the same PID with overlapping directions (`Any` with any other direction, or the same direction twice), so they always fire on the same condition |

---

### `DotNetObd.Api` — ASP.NET Minimal API

An ASP.NET 10 web application that hosts the OBD data as a REST/SSE API and serves a small Razor Pages test UI.

**Background services**

| Service | Description |
|---|---|
| `ObdBackgroundService` | Connects to the ELM327 via the configured serial port, runs the `PidSchedule` poll loop, writes snapshots to `ObdDataStore`, and reconnects automatically on failure |
| `SimulatorBackgroundService` | Generates synthetic values when the API is put into simulation mode (useful for development without a real car). Each PID moves through up, flat and down phases within the min/max range set in `simulation.json`, and the simulator follows the active schedule's intervals and triggers |

**Endpoints**

| Method | Path | Description |
|---|---|---|
| `GET` | `/obd/snapshot` | Latest PID snapshot as JSON |
| `GET` | `/obd/status` | Connection status and last-connected timestamp |
| `GET` | `/obd/stream` | Server-Sent Events stream; pushes a new snapshot whenever data changes (15-second keep-alive comment) |
| `GET/POST` | `/api/schedule` | Read or update the active PID schedule (persisted to `schedule.json`) |
| `GET/POST` | `/api/settings` | Read or update the serial port and baud rate (hot-reload: reconnects automatically) |
| `GET` | `/api/simulation` | The simulation settings (per-PID ranges and phases) and whether simulation mode is on |
| `POST` | `/api/simulation/config` | Update the simulation settings |
| `POST` | `/api/simulation/enable`, `/api/simulation/disable` | Turn simulation mode on or off |
| `GET/POST` | `/api/spotify/*` | Spotify OAuth 2.0 flow and now-playing data (optional feature) |
| `GET` | `/health` | Simple liveness probe |

**Razor Pages test UI** (served at `/`)  
A minimal Razor Pages front-end baked into the API project for quick testing, schedule editing, and serial-port settings — without needing the full Vue dashboard.

**Configuration** (`appsettings.json`)

```json
{
  "Obd": { "SerialPort": "/dev/rfcomm1", "BaudRate": 38400 },
  "Cors": { "AllowedOrigins": ["http://localhost:5173"] },
  "Spotify": { "ClientId": "", "ClientSecret": "", "RedirectUri": "" }
}
```

---

### `DotNetObd.Tests` — Unit tests

NUnit 4 test project. It currently covers the Spotify payload mapping (`SpotifyPayloadMapperTests`). The parser, decoders, scheduler and analyzer have no tests yet.

---

### `SimpleConsole` — Console demo

A minimal standalone program that demonstrates how to use the `DotNetObd` library directly without the API layer. It connects via `/dev/rfcomm1`, builds a `PidSchedule`, and prints a live table of sensor values to the terminal.

```
dotnet run --project SimpleConsole
```

---

### `dashboard-frontend` — Vue 3 Dashboard

A fully-fledged single-page application built with **Vue 3** (Composition API), **Vite**, and **Vue Router**.

**Views**

| View | Description |
|---|---|
| `DashboardView` | Placeholder for the main driver dashboard (route `/`) |
| `DashTestView` | The working gauge cluster (route `/dash-test`) |
| `SettingsView` | Configure the serial port, baud rate, and monitor connection status |
| `ComponentLibraryView` / `DashComponentLibraryView` | Component showcase / design reference |
| `SpotifyView` | Spotify now-playing card with OAuth login flow |

**Components** (`src/components/dashboard/`)

| Component | Description |
|---|---|
| `BaseGauge` | Reusable SVG arc gauge (configurable range, colour zones, animated needle) |
| `BaseBarGauge` | Vertical/horizontal bar gauge variant |
| `RpmGauge`, `SpeedGauge` | Primary driver instruments |
| `CoolantGauge`, `IntakeTempGauge` | Temperature instruments |
| `ThrottleGauge`, `ThrottleBarGauge` | Throttle position |
| `MAFGauge` | Mass air flow |
| `FuelLevelBarGauge` | Fuel tank level bar |
| `StarfieldBackground`, `StarfieldBackgroundGL` | Animated Canvas/WebGL starfield background |

**Composables** (`src/composables/`)

| Composable | Description |
|---|---|
| `useObdSnapshot` | Connects to `/obd/stream` (SSE), maintains reactive PID values and connection state |
| `usePidRegistry` | Fetches the PID registry from `/api/schedule` for metadata (name, unit, format hint) |
| `useSpotifyNavigator` | Manages the Spotify OAuth redirect flow and token state |

**Running the frontend**

```bash
cd dashboard-frontend
npm install
npm run dev        # dev server on http://localhost:5173
npm run build      # production build → dist/
```

The API URL comes from `VITE_API_BASE_URL` (see `src/services/apiService.js`; default `http://localhost:5217`).

---

## Getting started

### Prerequisites

- .NET 10 SDK
- Node.js 20.19+ or 22.12+ (Vite 8 does not run on Node 18)
- An ELM327 Bluetooth or USB adapter paired as a serial port (e.g. `/dev/rfcomm1`)

### Run the API

```bash
cd DotNetObd.Api
dotnet run
```

The API listens on `http://localhost:5217` by default (`Properties/launchSettings.json`). Edit `appsettings.Development.json` to change the serial port.

### Run the dashboard

```bash
cd dashboard-frontend
npm install
npm run dev
```

Open `http://localhost:5173/dash-test` in a browser for the gauge cluster.

### Run the console demo

```bash
dotnet run --project SimpleConsole
```

### Run the tests

```bash
dotnet test
```

---

## Architecture overview

```
┌──────────────────────────────────────────────────┐
│              dashboard-frontend (Vue 3)          │
│  Gauges · Serial settings · Spotify              │
└────────────────────┬─────────────────────────────┘
                     │ HTTP REST + SSE
┌────────────────────▼─────────────────────────────┐
│              DotNetObd.Api (ASP.NET 10)          │
│  Endpoints · Background services · Razor UI      │
└────────────────────┬─────────────────────────────┘
                     │ .NET project reference
┌────────────────────▼─────────────────────────────┐
│         DotNetObd (core library)                 │
│  ObdClient · ObdService · Scheduler · PIDs       │
└────────────────────┬─────────────────────────────┘
                     │ serial / Bluetooth
          ┌──────────▼──────────┐
          │   ELM327 adapter    │
          └──────────┬──────────┘
                     │ OBD-II (CAN / ISO)
                ┌────▼────┐
                │   ECU   │
                └─────────┘
```

---

## Licence

MIT
