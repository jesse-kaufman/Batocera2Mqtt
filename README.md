# batocera2mqtt

A small daemon that bridges [Batocera](https://batocera.org)/EmulationStation to MQTT so a Batocera
box shows up as a device in Home Assistant.

## Features

### Home Assistant sensors

- System state (`off`, `idle`, `playing`, `rebooting`, `screensaver`, or `sleeping`)
- Current game title
- Current game cover
- Selected game system name
- Selected game system logo
- Connected controller count
- Connected controller name list
- Screensaver state: `on`, `off`
- Last achievement date/time
- Last control mapping change date/time
- Last settings change date/time
- Last game start
- Last game end

### Home Assistant buttons

- Quit game
- Reboot
- Shutdown

## How it works

EmulationStation calls a shell script on every event (game start/end, system selected, screensaver,
controller connect, etc). That script writes a line to a named pipe, which the daemon reads and
turns into MQTT state updates, using Home Assistant's MQTT discovery so entities appear
automatically without any YAML on the HA side.

`EmulationStation (event script) ─▶ FIFO ─▶ daemon ─▶ MQTT ─▶ Home Assistant`

The reverse path works too: buttons pressed in Home Assistant publish a command over MQTT, which the
daemon picks up and runs as a shell command on the device (shutdown, reboot, quit game).

`Home Assistant (buttons) ─▶ MQTT ─▶ daemon ─▶ Batocera (shell command)`

## Installing on a Batocera device

Grab a release build and copy it to the device (or use `scripts/deploy.sh <host>` to build and push
it over SSH in one step), then SSH to your Batocera box and run the installer from the extracted
directory:

```sh
./install.sh
```

This copies the binary and scripts to `/userdata/system/batocera2mqtt`, symlinks the event forwarder
into every EmulationStation event directory, and installs a Batocera service. On first install it
also generates `appsettings.local.json` with a device ID and MQTT client ID derived from the
hostname (with a random suffix, so nothing collides if you run more than one box). Fill in your
broker details there, then:

```sh
batocera-services enable batocera2mqtt
batocera-services start  batocera2mqtt
```

Re-running `install.sh` upgrades the binary and scripts in place without touching your config.

## Configuration

`appsettings.json` ships with the release and gets overwritten on every upgrade — don't edit it.
Anything in it can be overridden in `appsettings.local.json` or via environment variables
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
  - List of shell command run for each Home Assistant button (`Shutdown`, `Reboot`, `Quit`)
  - Set one to an empty string to disable that button's effect without removing it from Home
    Assistant

## EmulationStation Event Support Level

✅: Full support \
⚠️: Partial support \
❌: Not supported

|     | Event name                | Arguments                                                   | Notes                                                                      |
| --- | ------------------------- | ----------------------------------------------------------- | -------------------------------------------------------------------------- |
| ✅  | `game-start`              | `0:` Full ROM path<br/>`1:` ROM filename<br/>`2:`Game title | Similar to Batocera's `gameStart`, but triggered by EmulationStation.      |
| ✅  | `game-end`                | _none_                                                      | Similar to Batocera's `gameStop`, but triggered by EmulationStation.       |
| ✅  | `game-selected`           | `0:` System ID<br/>`1:` Full ROM path<br/>`2:` Game title   | Selected game changed OR game shown on screensaver changed.                |
| ✅  | `system-selected`         | `0:` System ID                                              | Selected system/collection changed.                                        |
| ⚠️  | `achievements`            | `0:` System ID<br/>`1:` Full ROM path<br/>`2:` ROM filename | RetroAchievement unlocked.                                                 |
| ❌  | `theme-changed`           | `0:` New theme<br/>`1:` Previous theme                      |                                                                            |
| ✅  | `settings-changed`        | _none_                                                      | System setting changed.                                                    |
| ✅  | `controls-changed`        | _none_                                                      | Controller mapping settings changed.                                       |
| ✅  | `config-changed`          | _none_                                                      | System settings or controller mappings changed.                            |
| ✅  | `quit`                    | _none_                                                      | Regular shutdown.                                                          |
| ✅  | `reboot`                  | _none_                                                      |                                                                            |
| ✅  | `shutdown`                | _none_                                                      | Fast shutdown.                                                             |
| ✅  | `sleep`                   | _none_                                                      |                                                                            |
| ✅  | `suspend`                 | _none_                                                      | Similar to `sleep` but triggered by `/etc/pm/sleep.d/99es_scripts_runner`. |
| ✅  | `wake`                    | _none_                                                      |                                                                            |
| ✅  | `resume`                  | _none_                                                      | Similar to `wake` but triggered by `/etc/pm/sleep.d/99es_scripts_runner`.  |
| ✅  | `screensaver-start`       | _none_                                                      | **Screensaver started.**                                                   |
| ✅  | `screensaver-stop`        | _none_                                                      | **Screensaver stopped.**                                                   |
| ✅  | `controller-connected`    | `0:` Device path of connected controller                    | **Controller connected.**                                                  |
| ✅  | `controller-disconnected` | `0:` Device path of disconnected controller                 | **Controller disconnected.**                                               |

## Development

The daemon targets .NET 10 and is normally cross-compiled and pushed to a real device rather than
run locally, since it talks to `mkfifo`, `rsvg-convert`, and Batocera-specific paths that don't
exist on a dev machine. For local testing, `appsettings.Development.json` points the FIFO at
`/tmp/batocera2mqtt.fifo`; `SAMPLE_EVENTS` has example event lines in the same `name|arg|arg` format
the real event scripts write, which you can pipe in by hand to exercise event handling without
EmulationStation:

```sh
echo "controller-connected|controller device" > /tmp/batocera2mqtt.fifo
```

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
scripts, and `game-systems.json` for use with `scripts/install.sh`.
