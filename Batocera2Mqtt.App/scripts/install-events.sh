#!/bin/sh
#
# Symlinks the event forwarder into each EmulationStation event directory.
#
# Usage: ./install-events.sh [scripts-dir]
#   scripts-dir defaults to /userdata/system/configs/emulationstation/scripts

set -e

SCRIPTS_DIR="${1:-/userdata/system/configs/emulationstation/scripts}"
SOURCE="$(cd "$(dirname "$0")" && pwd)/batocera2mqtt-event"

EVENTS="
game-start
game-end
game-selected
system-selected
settings-changed
config-changed
controls-changed
screensaver-start
screensaver-stop
controller-connected
controller-disconnected
quit
reboot
resume
shutdown
sleep
suspend
wake
achievements
"

[ -f "$SOURCE" ] || { echo "Not found: $SOURCE" >&2; exit 1; }
chmod +x "$SOURCE"

for event in $EVENTS; do
  dir="$SCRIPTS_DIR/$event"
  mkdir -p "$dir"
  ln -sf "$SOURCE" "$dir/batocera2mqtt-event"
  echo "linked $dir/batocera2mqtt-event"
done

echo
echo "Installed ${SOURCE} into $(echo "$EVENTS" | grep -c .) event directories."
