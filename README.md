# batocera2mqtt

A small daemon that bridges [Batocera](https://batocera.org)/EmulationStation to MQTT so a Batocera
box shows up as a device in Home Assistant.

## Features

### Home Assistant sensors

_Platform_ means what a game runs on (a console, arcade board, computer, etc.), which Batocera and
EmulationStation call a "system". Here, _system_ means Batocera itself and _host_ means the hardware
it runs on. The EmulationStation events and API keep their own names.

- System state (`off`, `idle`, `playing`, `rebooting`, `screensaver`, or `sleeping`)
- Current game title
- Current game cover
- Selected game cover
- Selected game details: description, genre, developer, publisher, release date, rating, players,
  favorite, play count, play time, last played
- Selected platform name
- Selected platform logo
- Game backdrop: fan art, screenshot or title screen of the game being shown (running, selected, or
  the screensaver's), plus a `backdrop_source` attribute naming which one it is
- Screenshot of the running game (first ~30 seconds after it starts, then every
  `App.ScreenshotInterval` seconds)
- Selected platform details: manufacturer, hardware type, release year
- Connected controller count
- Connected controller name list
- Screensaver: running / not running
- Screensaver game cover and platform logo (the game the screensaver is showing; kept after it
  stops), plus `screensaver_game` and `screensaver_platform` attributes
- Last achievement date/time
- Last control mapping change date/time
- Last settings change date/time
- Last game start
- Last game end
- Host stats (polled every 60 seconds): CPU/GPU/NVMe temperatures, CPU load, memory used, data
  partition free space
- Host info (diagnostic): hardware model, CPU, kernel, display, IP address (from `batocera-info`)

### Home Assistant buttons

- Quit game
- Reboot
- Shutdown
- Controller inputs: up, down, left, right, A, B, start, select, page up (L1), page down (R1). Any
  input in EmulationStation's controller mapping can also be sent by publishing `input:<name>` (e.g.
  `input:l2`) to the command topic

## How it works

EmulationStation calls a shell script on every event (game start/end, platform selected,
screensaver, controller connect, etc). That script writes a line to a named pipe, which the daemon
reads and turns into MQTT state updates, using Home Assistant's MQTT discovery so entities appear
automatically without any YAML on the HA side.

`EmulationStation (event script) ─▶ FIFO ─▶ daemon ─▶ MQTT ─▶ Home Assistant`

For game and platform events, the event only says _what_ happened (which platform or game). The
daemon then fetches the details (game title, description, platform name, cover art, etc.) from
EmulationStation's local web API, falling back to the event's arguments if the API doesn't respond.
Platform logos come from the theme's logo folder instead.

`EmulationStation (event script) ─▶ FIFO ─▶ daemon ◀─▶ EmulationStation API`

The reverse path works too: buttons pressed in Home Assistant publish a command over MQTT, which the
daemon picks up and runs on the device: shutdown and reboot run a shell command, and quit game and
controller inputs go through the EmulationStation API.

`Home Assistant (buttons) ─▶ MQTT ─▶ daemon ─▶ Batocera (shell command or ES API)`

## Installing on a Batocera device

Grab a release build and copy it to the device (or use `scripts/deploy.sh <host>` to build and push
it over SSH in one step), then SSH to your Batocera box and run the installer from the extracted
directory:

```sh
./install.sh
```

This copies the binary and scripts to `/userdata/system/batocera2mqtt`, symlinks the event forwarder
into every EmulationStation event directory, and installs a Batocera service. On first install it
also generates `appsettings.json` with a device ID and MQTT client ID derived from the hostname
(with a random suffix, so nothing collides if you run more than one box). Fill in your broker
details there, then:

```sh
batocera-services enable batocera2mqtt
batocera-services start  batocera2mqtt
```

Re-running `install.sh` upgrades the binary and scripts in place without touching your config.
Upgrading from a release that used `appsettings.local.json` moves it to `appsettings.json`.

## Configuration

Settings live in `appsettings.json`, which is yours and is never overwritten by an upgrade. Anything
left out falls back to a built-in default. `appsettings.example.json` lists every setting with its
default, and is refreshed on each upgrade. Any setting can also be set as an environment variable
(`Mqtt__Password=...`, etc), which takes precedence over the file.

**Key settings:**

- `Mqtt`
  - Broker host/port/credentials and client ID
  - Host and username are required
- `Discovery`:
  - Discovery topic prefix and the device ID/name shown in Home Assistant
  - `WebApiPort` is the EmulationStation web API port (default `1234`)
- `App.EventPipe`
  - Path to the FIFO the event scripts write to
- `App.PlatformLogoDirectory`
  - Path to platform logo art
  - Defaults to the Carbon theme
  - Point this at a different theme's `art/logos` folder to use different artwork.
- `App.CoverCacheDirectory`
  - Where game covers are cached after being shrunk to 512px JPEG with `ffmpeg` (backdrops to
    1280px)
  - Safe to delete; covers are converted again on demand
- `App.BackdropMediaTypes`
  - Media to use for the game backdrop, in order of preference, as a comma-separated list
  - Default `FanArt,Image,TitleShot` (`Image` is the screenshot); e.g. `TitleShot,FanArt` to prefer
    title screens
- `App.ScreenshotInterval`
  - Seconds between screenshots of the running game (default `60`); `0` turns them off
  - Captured with Batocera's `/usr/bin/ffmpeg` (X11), shrunk to 960px JPEG
- `Commands`:
  - Shell command run for each Home Assistant power button (`Shutdown`, `Reboot`)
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

## Home Assistant

![Batocera Device](docs/images/home-assistant-device.jpg)

## Development

The daemon targets .NET 10 and is normally cross-compiled and pushed to a real device rather than
run locally, since it talks to `mkfifo`, `rsvg-convert`, the EmulationStation API, and
Batocera-specific paths that don't exist on a dev machine. For local testing, copy
`appsettings.example.json` to `appsettings.json` (git-ignored) and fill in your broker details;
`appsettings.Development.json` points the FIFO at `/tmp/batocera2mqtt.fifo`; `docs/SAMPLE_EVENTS`
has example event lines in the same `name|arg|arg` format the real event scripts write, which you
can pipe in by hand to exercise event handling without EmulationStation (with no ES API available,
game and platform details fall back to the event arguments):

```sh
echo "controller-connected|controller device" > /tmp/batocera2mqtt.fifo
```

```sh
while IFS= read -r line; do printf '%s\n' "$line" > /tmp/batocera2mqtt.fifo; done < docs/SAMPLE_EVENTS
```

```sh
dotnet build
dotnet run
```

## Packaging a release

```sh
scripts/package.sh
```

Builds the AOT binary and assembles a release directory with the binary, `appsettings.example.json`,
and scripts for use with `scripts/install.sh`.
