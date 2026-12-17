#!/usr/bin/env bash
# Package the built mod as dist/stardew-tweaks.zip.
set -euo pipefail
cd "$(dirname "$0")/.."

out=StardewTweaks/bin/Release/net6.0
stage=dist/stage/StardewTweaks
rm -rf dist/stage
mkdir -p "$stage"
cp "$out/StardewTweaks.dll" StardewTweaks/manifest.json "$stage/"
cp -a StardewTweaks/i18n "$stage/"
rm -f dist/stardew-tweaks.zip
(cd dist/stage && zip -qr ../stardew-tweaks.zip StardewTweaks)
rm -rf dist/stage
echo "Packaged dist/stardew-tweaks.zip"
