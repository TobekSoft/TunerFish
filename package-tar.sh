#!/usr/bin/env bash
# Builds a .tar.gz of TunerFish for any Linux distribution (x64), into artifacts/, for those the .deb
# doesn't serve (Fedora, Arch, openSUSE, ...). Inside, one folder tunerfish-<version>/:
#   app/                 the published app (Release, self-contained: no .NET needed)
#   icons/               tunerfish-<size>.png (16-512 px) and tunerfish.svg
#   tunerfish.desktop    the menu launcher (install.sh points Exec= at the install)
#   install.sh           per-user install, no sudo (finds app/ and installs it as it is)
#   uninstall.sh         undoes it
#   README.txt           what it needs (libmpv) and how to install
# libmpv comes from the distribution, so it's never bundled.
#   ./package-tar.sh           tunerfish-<Version>-linux-x64.tar.gz, <Version> from TunerFish.Desktop.csproj
#   ./package-tar.sh beta.4    tunerfish-<Version>-beta.4-linux-x64.tar.gz
set -euo pipefail

APP_ID=tunerfish     # icon name, .desktop file name
EXE=TunerFish        # AssemblyName in TunerFish.Desktop.csproj
SIZES=(16 24 32 48 64 128 256 512)
RID=linux-x64

SRC="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CSPROJ="$SRC/src/TunerFish.Desktop/TunerFish.Desktop.csproj"
VERSION="$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' "$CSPROJ" | head -1)"
[[ -n "$VERSION" ]] || { echo "No <Version> in $CSPROJ" >&2; exit 1; }
[[ -n "${1:-}" ]] && VERSION="$VERSION-$1"
NAME="$APP_ID-$VERSION"
OUT_DIR="$SRC/artifacts"
TARBALL="$OUT_DIR/$NAME-$RID.tar.gz"

STAGING="$(mktemp -d "${TMPDIR:-/tmp}/$APP_ID-tar.XXXXXX")"
trap 'rm -rf "$STAGING"' EXIT
ROOT="$STAGING/$NAME"

echo "Publishing (Release, $RID, self-contained)..."
dotnet publish "$SRC/src/TunerFish.Desktop" -c Release -r "$RID" --self-contained true \
    -o "$ROOT/app" --nologo -v quiet
# No debug symbols, and no LTTng tracing hook (it needs liblttng-ust, which few systems have).
rm -f "$ROOT/app"/*.pdb "$ROOT/app/libcoreclrtraceptprovider.so"

mkdir -p "$ROOT/icons"
for size in "${SIZES[@]}"; do
    cp "$SRC/src/TunerFish.Desktop/Assets/icon/$APP_ID-$size.png" "$ROOT/icons/"
done
cp "$SRC/branding/$APP_ID.svg" "$ROOT/icons/"
cp "$SRC/$APP_ID.desktop" "$SRC/install.sh" "$SRC/uninstall.sh" "$ROOT/"
cp "$SRC/LICENSE" "$ROOT/LICENSE.txt"
# The licences of everything bundled (the .NET runtime and the NuGet packages).
cp "$SRC/THIRD-PARTY-NOTICES.md" "$ROOT/"
cp -r "$SRC/licenses" "$ROOT/"

cat > "$ROOT/README.txt" <<EOF
TunerFish $VERSION for Linux (x64): an album-first music player for Jellyfin.
https://github.com/TobekSoft/TunerFish

It needs libmpv from your distribution:
  Debian, Ubuntu, Linux Mint, openSUSE:  libmpv2   (Debian/Ubuntu/Mint: the .deb is easier)
  Fedora:                                mpv-libs
  Arch, Manjaro:                         mpv

Install for yourself (no sudo), into ~/.local/opt/tunerfish, with a menu entry and icon:
  ./install.sh
Remove it again:
  ./uninstall.sh      (your settings and saved queue are kept)

Or run it without installing:  ./app/$EXE
EOF

# Usual modes whatever the umask: 755 for folders and programs, 644 for the rest.
find "$ROOT" -type d -exec chmod 755 {} +
find "$ROOT" -type f -exec chmod 644 {} +
chmod 755 "$ROOT/app/$EXE" "$ROOT/app/createdump" "$ROOT/app"/*.so "$ROOT/install.sh" "$ROOT/uninstall.sh"

mkdir -p "$OUT_DIR"
rm -f "$TARBALL"
tar -C "$STAGING" --owner=0 --group=0 --numeric-owner -czf "$TARBALL" "$NAME"
echo "Built $TARBALL ($(du -h "$TARBALL" | cut -f1))"
