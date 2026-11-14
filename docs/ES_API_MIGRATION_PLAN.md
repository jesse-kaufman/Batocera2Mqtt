# EmulationStation API Migration Plan

Goal: EmulationStation events tell the app _what happened_; the app then retrieves the data it
publishes to MQTT from the EmulationStation API (`localhost:1234`) instead of from event arguments,
`/tmp/game.xml`, or the filesystem.

## Current status

**Done:**

- `EmulationStationApiClient` exists and is registered as a typed `HttpClient` pointing at
  `localhost:1234` with a 3-second timeout.
- Models are in place: `Game`, `GameSystem`, `MediaFile`, `GameMediaType`, plus JSON converters.
- The Quit button goes through `/emukill`.

**Not started:** every event handler, the startup logic, and all image lookups still read from event
args, `/tmp/game.xml`, the theme logo folder, or the `images/*-thumb.*` naming convention. Nothing
calls the API client except Quit.

## Phase 0: Fix bugs in the existing API code

As written, every fetch would fail or come back `null`:

1. [x] [EmulationStationApiClient.cs](../Batocera2Mqtt.App/Daemon/EmulationStation/EmulationStationApiClient.cs):
       `GetGameSystemAsync` returns `Task<Game?>` and uses `...Default.Game`. It should use
       `GameSystem` and `...Default.GameSystem`. It also doesn't escape `gameSystemId`.
2. [x] `GetGameAsync` uses `systems/{id}/game/{gameId}`; the endpoint is `/games/`.
3. [x] `GetGameMediaAsync` is missing the `/media/` segment. It should be
       `systems/{sys}/games/{id}/media/{type}`.
4. [x] **The API sends booleans as strings** (`"favorite": "false"`, `"visible": "true"`,
       `"collection": "false"`):
   - `Game.Favorite`, `IsHidden`, and `IsKidGame` will throw `JsonException`.
   - All `GameSystem` bool fields will throw too.
   - `FlipBooleanConverter` calls `reader.GetBoolean()`, which also throws on a string.

   `TryRequestAsync` catches `JsonException` and returns `default` **without logging**, so the whole
   call silently returns `null`. Add a converter that reads both string and real booleans, plus a
   flipped variant for `visible`.

5. [x] `Game.LastPlayed` has no `[JsonConverter(typeof(ApiDateConverter))]`; `"20261018T150530"`
       isn't ISO 8601, so it throws.
6. [x] `Game` has no `Name` property even though the payload includes `name`. It's needed for the
       game title.
7. [x] `StringToUriConverter` calls `new Uri("/systems/ps4/logo")`, which on Linux becomes an
       absolute `file:///systems/...` URI. Use `UriKind.Relative`.
8. [x] `BooleanArrayToBooleanConverter.Write` writes `!value` (copy-paste from the flip converter).
       It's unused — delete it unless needed.
9. [x] Log in the `JsonException` catch, otherwise mismatches like #4 are very hard to track down.

## Phase 1: Verify API behavior on the device

Results are recorded in [API_ENDPOINTS.md](API_ENDPOINTS.md).

- [x] **Game ID:** the ID is the lowercase hex MD5 of the full ROM path (verified against three
      games). `GameId.FromPath(string)` is added and tested.
- [x] **`/runningGame` with no game running:** returns `201` with `{ "msg": "NO GAME RUNNING" }`.
      `GetRunningGameAsync` returns `null` on `201` without deserializing. `/isIdle` also returns
      `201` when idle.
- [x] **`/systems/{id}/logo`:** returns binary image data or SVG text, so branch on
      `MediaFile.Mimetype`. Collections and built-in systems have their own logos.
- [x] **Missing media:** returns `404`, which the client maps to `null` without logging. Cover
      fallback order: `Thumbnail → Image → BoxArt → default image (from config)`.

## Phase 2: Game covers from the API

System logos are unchanged: they still come from the theme logo folder, with SVGs converted and
cached by `SvgConverter`. Only game covers move to the API.

- [x] **`ImagePublisher`:** make the private `PublishAsync` take bytes (`byte[]?`, since
  `MqttConnection.PublishBinaryAsync` takes `byte[]`) instead of a path, with `null` meaning "use
  the default image":
  - `PublishGameCoverAsync` takes `MediaFile?` and passes `media?.Data` through.
  - `PublishSystemLogoAsync` keeps taking a path; it reads the file and passes the bytes in.
  - Read the default image once (lazily or at construction) instead of on every fallback.
- [x] **`ImageHelpers`:** replace `FindCover(romPath)` (game.xml + `images/*-thumb.*` convention) with
  `GetGameCoverAsync(systemId, gameId)`, which walks `Thumbnail → Image → BoxArt` and returns the
  first hit. Swap the `GameInfo` dependency for `EmulationStationApiClient`. Handlers call it with
  `GameId.FromPath(romPath)` until Phase 3 reworks them. Fallback order is tested in
  [GameCoverTests.cs](../Batocera2Mqtt.Tests/Images/GameCoverTests.cs).
  `FindSystemLogoAsync` stays as-is.
