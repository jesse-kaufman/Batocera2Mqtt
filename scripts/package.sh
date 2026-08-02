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

rm -f "$STAGE"/*.dbg

# Scripts are placed by the publish step; MSBuild does not preserve the
# executable bit, so restore it here.
echo "==> Setting permissions"
chmod +x "$STAGE/batocera2mqtt" "$STAGE/install.sh" \
  "$STAGE/scripts/install-events.sh" "$STAGE/scripts/batocera2mqtt-event" \
  "$STAGE/scripts/batocera2mqtt.service"

echo "==> Creating tarball"
tar -czf "$OUT" -C "$REPO/bin/package" "$NAME"

echo
echo "Release: $OUT"
ls -lh "$OUT" | awk '{print "Size:    " $5}'
echo
echo "Contents:"
tar -tzf "$OUT" | sed 's/^/  /'
