#!/bin/sh
#
# Builds a release tarball for distribution.
#
# Usage: ./package.sh [version]
#   Version defaults to the current date (YYYY.M.D).

set -e

REPO="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="${1:-$(date +%Y.%-m.%-d)}"
NAME="batocera2mqtt-$VERSION-linux-x64"
STAGE="$REPO/bin/package/$NAME"
OUT="$REPO/bin/package/$NAME.tar.gz"

echo "==> Publishing native x86_64 binary"
rm -rf "$REPO/bin/package"
mkdir -p "$STAGE"
dotnet publish "$REPO" -c Release -r linux-x64 --self-contained -o "$STAGE" \
  -p:DebugType=none > /dev/null

# The publish output is named after the assembly; the release uses the short name.
mv "$STAGE/Batocera2Mqtt" "$STAGE/batocera2mqtt"
rm -f "$STAGE"/*.dbg

echo "==> Staging scripts"
cp "$REPO/scripts/install.sh" "$STAGE/install.sh"
cp "$REPO/scripts/install-events.sh" "$STAGE/install-events.sh"
cp "$REPO/scripts/batocera2mqtt-event" "$STAGE/batocera2mqtt-event"
cp "$REPO/scripts/batocera2mqtt.service" "$STAGE/batocera2mqtt.service"
chmod +x "$STAGE"/*.sh "$STAGE/batocera2mqtt" "$STAGE/batocera2mqtt-event" \
  "$STAGE/batocera2mqtt.service"

echo "==> Creating tarball"
tar -czf "$OUT" -C "$REPO/bin/package" "$NAME"

echo
echo "Release: $OUT"
ls -lh "$OUT" | awk '{print "Size:    " $5}'
echo
echo "Contents:"
tar -tzf "$OUT" | sed 's/^/  /'
