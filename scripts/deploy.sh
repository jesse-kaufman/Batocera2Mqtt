#!/bin/sh
#
# Builds a native x86_64 binary and deploys it to a Batocera device over SSH.
#
# Usage: ./deploy.sh <host> [user]
#   e.g. ./deploy.sh batocera.local root

set -e

HOST="$1"
USER="${2:-root}"
[ -n "$HOST" ] || { echo "Usage: $0 <host> [user]" >&2; exit 1; }

REPO="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$REPO/bin/deploy"
TARGET="/userdata/system/batocera2mqtt"
SSH="$USER@$HOST"

echo "==> Publishing native x86_64 binary"
rm -rf "$OUT"
dotnet publish "$REPO" -c Release -r linux-x64 --self-contained -o "$OUT"

echo "==> Creating $TARGET on $HOST"
ssh "$SSH" "mkdir -p $TARGET $TARGET/Data /userdata/system/services"

echo "==> Copying binary and config"
scp "$OUT/Batocera2Mqtt" "$SSH:$TARGET/batocera2mqtt"
scp "$REPO/appsettings.json" "$SSH:$TARGET/appsettings.json"
scp "$REPO/Data/game-systems.json" "$SSH:$TARGET/Data/game-systems.json"

echo "==> Installing service script"
scp "$REPO/scripts/batocera2mqtt.service" "$SSH:/userdata/system/services/batocera2mqtt"

echo "==> Installing event forwarder"
scp "$REPO/scripts/batocera2mqtt-event" "$SSH:$TARGET/batocera2mqtt-event"
scp "$REPO/scripts/install-events.sh" "$SSH:$TARGET/install-events.sh"

ssh "$SSH" "chmod +x $TARGET/batocera2mqtt $TARGET/batocera2mqtt-event \
  $TARGET/install-events.sh /userdata/system/services/batocera2mqtt"

echo "==> Linking event scripts"
ssh "$SSH" "cd $TARGET && ./install-events.sh" > /dev/null

cat <<EOF

Deployed to $HOST:$TARGET

Next steps on the device:
  batocera-services enable batocera2mqtt
  batocera-services start  batocera2mqtt

Logs: $TARGET/batocera2mqtt.log
EOF
