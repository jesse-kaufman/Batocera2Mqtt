#!/bin/sh
#
# Builds a release package on this machine and installs it on a Batocera device
# over SSH, using the package's own install.sh so deploys match manual installs.
#
# If the service is running on the device, it's stopped before installing (a
# running binary can't be overwritten) and started again afterwards. A fresh
# install isn't started, as it needs MQTT settings first; install.sh says how.
#
# Usage: ./deploy.sh <host> [user]
#   e.g. ./deploy.sh batocera.local root

set -e

HOST="$1"
USER="${2:-root}"
[ -n "$HOST" ] || { echo "Usage: $0 <host> [user]" >&2; exit 1; }

REPO="$(cd "$(dirname "$0")/.." && pwd)"
SSH="$USER@$HOST"

"$REPO/scripts/package.sh"

# package.sh clears package/ first, so the tarball it just built is the only one.
TARBALL="$(ls "$REPO"/package/*.tar.gz)"
REMOTE_TARBALL="/tmp/$(basename "$TARBALL")"

echo
echo "==> Copying $(basename "$TARBALL") to $HOST"
scp "$TARBALL" "$SSH:$REMOTE_TARBALL"

echo "==> Installing on $HOST"
ssh "$SSH" sh -s -- "$REMOTE_TARBALL" <<'EOF'
set -e

TARBALL="$1"
SERVICE="/userdata/system/services/batocera2mqtt"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK" "$TARBALL"' EXIT

tar -xzf "$TARBALL" -C "$WORK"

# The service script's status exits non-zero when stopped; no script means not installed.
WAS_RUNNING=0
if [ -x "$SERVICE" ] && "$SERVICE" status > /dev/null 2>&1; then
  WAS_RUNNING=1
  echo "==> Stopping batocera2mqtt"
  batocera-services stop batocera2mqtt
fi

"$WORK"/*/install.sh

if [ "$WAS_RUNNING" -eq 1 ]; then
  echo "==> Starting batocera2mqtt"
  batocera-services start batocera2mqtt
fi
EOF

# Confirms the device is running exactly the binary that was just built.
LOCAL_SUM="$(tar -xzOf "$TARBALL" --wildcards '*/batocera2mqtt' | md5sum | cut -d' ' -f1)"
REMOTE_SUM="$(ssh "$SSH" md5sum /userdata/system/batocera2mqtt/batocera2mqtt | cut -d' ' -f1)"

echo
if [ "$LOCAL_SUM" = "$REMOTE_SUM" ]; then
  echo "Deployed to $HOST (binary $LOCAL_SUM)"
else
  echo "Binary on $HOST ($REMOTE_SUM) doesn't match the build ($LOCAL_SUM)" >&2
  exit 1
fi
