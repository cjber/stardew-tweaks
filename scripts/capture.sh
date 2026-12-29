#!/usr/bin/env bash
# Rebuild docs/screenshots from a real game session on Xvfb.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${ST_CAPTURE_XVFB:-}" ]; then
  # Run the whole capture under its own Xvfb, and forward INT and TERM so nothing outlives this script.
  setsid xvfb-run -n $((300 + RANDOM % 600)) -a -s "-screen 0 1600x900x24" env ST_CAPTURE_XVFB=1 "$0" "$@" &
  child=$!
  # shellcheck disable=SC2329 # stop is invoked only by the traps below.
  stop() {
    trap - EXIT INT TERM
    kill -TERM -- "-$child" 2>/dev/null || true
    wait "$child" 2>/dev/null || true
  }
  trap 'stop; exit 130' INT
  trap 'stop; exit 143' TERM
  trap stop EXIT
  rc=0
  wait "$child" || rc=$?
  trap - EXIT INT TERM
  exit "$rc"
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
SHOT_NAMES=(tea-bush-growth harder-fishing catch-summary gmcm-settings gmcm-fishing ledger-fish ledger-tea)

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
  "$DATA/StardewValley" "$SHOTS"
# Use borderless mode so the game renders at the Xvfb window size instead of the 1280x720 default.
printf '<StartupPreferences><windowMode>1</windowMode></StartupPreferences>\n' \
  > "$DATA/StardewValley/startup_preferences"
cp StardewTweaks/bin/Release/net6.0/StardewTweaks.dll StardewTweaks/manifest.json "$MODS/StardewTweaks/"
cp -a StardewTweaks/i18n "$MODS/StardewTweaks/"
# A realistic exclusion list, so the config page shows the Excluded fish box filled in.
printf '{"Fishing":{"ExcludedFish":["Legend"]}}\n' > "$MODS/StardewTweaks/config.json"
cp tests/capture/StardewTweaks.Capture/bin/Release/net6.0/StardewTweaksCapture.dll \
  tests/capture/StardewTweaks.Capture/manifest.json "$MODS/StardewTweaksCapture/"
cp -a "$GMCM/." "$MODS/GenericModConfigMenu/"

rm -f "$LOG" "$FIFO"
mkfifo "$FIFO"

export HOME="$DATA"
export XDG_CONFIG_HOME="$DATA"
export ST_CAPTURE_OUT="$SHOTS"
export SDL_AUDIODRIVER=dummy
export ALSOFT_DRIVERS=null

pid=""
cleanup() {
  exec 3>&- 2>/dev/null || true
  if kill -0 "$pid" 2>/dev/null; then
    kill -TERM -- "-$pid" 2>/dev/null || true
    sleep 1
    kill -KILL -- "-$pid" 2>/dev/null || true
  fi
  rm -f "$FIFO"
}
trap cleanup EXIT
trap "exit 130" INT
trap "exit 143" TERM
setsid "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$FIFO" > "$LOG" 2>&1 &
pid=$!
exec 3>"$FIFO"


win=""
for _ in $(seq 1 240); do
  candidate=$(xdotool search --onlyvisible --name 'Stardew Valley' 2>/dev/null | head -1 || true)
  if [ -n "$candidate" ] \
    && xdotool windowmove "$candidate" 0 0 2>/dev/null \
    && xdotool windowsize "$candidate" 1600 900 2>/dev/null; then
    win="$candidate"
    break
  fi
  if grep -qE 'Failed to create graphics device|Invalid MIT-MAGIC-COOKIE|Unable to initialize SDL|XOpenDisplay' "$LOG" 2>/dev/null; then
    echo "capture: game could not open a display" >&2
    tail -20 "$LOG" >&2
    exit 1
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
xdotool mousemove 2 2 2>/dev/null || true
sleep 1

for _ in $(seq 1 900); do
  if grep -q "capture complete" "$LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done

if grep -E '^\[[0-9:]+ (ERROR|FATAL) +Tea and Tackle' "$DATA/StardewValley/ErrorLogs/SMAPI-latest.txt"; then
  echo "capture: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "capture complete" "$LOG"; then
  echo "capture: game did not finish the capture sequence" >&2
  tail -80 "$LOG" >&2
  exit 1
fi
for shot in "${SHOT_NAMES[@]}"; do
  if [ ! -f "$SHOTS/$shot.png" ]; then
    echo "capture: missing $shot.png" >&2
    exit 1
  fi
done

python3 - "$SHOTS" "${SHOT_NAMES[@]}" <<'PY'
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
for shot in "${SHOT_NAMES[@]}"; do
  cp "$SHOTS/$shot.png" docs/screenshots/
done
echo "Captured docs/screenshots"
