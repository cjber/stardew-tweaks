#!/usr/bin/env bash
# Rebuild docs/screenshots from a real game session on Xvfb.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${ST_CAPTURE_XVFB:-}" ]; then
  exec xvfb-run -a -s "-screen 0 1600x900x24" env ST_CAPTURE_XVFB=1 "$0" "$@"
fi

GAME_PATH="${GAME_PATH:-$HOME/.local/share/Steam/steamapps/common/Stardew Valley}"
if [ -x "$HOME/.dotnet/dotnet" ] && ! command -v dotnet >/dev/null 2>&1; then
  export PATH="$HOME/.dotnet:$PATH"
fi
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"
DOTNET="$(command -v dotnet)"

if [ ! -x "$GAME_PATH/StardewModdingAPI" ]; then
  echo "Stardew Valley with SMAPI not found at '$GAME_PATH' (set GAME_PATH)." >&2
  exit 1
fi

CACHE="$PWD/.cache"
MODS="$CACHE/mods"
DATA="$CACHE/sdv-data"
GMCM="$CACHE/gmcm/GenericModConfigMenu"
SHOTS="$CACHE/capture-shots"
LOG="$CACHE/capture.log"
FIFO="$CACHE/capture-stdin"
SAVE_SLOT="CaptureFarm_424242"
SHOT_NAMES="tea-bush-growth harder-fishing gmcm-settings gmcm-fishing"

mkdir -p "$CACHE"

"$DOTNET" build StardewTweaks -c Release --nologo -v q -p:GamePath="$GAME_PATH"
"$DOTNET" build tests/capture/StardewTweaks.Capture -c Release --nologo -v q -p:GamePath="$GAME_PATH"

if [ -d "$GAME_PATH/Mods/GenericModConfigMenu" ] && [ -f "$GAME_PATH/Mods/GenericModConfigMenu/GenericModConfigMenu.dll" ]; then
  rm -rf "$GMCM"
  mkdir -p "$GMCM"
  cp -a "$GAME_PATH/Mods/GenericModConfigMenu/." "$GMCM/"
elif [ ! -f "$GMCM/GenericModConfigMenu.dll" ]; then
  GMCM_COMMIT="c1f7c3f8d8ce6e4d79425ab97ac011008883553d"
  GMCM_SRC="$CACHE/gmcm-src"
  rm -rf "$GMCM_SRC" "$GMCM"
  mkdir -p "$GMCM_SRC" "$GMCM"
  git -C "$GMCM_SRC" init -q
  git -C "$GMCM_SRC" remote add origin https://github.com/spacechase0/StardewValleyMods.git
  git -C "$GMCM_SRC" fetch -q --depth 1 origin "$GMCM_COMMIT"
  git -C "$GMCM_SRC" checkout -q FETCH_HEAD
  (cd "$GMCM_SRC/shared" && ln -sfn APIs SpaceShared.Mods/apis && ln -sfn UI SpaceShared.Mods/ui && ln -sfn ContentAssets SpaceShared.SourceGen/contentassets && ln -sfn Content SpaceShared.SourceGen/content)
  "$DOTNET" build "$GMCM_SRC/framework/GenericModConfigMenu/GenericModConfigMenu.csproj" -c Release --nologo -v q -clp:ErrorsOnly \
    -p:GamePath="$GAME_PATH" -p:SolutionDir="$GMCM_SRC/"
  cp "$GMCM_SRC/framework/GenericModConfigMenu/manifest.json" \
    "$GMCM_SRC/framework/GenericModConfigMenu/bin/Release/GenericModConfigMenu.dll" \
    "$GMCM/"
  cp -a "$GMCM_SRC/framework/GenericModConfigMenu/i18n" "$GMCM_SRC/framework/GenericModConfigMenu/assets" "$GMCM/"
fi

rm -rf "$MODS" "$DATA" "$SHOTS"
mkdir -p "$MODS/StardewTweaks" "$MODS/StardewTweaksCapture" "$MODS/GenericModConfigMenu" \
  "$DATA/StardewValley/Saves" "$SHOTS"
