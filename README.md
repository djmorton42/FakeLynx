# FakeLynx

A .NET desktop application that uses the Lynx Laptime Protocol to simulate races where a Lap Time
device sends timing events to FinishLynx.

Select the **Lynx** device type when configuring a FinishLynx LapTime device. Port **2002** is the standard
port for these devices.

Between 1 and 10 racers can be configured for a race and a race may contain any whole or half number
of laps (1, 4, 4.5, 9, 13.5, etc.). Each racer can use an average split time or a fixed list of split times.
If using the average split time, variance is applied each lap so results vary between runs.

For races with a whole number of laps, the first lap has an extra duration multiplier to account for
acceleration off the start. For half-lap races, a fraction of the average split time is used for the
shorter first segment.

For whole-lap races, racers start at the finish line, so transponders detect a passing at the start.
Configure FinishLynx mask settings accordingly. With **dual transponder** enabled, each crossing sends
two packets separated by a configurable delay (ankle transponders).

## Application overview

FakeLynx is an **Avalonia GUI** (light theme). Race setups are stored as **JSON presets** under
`%AppData%\FakeLynx\Presets`. Connection settings (host and port) are stored in
`%AppData%\FakeLynx\settings.json` and are not part of presets.

1. Configure host/port and **Connect** (Start race requires an active connection).
2. Load or edit a race preset (laps, dual transponder, racers).
3. **Start race** when FinishLynx is ready; use **Stop race** to abort and clear in-memory race state
   before the next run.

The live log shows lap times and packets sent to FinishLynx.

## Development

Requirements: .NET 9 SDK.

```bash
dotnet build
dotnet run --project src/FakeLynx.Desktop/FakeLynx.Desktop.csproj
```

Windows release zip:

```bash
./build-dist.sh
```

Solution layout:

- `src/FakeLynx` — core library (protocol, race engine, presets)
- `src/FakeLynx.Desktop` — Avalonia UI (`FakeLynx.exe` when published)

Bundled race presets (from legacy `config/*.yml`) live in `presets/` and are copied into `%AppData%\\FakeLynx\\Presets` when missing.

## FinishLynx Configuration

![FinishLynx LapTime Device Configuration Example](./etc/FinishLynxLapTimeConfig.png)

- Create a LapTime Device (LapTime → Options → New)
- Device: **Lynx**, e.g. name **FakeLynx**
- Serial Port: **Network (listen)**, Port **2002**
- Sync. Source: **Internal**
- Map file lane ↔ transponder id (1–10 for testing):

``` LaneTransponderMapping.txt
# Used for FakeLynx Testing
1,1
2,2
3,3
4,4
5,5
6,6
7,7
8,8
9,9
10,10
```

## Protocol Implementation

- **S**: Split time packets with lane number
- **Z**: Zero/start time packets
- **T**: Time sync packets
- Sync status **0x01** (sync ok) for real-time packets
- Format: `<sot><opcode>,<time>[,<identifier>[,<event>,<round>,<heat>]]<eot>`

Example:

```
01S,13:24:12.876,2\r\n
01Z,13:23:15.345\r\n
01T,13:24:00.000\r\n
```

## Race Logic

### Lap time calculation

- **Half-lap races**: first segment ≈ 0.75× average
- **Integer lap races**: first lap ≈ 1.25× average
- **Variability**: random variation and performance trends when using averages
- **Explicit times**: configured split list is used as-is

### Performance trends

Each racer gets a consistent trend (roughly 95–105% of average) so different racers can win on different runs.
