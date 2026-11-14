# EmulationStation API

- [Current State](#current-state)
  - [GET `/isIdle`](#get-isidle)
  - [GET `/runningGame`](#get-runninggame)
- [System Control](#system-control)
  - [GET `/restart`](#get-restart)
  - [GET `/quit`](#get-quit)
  - [GET `/emukill`](#get-emukill)
  - [GET `/reloadgames`](#get-reloadgames)
- [Notifications/Messages](#notificationsmessages)
  - [POST `/messagebox`](#post-messagebox)
  - [POST `/notify`](#post-notify)
  - [POST `/launch`](#post-launch)
  - [POST `/input`](#post-input)
- [Game System / Game Information](#game-system--game-information)
  - [GET `/systems`](#get-systems)
  - [GET `/systems/{systemId}`](#get-systemssystemid)
  - [GET `/systems/{systemId}/logo`](#get-systemssystemidlogo)
  - [GET `/systems/{systemId}/games`](#get-systemssystemidgames)
  - [GET `/systems/{systemId}/games/{gameId}`](#get-systemssystemidgamesgameid)
  - [GET `/systems/{systemId}/games/{gameId}/media/{mediaType}`](#get-systemssystemidgamesgameidmediamediatype)
- [Game Management](#game-management)
  - [POST `/systems/{systemId}/games/{gameId}`](#post-systemssystemidgamesgameid)
  - [POST `/systems/{systemId}/games/{gameId}/media/{mediaType}`](#post-systemssystemidgamesgameidmediamediatype)
  - [POST `/addgames/{systemId}`](#post-addgamessystemid)
  - [POST `/removegames/{systemId}`](#post-removegamessystemid)
- [Other](#other)
  - [GET `/caps`](#get-caps)
- [Static Files](#static-files)
  - [Path `/resources/*`](#path-resources)
  - [Path `/*`](#path-)

## Current State

### GET `/isIdle`

Gets system idle status.

**Response:**

```json
// No game running [HTTP 201]
[true]

// Game running
[false]
```

### GET `/runningGame`

Gets information about the currently-running game (if any).

**Response:**

```json
// No game running [HTTP 201]
{ "msg": "NO GAME RUNNING" }

// Game running
{
  "id": "b236f365c5618b637c83826109ef810f",
  "path": "/userdata/roms/ps4/CUSA00579/LEGO Batman 3 - Beyond Gotham.ps4",
  "name": "LEGO Batman 3 - Beyond Gotham",
  "systemName": "ps4",
  "desc": "LEGO Batman 3: Beyond Gotham is the sequel to the adventures of Batman and all his friends from the Justice League on PS4. This time, the group will have to thwart the plans of the infamous Brainiac supported by the Joker and other super-villains. Of course, we still find this mix of action and humor specific to the LEGO series.",
  "genre": "Action, Adventure",
  "image": "/systems/ps4/games/b236f365c5618b637c83826109ef810f/media/image",
  "marquee": "/systems/ps4/games/b236f365c5618b637c83826109ef810f/media/marquee",
  "thumbnail": "/systems/ps4/games/b236f365c5618b637c83826109ef810f/media/thumbnail",
  "fanart": "/systems/ps4/games/b236f365c5618b637c83826109ef810f/media/fanart",
  "rating": "0.75",
  "releasedate": "20141111T000000",
  "developer": "TT Games",
  "publisher": "Warner Bros. Interactive Entertainment",
  "genres": "10,13",
  "players": "2",
  "favorite": "false",
  "hidden": "false",
  "kidgame": "false",
  "playcount": "1",
  "lastplayed": "20261018T154242",
  "gametime": "233",
  "lang": "en"
}
```

## System Control

### GET `/restart`

Restarts EmulationStation.

### GET `/quit`

Quits EmulationStation.

### GET `/emukill`

Kills the running emulator.

### GET `/reloadgames`

Re-scans games and updates gamelist.xml.

## Notifications/Messages

### POST `/messagebox`

Displays a dialog box in EmulationStation.

- _Body must contain the message text as text/plain_

### POST `/notify`

Displays a notification in EmulationStation.

- _Body must contain the message text as text/plain_

### POST `/launch`

Launches a game based on file path to ROM.

- _Body must contain the exact file path as text/plain_

### POST `/input`

Sends a button input event as if the corresponding button was pressed on a controller.

- _Body must contain an input name (left, right, up, down, a, b...) as text/plain_

## Game System / Game Information

### GET `/systems`

Gets list of game systems.

**Response:**

```json
[
  // ...
  {
    "name": "ps3",
    "fullname": "PlayStation 3",
    "hardwareType": "console",
    "manufacturer": "Sony",
    "releaseYear": 2006,
    "theme": "ps3",
    "theme": "ps3",
    "extensions": [".iso", ".ps3", ".psn", ".squashfs"],
    "visible": "true",
    "collection": "false",
    "gamesystem": "true",
    "groupsystem": "false",
    "totalGames": 41,
    "visibleGames": 41,
    "favoriteGames": 2,
    "playedGames": 6,
    "hiddenGames": 0,
    "mostPlayedGame": "LEGO The Hobbit",
    "logo": "/systems/ps3/logo"
  },
  {
    "name": "favorites",
    "fullname": "favorites",
    "hardwareType": "auto collection",
    "manufacturer": "Collections",
    "theme": "auto-favorites",
    "theme": "auto-favorites",
    "visible": "true",
    "collection": "true",
    "gamesystem": "true",
    "groupsystem": "false",
    "totalGames": 2,
    "visibleGames": 2,
    "favoriteGames": 2,
    "playedGames": 2,
    "hiddenGames": 0,
    "mostPlayedGame": "LEGO The Hobbit",
    "logo": "/systems/favorites/logo"
  },
  {
    "name": "recent",
    "fullname": "last played",
    "hardwareType": "auto collection",
    "manufacturer": "Collections",
    "theme": "auto-lastplayed",
    "theme": "auto-lastplayed",
    "visible": "true",
    "collection": "true",
    "gamesystem": "true",
    "groupsystem": "false",
    "totalGames": 50,
    "visibleGames": 50,
    "favoriteGames": 1,
    "playedGames": 50,
    "hiddenGames": 0,
    "mostPlayedGame": "The Legend of Zelda : Ocarina of Time Master Quest",
    "logo": "/systems/recent/logo"
  }
  // ...
]
```

### GET `/systems/{systemId}`

_Gets a specific system._

**Response:**

```json
{
  "name": "ps3",
  "fullname": "PlayStation 3",
  "hardwareType": "console",
  "manufacturer": "Sony",
  "releaseYear": 2006,
  "theme": "ps3",
  "theme": "ps3",
  "extensions": [".iso", ".ps3", ".psn", ".squashfs"],
  "visible": "true",
  "collection": "false",
  "gamesystem": "true",
  "groupsystem": "false",
  "totalGames": 41,
  "visibleGames": 41,
  "favoriteGames": 2,
  "playedGames": 6,
  "hiddenGames": 0,
  "mostPlayedGame": "LEGO The Hobbit",
  "logo": "/systems/ps3/logo"
}
```

### GET `/systems/{systemId}/logo`

Gets logo for specified system ID.

**Response:**

- _Binary image data or SVG text._

### GET `/systems/{systemId}/games`

Gets list of all games for specified system ID.

**Response:**

```json
[
  // ...
  {
    "id": "ca36a0c5269773d5af3b2657fe898d09",
    "path": "/userdata/roms/ps3/LEGO Harry Potter - Years 5-7 (BLUS30794) [v1.01].squashfs",
    "name": "LEGO Harry Potter - Years 5-7 (BLUS30794) [v1.01]",
    "systemName": "ps3",
    "desc": "The game will whisk you away to familiar locations from books 5-7 Order of the Phoenix, Half-Blood Prince and The Deathly Hallows, including Grimmauld Place, the Ministry of Magic and Godric's Hollow.",
    "image": "/systems/ps3/games/ca36a0c5269773d5af3b2657fe898d09/media/image",
    "video": "/systems/ps3/games/ca36a0c5269773d5af3b2657fe898d09/media/video",
    "marquee": "/systems/ps3/games/ca36a0c5269773d5af3b2657fe898d09/media/marquee",
    "thumbnail": "/systems/ps3/games/ca36a0c5269773d5af3b2657fe898d09/media/thumbnail",
    "fanart": "/systems/ps3/games/ca36a0c5269773d5af3b2657fe898d09/media/fanart",
    "rating": "0.000000",
    "releasedate": "not-a-date-time",
    "developer": "Traveller's Tales",
    "publisher": "WB Games",
    "favorite": "false",
    "hidden": "false",
    "kidgame": "false",
    "playcount": "1",
    "lastplayed": "20261031T130903",
    "gametime": "68",
    "lang": "en"
  },
  {
    "id": "526eddd23b66b0d9e6a8a218a9735b10",
    "path": "/userdata/roms/ps3/Marvel - Ultimate Alliance (BLUS30010) [v1.00].squashfs",
    "name": "Marvel - Ultimate Alliance (BLUS30010) [v1.00]",
    "systemName": "ps3",
    "desc": "Marvel: Ultimate Alliance 2 is the second game in the Marvel: Ultimate Alliance series, and is loosely based on the events of the Civil War comic book story line. It brings with it a larger roster of heroes and villains to play as, as well as more ways to utilize your team in battle.",
    "image": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/image",
    "video": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/video",
    "marquee": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/marquee",
    "thumbnail": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/thumbnail",
    "rating": "0.000000",
    "releasedate": "not-a-date-time",
    "developer": "Vicarious Visions",
    "publisher": "Activision",
    "favorite": "false",
    "hidden": "false",
    "kidgame": "false",
    "playcount": "0",
    "lastplayed": "0",
    "gametime": "0",
    "lang": "en"
  }
  // ...
]
```

### GET `/systems/{systemId}/games/{gameId}`

Gets specified game.

**Response:**

```json
{
  "id": "526eddd23b66b0d9e6a8a218a9735b10",
  "path": "/userdata/roms/ps3/Marvel - Ultimate Alliance (BLUS30010) [v1.00].squashfs",
  "name": "Marvel - Ultimate Alliance (BLUS30010) [v1.00]",
  "systemName": "ps3",
  "desc": "Marvel: Ultimate Alliance 2 is the second game in the Marvel: Ultimate Alliance series, and is loosely based on the events of the Civil War comic book story line. It brings with it a larger roster of heroes and villains to play as, as well as more ways to utilize your team in battle.",
  "image": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/image",
  "video": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/video",
  "marquee": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/marquee",
  "thumbnail": "/systems/ps3/games/526eddd23b66b0d9e6a8a218a9735b10/media/thumbnail",
  "rating": "0.000000",
  "releasedate": "not-a-date-time",
  "developer": "Vicarious Visions",
  "publisher": "Activision",
  "favorite": "false",
  "hidden": "false",
  "kidgame": "false",
  "playcount": "0",
  "lastplayed": "0",
  "gametime": "0",
  "lang": "en"
}
```

### GET `/systems/{systemId}/games/{gameId}/media/{mediaType}`

Gets specified media for a game.

**Valid media types:**

- `image` - main image, usually a screenshot
- `video` - preview video
- `marquee` - game logo
- `thumbnail` - box art
- `fanart` - fan art
- `titleshot` - title/start screen
- `manual` - user manual
- `magazine` - magazine scan
- `map` - game map
- `bezel` - bezel overlay
- `cartridge` - game cartridge image
- `boxart` - alternate box art
- `boxback` - back of box art
- `wheel` - logo for use in wheel
- `mix` - combined composite image

**Response:**

- _Returns binary image data._

## Game Management

### POST `/systems/{systemId}/games/{gameId}`

Updates game metadata.

- _Body must contain the game metadata to save as application/json_

### POST `/systems/{systemId}/games/{gameId}/media/{mediaType}`

Adds media to a game.

- _Body must contain the file bytes to save. Content-type must be valid._

### POST `/addgames/{systemId}`

Adds games to game system list.

- _Body must contain partial gamelist.xml file as application/xml_

### POST `/removegames/{systemId}`

Removes game(s) from game system list.

- _Body must contains partial gamelist.xml file as application/xml_

## Other

### GET `/caps`

Gets capability info.

## Static Files

### Path `/resources/*`

Serves files from `/usr/share/emulationstation/resources`

### Path `/*`

Serves files from `/usr/share/emulationstation/resources/services`
