#!/bin/sh
#
# Installs batocera2mqtt on a Batocera device.
#
# Run from the extracted release directory:
#   ./install.sh
#
# Safe to re-run to upgrade: the binary, appsettings.json and scripts are
# replaced, while appsettings.local.json is left alone.

set -e

TARGET="/userdata/system/batocera2mqtt"
SERVICES="/userdata/system/services"
SRC="$(cd "$(dirname "$0")" && pwd)"
LOCAL_CONFIG="$TARGET/appsettings.local.json"

echo "==> Installing to $TARGET"
mkdir -p "$TARGET/Data" "$TARGET/scripts" "$SERVICES"

cp "$SRC/batocera2mqtt" "$TARGET/batocera2mqtt"
cp "$SRC/appsettings.json" "$TARGET/appsettings.json"
cp "$SRC/install.sh" "$TARGET/install.sh"
cp "$SRC/Data/game-systems.json" "$TARGET/Data/game-systems.json"
cp "$SRC/scripts/install-events.sh" "$TARGET/scripts/install-events.sh"
cp "$SRC/scripts/batocera2mqtt-event" "$TARGET/scripts/batocera2mqtt-event"
cp "$SRC/scripts/batocera2mqtt.service" "$SERVICES/batocera2mqtt"

chmod +x "$TARGET/batocera2mqtt" "$TARGET/install.sh" \
  "$TARGET/scripts/install-events.sh" "$TARGET/scripts/batocera2mqtt-event" \
  "$SERVICES/batocera2mqtt"

echo "==> Linking event scripts"
"$TARGET/scripts/install-events.sh" > /dev/null

if [ -f "$LOCAL_CONFIG" ]; then
  echo "==> Keeping existing $LOCAL_CONFIG"
  CONFIGURED=1
else
  echo "==> Creating $LOCAL_CONFIG"

  # Identify this device by hostname so several Batocera boxes can share a
  # broker. DeviceId is user-visible in Home Assistant entity ids, so it stays
  # readable; ClientId is not, so it also gets a random suffix guaranteeing no
  # two installs ever claim the same MQTT session.
  HOSTNAME_SLUG=$(hostname | tr '[:upper:]' '[:lower:]' | tr -c 'a-z0-9' '_' \
    | sed 's/__*/_/g; s/^_//; s/_$//')
  [ -n "$HOSTNAME_SLUG" ] || HOSTNAME_SLUG="batocera"

  SUFFIX=$(head -c 4 /dev/urandom | od -An -tx1 | tr -d ' \n')
  [ -n "$SUFFIX" ] || SUFFIX=$$

  cat > "$LOCAL_CONFIG" <<EOF
{
  "Mqtt": {
    "Host": "",
    "Port": 1883,
    "Username": "batocera",
    "Password": "",
    "ClientId": "batocera2mqtt-$HOSTNAME_SLUG-$SUFFIX"
  },
  "Discovery": {
    "DeviceId": "$HOSTNAME_SLUG-$SUFFIX",
    "DeviceName": "Batocera"
  }
}
EOF
  CONFIGURED=0
fi

echo
echo "Installed."
echo

if [ "$CONFIGURED" -eq 0 ]; then
  cat <<EOF
Before starting, set your MQTT broker details in:
  $LOCAL_CONFIG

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
