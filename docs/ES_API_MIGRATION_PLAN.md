# EmulationStation API Migration Plan

Goal: EmulationStation events tell the app _what happened_; the app then retrieves
the data it publishes to MQTT from the EmulationStation API (`localhost:1234`)
instead of from event arguments, `/tmp/game.xml`, or the filesystem.

## Current status

**Done:**

- `EmulationStationApiClient` exists and is registered as a typed `HttpClient`
  pointing at `localhost:1234` with a 3-second timeout.
- Models are in place: `Game`, `GameSystem`, `MediaFile`, `GameMediaType`, plus
  JSON converters.
- The Quit button goes through `/emukill`.

**Not started:** every event handler, the startup logic, and all image lookups
still read from event args, `/tmp/game.xml`, the theme logo folder, or the
`images/*-thumb.*` naming convention. Nothing calls the API client except Quit.

## Phase 0: Fix bugs in the existing API code

As written, every fetch would fail or come back `null`:

1. [EmulationStationApiClient.cs](../Batocera2Mqtt/Daemon/EmulationStation/EmulationStationApiClient.cs):
   `GetGameSystemAsync` returns `Task<Game?>` and uses `...Default.Game`. It should
   use `GameSystem` and `...Default.GameSystem`. It also doesn't escape
   `gameSystemId`.
2. `GetGameAsync` uses `systems/{id}/game/{gameId}`; the endpoint is `/games/`.
3. `GetGameMediaAsync` is missing the `/media/` segment. It should be
   `systems/{sys}/games/{id}/media/{type}`.
4. **The API sends booleans as strings** (`"favorite": "false"`,
   `"visible": "true"`, `"collection": "false"`):
   - `Game.Favorite`, `IsHidden`, and `IsKidGame` will throw `JsonException`.
   - All `GameSystem` bool fields will throw too.
   - `FlipBooleanConverter` calls `reader.GetBoolean()`, which also throws on a
     string.

   `TryRequestAsync` catches `JsonException` and returns `default` **without
   logging**, so the whole call silently returns `null`. Add a converter that
   reads both string and real booleans, plus a flipped variant for `visible`.
5. `Game.LastPlayed` has no `[JsonConverter(typeof(ApiDateConverter))]`;
   `"20261018T150530"` isn't ISO 8601, so it throws.
6. `Game` has no `Name` property even though the payload includes `name`. It's
   needed for the game title.
7. `StringToUriConverter` calls `new Uri("/systems/ps4/logo")`, which on Linux
   becomes an absolute `file:///systems/...` URI. Use `UriKind.Relative`.
8. `BooleanArrayToBooleanConverter.Write` writes `!value` (copy-paste from the
   flip converter). It's unused — delete it unless needed.
9. Log in the `JsonException` catch, otherwise mismatches like #4 are very hard
   to track down.

## Phase 1: Verify API behavior on the device

Check these with `curl` on the Batocera box before building on assumptions:

- **Game ID:** `game-selected` only provides a system and ROM path, but the API
  needs `{gameId}`. The ID is 32 hex characters, which suggests an MD5 of the ROM
  path. Verify: start a game, `curl localhost:1234/runningGame`, then
  `printf '%s' "<path>" | md5sum`. If they match, add a
  `GameId.FromPath(string)` helper. If not, check what ES's `HttpApi` source
  uses and find another lookup approach.
- **`/runningGame` with no game running:** 404, 201, or a JSON message? Determines
  how "no game" is detected.
- **`/systems/{id}/logo`:** content type (probably SVG from the active theme), and
  behavior for collections (`recent`) and grouped ports (`prboom`).
- **`/media/thumbnail` for a game with no thumbnail:** confirm it's a 404, then
  decide a fallback order, e.g. `Thumbnail → Image → BoxArt`.

## Phase 2: Images from the API

- **`ImagePublisher`:** add a `PublishAsync(string topic, MediaFile? media, ...)`
  overload that publishes `media.Data`, keeping the default image file as the
  fallback when `media` is `null`.
- **`SvgConverter` / `SvgSquare`:** both take file paths. Add overloads that take
  SVG text/bytes, or write the API response to a temp file and reuse the
  path-based code.
