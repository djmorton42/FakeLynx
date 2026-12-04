# FakeLynx — Windows

FakeLynx simulates a Lynx LapTime device for FinishLynx using the Lynx Laptime Protocol and **Internal Sync**.

## Requirements

- Windows 10 or later
- FinishLynx with a **Lynx** LapTime device in **Network (listen)** mode (default port **2002**)
- Self-contained `FakeLynx.exe` (no separate .NET install)

## Quick start

1. Start FinishLynx and configure the LapTime device (see main README).
2. Run **FakeLynx.exe**.
3. Set **Host** (usually `localhost`) and **Port** (`2002`), then click **Connect**.
4. Load or edit a preset, then click **Start race** when FinishLynx is ready to record.

Start the FinishLynx race close to when you start FakeLynx so timestamps align.

## Presets and settings

| Location | Contents |
|----------|----------|
| `%AppData%\FakeLynx\Presets\*.json` | Race presets (laps, racers, dual transponder) |
| `%AppData%\FakeLynx\settings.json` | Last host, port, and last preset name |

On first run, bundled presets from the `Presets\` folder beside `FakeLynx.exe` are copied into `%AppData%\FakeLynx\Presets` (existing names are left unchanged). The default selection is **5-racers-9-laps-average-times**.

## Using the UI

- **Connect** / **Disconnect** — TCP client to FinishLynx. Host and port are locked while connected.
- **Preset** — Load, Save (optionally under a new name), or Delete JSON presets.
- **Racers** — Up to 10 lanes; average split **or** comma-separated explicit lap times.
- **Start race** / **Stop race** — Stop clears in-app race state; FinishLynx may still show partial splits until cleared there.

## Building the zip locally

From the repository root (with .NET 9 SDK):

```bash
./build-dist.sh
```

Produces `FakeLynx-win-x64.zip` with `FakeLynx.exe`.
