#!/bin/sh
#
# Installs batocera2mqtt on a Batocera device.
#
# Run from the extracted release directory:
#   ./install.sh
#
# Safe to re-run to upgrade: the binary, appsettings.example.json and scripts are
# replaced, while appsettings.json is left alone.

set -e

TARGET="/userdata/system/batocera2mqtt"
SERVICES="/userdata/system/services"
SRC="$(cd "$(dirname "$0")" && pwd)"
CONFIG="$TARGET/appsettings.json"
LEGACY_CONFIG="$TARGET/appsettings.local.json"

echo "==> Installing to $TARGET"
mkdir -p "$TARGET/scripts" "$SERVICES"

cp "$SRC/batocera2mqtt" "$TARGET/batocera2mqtt"
cp "$SRC/appsettings.example.json" "$TARGET/appsettings.example.json"
cp "$SRC/install.sh" "$TARGET/install.sh"
rm -f "$TARGET/game-systems.json" # no longer used
cp "$SRC/scripts/install-events.sh" "$TARGET/scripts/install-events.sh"
cp "$SRC/scripts/batocera2mqtt-event" "$TARGET/scripts/batocera2mqtt-event"
cp "$SRC/scripts/batocera2mqtt.service" "$SERVICES/batocera2mqtt"

chmod +x "$TARGET/batocera2mqtt" "$TARGET/install.sh" \
  "$TARGET/scripts/install-events.sh" "$TARGET/scripts/batocera2mqtt-event" \
  "$SERVICES/batocera2mqtt"

echo "==> Linking event scripts"
"$TARGET/scripts/install-events.sh" > /dev/null

# Before 2026.11.26 user settings lived in appsettings.local.json, layered over
# a release-owned appsettings.json. Defaults now live in the binary, so the
# user's file is all that is needed.
if [ -f "$LEGACY_CONFIG" ]; then
  echo "==> Moving $LEGACY_CONFIG to $CONFIG"
  mv "$LEGACY_CONFIG" "$CONFIG"
fi

if [ -f "$CONFIG" ]; then
  echo "==> Keeping existing $CONFIG"
  CONFIGURED=1
else
  echo "==> Creating $CONFIG"

  # Identify this device by hostname so several Batocera boxes can share a
  # broker. DeviceId is user-visible in Home Assistant entity ids, so it stays
  # readable; ClientId is not, so it also gets a random suffix guaranteeing no
  # two installs ever claim the same MQTT session.
  HOSTNAME_SLUG=$(hostname | tr '[:upper:]' '[:lower:]' | tr -c 'a-z0-9' '_' \
    | sed 's/__*/_/g; s/^_//; s/_$//')
  [ -n "$HOSTNAME_SLUG" ] || HOSTNAME_SLUG="batocera"

  SUFFIX=$(head -c 4 /dev/urandom | od -An -tx1 | tr -d ' \n')
  [ -n "$SUFFIX" ] || SUFFIX=$$

  # The example has one key per line, so each sed only touches its own key.
  sed -e '/^\/\//d' \
    -e "/\"ClientId\"/s/\"\"/\"batocera2mqtt-$HOSTNAME_SLUG-$SUFFIX\"/" \
    -e "/\"DeviceId\"/s/\"\"/\"$HOSTNAME_SLUG-$SUFFIX\"/" \
    -e "/\"Username\"/s/\"\"/\"batocera\"/" \
    "$SRC/appsettings.example.json" > "$CONFIG"
  CONFIGURED=0
fi

echo
echo "Installed."
echo

if [ "$CONFIGURED" -eq 0 ]; then
  cat <<EOF
Before starting, set your MQTT broker details in:
  $CONFIG

Then enable and start the service:
  batocera-services enable batocera2mqtt
  batocera-services start  batocera2mqtt
EOF
else
  cat <<EOF
Restart the service to pick up the new version:
  batocera-services restart batocera2mqtt
EOF
fi

echo
echo "Logs: $TARGET/batocera2mqtt.log"