- [x] **Optional cleanup (independent of the migration):** `SvgConverter` writes the squared SVG from
  `SvgSquare.Wrap` to a temp file just so `rsvg-convert` can read it. Omit the input file argument
  (`rsvg-convert` then reads stdin) and write the string to `process.StandardInput` instead; that removes the temp file, `MakeSquareSvgAsync`'s
  file write, and `MaybeCleanupWrappedSvg`. The PNG output stays a file (it's the disk cache).

## Phase 3: Event handlers fetch from the API

The event becomes a trigger plus an identifier; data comes from the API. Implemented in
[CurrentGameEventHandlers.cs](../Batocera2Mqtt.App/Features/CurrentGame/CurrentGameEventHandlers.cs).

| Event             | Identifier                                          | Fetch                                                                      | Publish                                                                                  |
| ----------------- | --------------------------------------------------- | -------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------- |
| `system-selected` | `args[0]` = system ID                               | `GET /systems/{id}`                                                        | System fields, logo from files, game details and cover cleared                           |
| `game-selected`   | `args[0..1]` = system ID + ROM path → game ID       | `GET /systems/{sys}/games/{id}`, `/systems/{sys}`                          | `SelectedGame = game.Name`, system fields, game details; logo from files, cover from API |
| `game-start`      | `args[0]` = ROM path → game ID; system ID from path | `GET /systems/{pathSys}/games/{id}`, else `/runningGame` (if path matches) | Same as `game-selected`, plus `CurrentGame` and start time                               |
| `game-end`        | —                                                   | none                                                                       | Unchanged                                                                                |

- [x] **Fallbacks:** if the API returns `null` (ES busy or restarting), the game title comes from
  event args, the system name from `SystemCatalog`, and game details are cleared. The 3-second
  timeout bounds how long a handler can block.
- [x] **System ID for `game-start`:** the event has no system ID, so the path segment
  (`/userdata/roms/{sys}/`) is still used to look the game up; after that, `Game.GameSystemId` is
  used. `/runningGame` is the fallback (ES may not have marked the game as running yet when
  `game-start` fires, so it isn't the first choice).
- [x] **System names:** from the API (ES full names, e.g. "PlayStation 4"). `SystemCatalog` supplies
  icons, and names only when the API fails. API systems are cached in memory per system ID.
- [x] **New attributes** (left out of the payload when unset):
  - System: `system_manufacturer`, `system_hardware_type`, `system_release_year`
  - Game (selected game, which is also the running game while playing): `game_description`,
    `game_genre`, `game_developer`, `game_publisher`, `game_family`, `game_players`,
    `game_release_date`, `game_rating` (0–1, null when unrated), `game_favorite`,
    `game_play_count`, `game_last_played`, `game_play_time` (seconds)

  Covers the "Current game description" item in `TODO.md`.

## Phase 4: Startup

In [StartupStateWorker.cs](../Batocera2Mqtt.App/Daemon/Startup/StartupStateWorker.cs):

- [x] Replace `EmulatorProcessCheck` + `gameInfo.ReadCurrent()` with a single `GET /runningGame`; if
  it returns a game, dispatch `game-start`.
- [x] **No retry:** a game can't be running without ES, and ES answers the API while a game runs. If
  ES isn't up yet, nothing is running and ES sends its own events once it starts. (If ES is down,
  the client logs one "API unreachable" error at startup.)
- [x] Leave the `/dev/input/js*` controller scan as-is.

## Phase 5: Remove what's no longer needed

- `GameInfo.cs`, `GameXmlEntry.cs`, `AppOptions.GameXmlPath`
- The cover-by-convention code in `ImageHelpers.cs` (`FindCover`, `FindCoverByConvention`)
- `EmulatorProcessCheck.cs`, if startup no longer uses it
- `CommandOptions.Quit` and the `"Quit"` command in `appsettings.json` (Quit uses the API now)
- Update `SAMPLE_EVENTS` and the README to describe the "event triggers a fetch" model
- Move the hard-coded ES base URL (`localhost:1234/`) into config (`Discovery.WebApiPort` already
  holds the port)

## Stays event-driven

No API equivalent exists for these, so they keep reading event args:

- Controller connect/disconnect
- Screensaver start/stop
- Power (quit, reboot, sleep, wake)
- Settings and controls changed
- Achievements

## HA card compatibility

`batocera2mqtt-ha-card` reads `selected_game`, `system_icon`, `system_name`, and similar attributes.
Keep the attribute names; only values change. System names will become ES's full names (e.g.
"PlayStation 4") rather than the names from `game-systems.json`.

## Testing

Converter tests against the sample payloads are in
[ApiJsonTests.cs](../Batocera2Mqtt.Tests/EmulationStation/ApiJsonTests.cs) (models, converters,
and `GameId`). For handler tests, add a small `HttpMessageHandler`
stub so handlers can run without a device.

## Suggested order

1. [x] Phase 0 (bug fixes)
2. [x] Phase 1 (verify on device)
3. [x] Converter tests
4. [x] Phase 2 (game covers from the API)
5. [x] Phase 3 (event handlers)
6. [x] Phase 4 (startup)
7. [ ] Phase 5 (cleanup)
