# ChangeLog

This file lists notable changes for each release. It excludes conventional commit prefixes such as
`style:`, `test:`, `docs:`, and `chore:` in order to focus on the most important changes. To view
all changes, see the release notes or click the "View all changes..." link after a release.

A release with no changes listed here means all changes for that release were one of the above
prefixes.

## [2026.12.0](https://github.com/jesse-kaufman/Batocera2Mqtt/compare/v2026.11.2...2026.12.0) - _28 December 2026_

### Bug fixes

- resend state on reconnect

_[View all changes in 2026.12.0 »](https://github.com/jesse-kaufman/Batocera2Mqtt/compare/v2026.11.2...2026.12.0)_

## [v2026.11.2](https://github.com/jesse-kaufman/Batocera2Mqtt/compare/v2026.11.1...v2026.11.2) - _29 November 2026_

### New features

- add load average sensor
- publish game count with platforms/collections
- indicate if platform logo image is the default fallback
- add buttons for d-pad, a, b, x, y, select, start, and page up/down input events
- **remote:** add `x`/`y` button support

### Improvements

- use 2:1 aspect ratio for platform logo instead of square
- add L1/R1 to page up/down for clarity
- **remote:** rename d-pad inputs so they get sorted together
- install event handler script for `settings-changed`, `controls-changed`, and `config-changed`

_[View all changes in v2026.11.2 »](https://github.com/jesse-kaufman/Batocera2Mqtt/compare/v2026.11.1...v2026.11.2)_

## v2026.11.1 - _28 November 2026_

### New features

- add game system library and publish info with game-start event
- add device sensor discovery publishing
- add handlers for `game-selected` and `system-selected` events
- add DiscoveryPublisher to abstract MQTT layer completely and build topic programmatically
- handle controller connect/disconnect events
- add support for shutdown/reboot events
- add support for quit, sleep, wake, reboot, and suspend events
- add LastGameStart and LastGameEnd to main device sensor attributes
- add support for resume event
- handle achievements events from Batocera
- add settings feature for `controls-changed` and `settings-changed` events
- add quit, shutdown, and reboot buttons
- track selected game in attributes
- add support for subscribing to topics with resubscribe in MqttConnection
- add support for incoming command events from MQTT
- add placeholders for commands in CurrentGame and Power features
- add support for device availability
- read input from FIFO instead of stdin for handling actual Batocera events
- add EmulationStation event handler script
- add initial event script installer
- add Batocera service wrapper script
- add package.sh and install.sh scripts
- improve readability of console output
- run actual commands when receiving quit/shutdown/reboot events and allow overriding in appsettings.local.json
- add support for current game cover image entity
- add support for selected system logo image entity
- **controllers:** add "Connected Controllers" sensor
- **controllers:** add support for looking up controller names from device path
- add event data logging in debug
- add Batocera version number to device info
- add EnabledByDefault to DiscoveryBase
- add support for configuration\_url on device
- read path to cover image from `/tmp/game.xml` and fall back to path parsing
- add GameInfo class for parsing `/tmp/game.xml`
- add support for sending `game-start` event on startup if emulator is already playing
- emit `controller-connected` on startup for each controller to initialize state
- add EmulationStation API client
- add boolean array -&gt; boolean converter
- add helper to generate game ID based on ROM path
- add system stats to attributes
- add screensaver game/system images and game title entities
- read OS version, boot time, and other host details from filesystem
- add support for handling custom collections
- add game backdrop entity
- add screenshot and update every 30s while playing

### Improvements

- use test for top level of subscription topic in testing
- use pipe-delimited arguments for simpler space processing while testing
- log message with number of features
- read game system info from game-systems.json
- move BatoceraEvent to Common/Events
- rework state to be device-based instead of per-feature
- rework DeviceInfo to have stable values for some properties
- mark GetSystemId() as static
- use Enum for allowed device state values
- use partial method for logging unhandled Batocera events
- rename variables for improved clarity
- set StateTopic in DiscoveryPublisher instead of per sensor
- use record class for SensorDiscovery to simplify optional property setting
- read device ID and name from settings and provide defaults
- clean up duplicated code and improve separation of concerns in discovery publish and device info process
- improve consistency of naming with game systems
- remove Screensaver = false in device attributes when sending game state updates
- add icon for Current Game sensor
- use partial methods for logging
- use strongly-typed config for MQTT options
- use strongly-typed options instead of reading configuration directly with IConfiguration
- organize and make Program.cs easier to read
- hoist announce logic to ISensorFeature and store sensor configuration on Sensors property for reduced duplication
- rename ISensorFeature to IFeature to better represent the interface purpose
- add async/await to methods with more than a single awaitable call
- merge files in Common/Events with Daemon directory for better encapsulation
- remove unneeded variables in event handlers
- move DeviceState to Common since it is used by all features
- rework DeviceState using modern syntax
- use property syntax instead of positional for DeviceAttributes so properties can be initialized
- move DeviceAttributes to Common/Models
- move DeviceIdentity into Models directory
- move DeviceIdentity and SystemCatalog to Common for better organization
- move game-systems.json to /Data for quicker access
- move config defaults to appsettings.json for centralized management and to provide full settings structure example
- improve organization across project
- break up Program.cs for better encapsulation
- add support for button discovery and improve code reuse in discovery publishing
- rename button/sensor discovery classes and move out of Discovery directory for flatter but organized models directory
- organize discovery-related classes into Daemon/Discovery
- move SystemInfo to Common/Models
- flatten Features directory
- built base topic for device by prefixing with "batocera2mqtt-v2"
- update icons for sensors/buttons
- send null state when handling system selected event
- improve organization by enforcing layer dependency direction
- move MQTT connect to MqttConnection
- rename MqttWorker to AnnouncementWorker to better reflect its function
- rework state publishing to be event-driven
- add support for reconnect to MqttConnection
- use calculated controller count instead of tracking separately from connected controllers
- improve handling of unexpected shutdown
- remove unneeded Task.Delay from AnnouncementWorker
- validate all configuration and report errors instead of one at a time
- remove private from partial method
- add exponential backoff for unreachable MQTT broker and stop immediately if MQTT auth fails
- rename Id to DeviceId in DeviceIdentity
- log handled event in debug
- wrap SVG before converting to make 512x512 PNGs with logo centered
- break out SVG conversion into separate class
- **current-game:** rename `commands` to `commandRunner`
- use "Gaming System" for model
- use "Batocera" for manufacturer
- use "no [x] selected" for game/system instead of "none"
- **achievements:** set device class to `timestamp`
- **current-game:** add icon to image entities
- **current-game:** reset current game cover on `system-selected` event
- **achievements:** provide default for non-datetime last achievement state
- **controllers:** cast controller\_count to int
- **controllers:** add unit of measurement to controller count
- **controllers:** read controller name from sysfs path instead of kernel-reported
- **power:** rename `commands` to `commandRunner` for clarity
- improve organization to make things easier to find
- rename DeviceIdentity to DeviceConfig to better reflect its purpose
- organize controller-related code to Features/Controllers
- refactor:move svg classes to Daemon with ImagePublisher
- move ControllerNameResolver DI registration to FeatureSetup.cs
- set hardware version to value from PRETTY\_NAME in /etc/os-release
- **current-game:** rename "Current game" to "Current game title"
- use full Batocera release for model and version only for hardware version
- flip if logic to reduce nesting
- read game thumb and title from `game.xml` with fallback
- move GameInfo to CurrentGame
- move DI for features from DaemonSetup to FeatureSetup
- prevent reading from `game.xml` if current game path does not match
- **current-game:** add debug logging
- add additional logging
- move Startup.cs to ./Daemon
- break up FindSystemLogo() into smaller single-purpose methods
- move logic for game/system images out of ImagePublisher
- **system-state:** rethrow error in ExecuteAsync
- rename TotalGameTime to TotalPlaytime on `Game`
- adjust naming for EmulationStation API namespace and classes
- **current-game:** use API instead of CLI for quitting game
- move ImageHelpers to root Features dir
- rename Controllers to GameControllers for clarity
- move startup-related classes into Daemon.Startup
- organize MQTT functionality together
- move discovery option classes into Discovery
- continue improving organization
- organize into project subdir and add tests project
- organize to avoid referencing items in Features from Daemon
- organize Batocera2Mqtt.Daemon by functionality
- move GameXmlEntry to separate file
- move event handlers and entity setup outside \*Feature.cs file for better discovery
- rename Game.GameSystemName to GameSystemId
- rename main Batocera2Mqtt dir to Batocera2Mqtt.App
- get current running game from ES API instead of XML file
- pipe SVG to rsvg-convert and read from output instead of using temp files
- get game cover from ES API
- improve game cover / image handling/publishing
- rework game/system state and publishing to use API and add additional properties to models
- rework startup to use API and improve startup logic
- clean up unused code
- remove unused `Quit` from command runner
- read API port from config
- split current game cover and selected game cover into separate entities
- remove timestamp from DeviceAttributes
- remove using game-systems.json for game system name/icon and drop game system icon
- store screensaver state in temp file so it can be restored when the service is restarted
- resize game cover images and cache before sending to MQTT
- remove shortening of assembly when logged
- improve default log level settings
- allow setting category on any entity and sort appropriately
- skip some temperature sensors that aren't super useful
- make clear separation between host OS/Batocera (system) and gaming systems (platform)
- add mostly-static attributes to main state sensor and remove attributes that change often
- adjust which attributes get reset on power off/reset and which keep their values
- use logo-tri.png for default image
- use title case for collection titles
- send info for game being shown on screensaver to MQTT
- move shutdown/reboot into "controls" section of device page
- move defaults to \*Options classes instead of appsettings.json
- read version from package.json instead of hardcoded string

### Bug fixes

- rename User to Username and Pass to Password in MQTT config
- add explicit getter for properties instead of relying on reflection
- update namespace for AppJsonContext
- load state topic from DeviceIdentity in UpdateAsync()
- remove default for StateTopic in SensorDiscovery
- use string enum converter when generating JSON
- register screensaver feature in Program and with event dispatcher
- replace copied sensor config with actual controller count sensor config
- use ImmutableSortedSet instead of ImmutableHashSet for consistent ordering of controller list
- use -v3 for base topic
- move StateTopic to DiscoverySensor and initialize in DiscoverySensor() to prevent adding to button entities
- register PowerFeature
- add async/await to UpdateAsync()
- update registration of SystemCatalog to use new constructor arguments
- add missing `settings-changed` and `controls-changed` entries in dispatcher map
- use updated path to service script
- improve error handling when unable to connect to MQTT
- remove rename of binary in package.sh since it is lowercase now by default
- re-apply env vars and CLI arguments after reading appsettings.local.json to preserve proper precedence
- register DiscoveryImage in AppJsonContext
- correct shape of discovery payload so entities appear in HA
- **screensaver:** set screensaver attribute to false in HandleScreensaverStopAsync()
- **current-game:** set device state to "Idle" on system selected
- **current-game:** set device state to idle on game select
- **settings:** use `mdi:cog` instead of nonexistent `mdi:gear`
- use correct path to EmulationStation scripts when installing event links
- remove escaping from arguments
- **current-game:** fix swapped indexes when reading args
- **current-game:** use name from `game.xml` for title with fallback to args
- prevent updating device state if screensaver is active when handling `game-selected`
- register ImageHelpers in DI and fix typo in class name
- **current-game:** set SelectedGame to null in `system-selected` event
- fix using directive
- fix using directives missed in last few commits
- correct game/media endpoint paths and system return type
- parse string booleans from API responses
- add Game.Name and parse LastPlayed timestamp
- parse system logo path as relative URI
- log API response deserialization failures
- read Game.Description from `desc` property in response
- add missing DI registrations
- correct screensaver state handling
- make screensaver a true binary sensor in HA
- allow sending null for main sensor to avoid doubled name
- ensure predictable entity IDs
- ensure collections are in sentence case
- set platform to collections group and publish group logo when backing out from game list in custom collection
- handle 'quit' events separately from 'shutdown' to prevent clearing of controller count
- prevent service crash when publish to MQTT fails

### Performance improvements

- improve shutdown time when receiving Ctrl+C and prevent unhandled exception
- avoid publishing images unless they have changed
- debounce current game cover publish and disable by default