- **Logo cache:** cache the converted PNG per system ID, in memory or as
  `LogoCacheDirectory/{systemId}.png`. There's no source mtime to compare
  anymore, so a per-process cache plus the disk cache is enough; deleting the
  cache folder refreshes it (already documented).
- **New service:** replace `ImageHelpers` with something like
  `GameImageProvider`:
  - `GetSystemLogoAsync(systemId)` — fetch the logo, convert SVG → PNG, cache.
  - `GetGameCoverAsync(systemId, gameId)` — walk the media-type fallback order and
    return the first hit.

## Phase 3: Event handlers fetch from the API

The event becomes a trigger plus an identifier; data comes from the API.

| Event             | Identifier                                         | Fetch                                         | Publish                                                                                              |
| ----------------- | -------------------------------------------------- | --------------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| `system-selected` | `args[0]` = system ID                              | `GET /systems/{id}`                           | `SystemName = sys.Name` (full name), logo from API, cover reset                                      |
| `game-selected`   | `args[0..1]` = system ID + ROM path → game ID      | `GET /systems/{sys}/games/{id}`, `/systems/{sys}` | `SelectedGame = game.Name`, system fields; logo and cover from API                               |
| `game-start`      | none                                               | `GET /runningGame`                            | Same as `game-selected`, plus `CurrentGame` and start time; fall back to event args if `null`        |
| `game-end`        | —                                                  | none                                          | Unchanged                                                                                            |

- **Fallbacks:** if the API returns `null` (ES busy or restarting), fall back to
  event args so state doesn't break. The 3-second timeout bounds how long a
  handler can block.
- **`GetSystemId(romPath)`:** the path-splitting hack goes away;
  `Game.GameSystemName` provides the system.
- **`SystemCatalog`:** the API has no icons, so keep the catalog for **icons
  only**, using its names only as a fallback when the API fails. Names can then
  be stripped from `game-systems.json` or kept as fallbacks.
- **Optional new attributes:** description, release date, play count, family.
  Covers the "Current game description" item in `TODO.md`.

## Phase 4: Startup

In [StartupStateWorker.cs](../Batocera2Mqtt/Daemon/Startup/StartupStateWorker.cs):

- Replace `EmulatorProcessCheck` + `gameInfo.ReadCurrent()` with a single
  `GET /runningGame`; if it returns a game, dispatch `game-start`.
- ES may not be up when the daemon starts. Retry `/runningGame` (or `/isIdle`) a
  few times with a delay; `StartupRetry` may already be reusable for this.
- Leave the `/dev/input/js*` controller scan as-is.

## Phase 5: Remove what's no longer needed

- `GameInfo.cs`, `GameXmlEntry.cs`, `AppOptions.GameXmlPath`
- `ImageHelpers.cs` (or whatever the new provider doesn't reuse)
- `AppOptions.SystemLogoDirectory` and its `appsettings.json` key
- `EmulatorProcessCheck.cs`, if startup no longer uses it
- `CommandOptions.Quit` and the `"Quit"` command in `appsettings.json` (Quit uses
  the API now)
- Update `SAMPLE_EVENTS` and the README to describe the "event triggers a fetch"
  model
- Move the hard-coded ES base URL (`localhost:1234/`) into config
  (`Discovery.WebApiPort` already holds the port)

## Stays event-driven

No API equivalent exists for these, so they keep reading event args:

- Controller connect/disconnect
- Screensaver start/stop
- Power (quit, reboot, sleep, wake)
- Settings and controls changed
- Achievements

## HA card compatibility

`batocera2mqtt-ha-card` reads `selected_game`, `system_icon`, `system_name`, and
similar attributes. Keep the attribute names; only values change. System names
will become ES's full names (e.g. "PlayStation 4") rather than the names from
`game-systems.json`.

## Testing

Converter tests against the sample payloads in `Game.cs` and `GameSystem.cs` are
the cheapest step and would catch Phase 0 items #4, #5, and #7. For handler
tests, add a small `HttpMessageHandler` stub so handlers can run without a
device.

## Suggested order

1. Phase 0 (bug fixes)
2. Phase 1 (verify on device)
3. Converter tests
4. Phases 2 → 5

Phase 1's game-ID check is the one unknown that could change the design for
`game-selected`.