cp StardewTweaks/bin/Release/net6.0/StardewTweaks.dll StardewTweaks/manifest.json "$MODS/StardewTweaks/"
cp -a StardewTweaks/i18n "$MODS/StardewTweaks/"
cp tests/capture/StardewTweaks.Capture/bin/Release/net6.0/StardewTweaksCapture.dll \
  tests/capture/StardewTweaks.Capture/manifest.json "$MODS/StardewTweaksCapture/"
cp -a "$GMCM/." "$MODS/GenericModConfigMenu/"
cp -a "tests/fixtures/save/$SAVE_SLOT" "$DATA/StardewValley/Saves/"

# Stage the fixture in spring on day 22 in the repo-local copy only, so tea bushes show their spring growth stages.
python3 - "$DATA/StardewValley/Saves/$SAVE_SLOT" <<'PY'
import sys
from pathlib import Path

directory = Path(sys.argv[1])
for name in ("CaptureFarm_424242", "SaveGameInfo"):
    path = directory / name
    text = path.read_text(encoding="utf-8-sig")
    text = text.replace("<currentSeason>winter</currentSeason>", "<currentSeason>spring</currentSeason>")
    text = text.replace("<dayOfMonth>10</dayOfMonth>", "<dayOfMonth>22</dayOfMonth>")
    path.write_text(text, encoding="utf-8-sig")
PY

rm -f "$LOG" "$FIFO"
mkfifo "$FIFO"

export XDG_CONFIG_HOME="$DATA"
export ST_CAPTURE_SAVE="$SAVE_SLOT"
export ST_CAPTURE_OUT="$SHOTS"
export SDL_AUDIODRIVER=dummy
export ALSOFT_DRIVERS=null

setsid "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$FIFO" > "$LOG" 2>&1 &
pid=$!
exec 3>"$FIFO"
cleanup() {
  exec 3>&- 2>/dev/null || true
  if kill -0 "$pid" 2>/dev/null; then
    kill -TERM -- "-$pid" 2>/dev/null || true
    sleep 1
    kill -KILL -- "-$pid" 2>/dev/null || true
  fi
  rm -f "$FIFO"
}
trap cleanup EXIT INT TERM

win=""
for _ in $(seq 1 60); do
  candidate=$(xdotool search --onlyvisible --name 'Stardew Valley' 2>/dev/null | head -1 || true)
  if [ -n "$candidate" ] \
    && xdotool windowmove "$candidate" 0 0 2>/dev/null \
    && xdotool windowsize "$candidate" 1600 900 2>/dev/null; then
    win="$candidate"
    break
  fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done
if [ -z "$win" ]; then
  echo "capture: game window did not appear" >&2
  tail -40 "$LOG" >&2
  exit 1
fi
xdotool windowfocus "$win" 2>/dev/null || true
sleep 2
xdotool mousemove 1580 890 2>/dev/null || true
sleep 1

for _ in $(seq 1 240); do
  if grep -q "capture complete" "$LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done

if grep -E '\[Stardew Tweaks\] (ERROR|FATAL)|\[Stardew Tweaks Capture\].*(failed|Exception|ERROR)' "$LOG"; then
  echo "capture: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "capture complete" "$LOG"; then
  echo "capture: game did not finish the capture sequence" >&2
  tail -80 "$LOG" >&2
  exit 1
fi
for shot in $SHOT_NAMES; do
  if [ ! -f "$SHOTS/$shot.png" ]; then
    echo "capture: missing $shot.png" >&2
    exit 1
  fi
done

python3 - "$SHOTS" $SHOT_NAMES <<'PY'
import sys
from pathlib import Path
from PIL import Image, ImageStat

shots = Path(sys.argv[1])
for name in sys.argv[2:]:
    path = shots / (name + ".png")
    image = Image.open(path).convert("RGB")
    if image.size != (1600, 900):
        raise SystemExit(f"{path}: unexpected size {image.size}")
    brightness = sum(ImageStat.Stat(image).mean) / 3
    stddev = ImageStat.Stat(image.convert("L")).stddev[0]
    if brightness < 45 or stddev < 8:
        raise SystemExit(f"{path}: too dark or blank (mean {brightness:.1f}, std {stddev:.1f})")
    print(f"{name}.png: 1600x900 mean brightness {brightness:.1f} std {stddev:.1f}")
PY

mkdir -p docs/screenshots
for shot in $SHOT_NAMES; do
  cp "$SHOTS/$shot.png" docs/screenshots/
done
echo "Captured docs/screenshots"
