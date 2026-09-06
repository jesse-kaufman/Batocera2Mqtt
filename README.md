# batocera2mqtt

A small daemon that bridges [Batocera](https://batocera.org)/EmulationStation to MQTT so a
Batocera box shows up as a device in Home Assistant.

Sensors:

- System state: `off`, `idle`, `playing`, `rebooting`, `screensaver`, or `sleeping`
- Current game
- Current game cover
- Last achievement
- Last control mapping change
- Last settings change
- Screensaver state
- Selected game system
- Selected game system logo
- Controller count
- Screensaver state: `on`, `off`

Buttons:

- Quit game
- Reboot
- Shutdown

## How it works

EmulationStation calls a shell script on every event (game start/end, system selected,
screensaver, controller connect, etc). That script writes a line to a named pipe, which the
daemon reads and turns into MQTT state updates, using Home Assistant's MQTT discovery so
entities appear automatically without any YAML on the HA side.

`EmulationStation (event script) ─▶ FIFO ─▶ daemon ─▶ MQTT ─▶ Home Assistant`

The reverse path works too: buttons pressed in Home Assistant publish a command over MQTT,
which the daemon picks up and runs as a shell command on the device (shutdown, reboot, quit
game).

`Home Assistant (buttons) ─▶ MQTT ─▶ daemon ─▶ Batocera (shell command)`

## Installing on a Batocera device

Grab a release build and copy it to the device (or use `scripts/deploy.sh <host>` to build and
push it over SSH in one step), then SSH to your Batocera box and run the installer from the extracted directory:

```sh
./install.sh
```

This copies the binary and scripts to `/userdata/system/batocera2mqtt`, symlinks the event
forwarder into every EmulationStation event directory, and installs a Batocera service. On
first install it also generates `appsettings.local.json` with a device ID and MQTT client ID
derived from the hostname (with a random suffix, so nothing collides if you run more than one
box). Fill in your broker details there, then:

```sh
batocera-services enable batocera2mqtt
batocera-services start  batocera2mqtt
```

Re-running `install.sh` upgrades the binary and scripts in place without touching your config.

## Configuration

`appsettings.json` ships with the release and gets overwritten on every upgrade — don't edit
it. Anything in it can be overridden in `appsettings.local.json` or via environment variables
(`Mqtt__Password=...`, etc), and those are the only places you should make changes.

**Key settings:**

- `Mqtt`
  - Broker host/port/credentials and client ID
  - Host and username are required
- `Discovery`:
  - Discovery topic prefix and the device ID/name shown in Home Assistant
- `App.EventPipe`
  - Path to the FIFO the event scripts write to
- `App.SystemLogoDirectory`
  - Path to game system logo art
  - Defaults to the Carbon theme
  - Point this at a different theme's `art/logos` folder to use different artwork.
- `Commands`:
  - List of shell command run for each Home Assistant button (`Shutdown`, `Reboot`,
    `Quit`)
  - Set one to an empty string to disable that button's effect without removing it from
    Home Assistant

## Development

The daemon targets .NET 10 and is normally cross-compiled and pushed to a real device rather
than run locally, since it talks to `mkfifo`, `rsvg-convert`, and Batocera-specific paths that
don't exist on a dev machine. For local testing, `appsettings.Development.json` points the FIFO
at `/tmp/batocera2mqtt.fifo`; `SAMPLE_EVENTS` has example event lines in the same `name|arg|arg`
format the real event scripts write, which you can pipe in by hand to exercise event handling
without EmulationStation:

```sh
while IFS= read -r line; do printf '%s\n' "$line" > /tmp/batocera2mqtt.fifo; done < SAMPLE_EVENTS
```

```sh
dotnet build
dotnet run
```

## Packaging a release

```sh
scripts/package.sh
```

Builds the AOT binary and assembles a release directory with the binary, `appsettings.json`,
scripts, and `Data/game-systems.json` — everything `install.sh` expects to find next to it.
