#!/usr/bin/env bash
# Launch SMAPI under Xvfb with the built mod and the fixture save, and verify the mod's changes in game.
set -euo pipefail
cd "$(dirname "$0")/.."

GAME_PATH="${GAME_PATH:-$HOME/.local/share/Steam/steamapps/common/Stardew Valley}"
if [ ! -x "$GAME_PATH/StardewModdingAPI" ]; then
  echo "Stardew Valley with SMAPI not found at '$GAME_PATH' (set GAME_PATH)." >&2
  exit 1
fi

if [ -x "$HOME/.dotnet/dotnet" ] && ! command -v dotnet >/dev/null 2>&1; then
  export PATH="$HOME/.dotnet:$PATH"
fi
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"
DOTNET="$(command -v dotnet)"

"$DOTNET" build StardewTweaks -c Release --nologo -v q -p:GamePath="$GAME_PATH"
"$DOTNET" build tests/capture/StardewTweaks.Capture -c Release --nologo -v q -p:GamePath="$GAME_PATH"

mods="$PWD/.testmods"
data="$PWD/.sdv-data"
log="$PWD/.cache/smoke.log"
slot="CaptureFarm_424242"
fifo="$PWD/.cache/smoke-stdin"

rm -rf "$mods" "$data"
rm -f "$fifo" "$log"
mkdir -p "$mods/StardewTweaks" "$mods/StardewTweaksCapture" "$data/StardewValley/Saves" "$PWD/.cache"
cp StardewTweaks/bin/Release/net6.0/StardewTweaks.dll StardewTweaks/manifest.json "$mods/StardewTweaks/"
cp -a StardewTweaks/i18n "$mods/StardewTweaks/"
cp tests/capture/StardewTweaks.Capture/bin/Release/net6.0/StardewTweaksCapture.dll \
  tests/capture/StardewTweaks.Capture/manifest.json "$mods/StardewTweaksCapture/"
cp -a "tests/fixtures/save/$slot" "$data/StardewValley/Saves/"

mkfifo "$fifo"
setsid xvfb-run -a -s "-screen 0 1600x900x24" env \
  XDG_CONFIG_HOME="$data" \
  ST_CAPTURE_SAVE="$slot" \
  ST_SMOKE=1 \
  SDL_AUDIODRIVER=dummy \
  ALSOFT_DRIVERS=null \
  "$GAME_PATH/StardewModdingAPI" --mods-path "$mods" < "$fifo" > "$log" 2>&1 &
pid=$!
exec 3>"$fifo"
cleanup() {
  exec 3>&- 2>/dev/null || true
  if kill -0 "$pid" 2>/dev/null; then
    kill -TERM -- "-$pid" 2>/dev/null || true
    sleep 1
    kill -KILL -- "-$pid" 2>/dev/null || true
  fi
  rm -f "$fifo"
}
trap cleanup EXIT INT TERM

for _ in $(seq 1 180); do
  if grep -q "smoke passed" "$log" 2>/dev/null; then break; fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done

if grep -E '\[Stardew Tweaks\] (ERROR|FATAL)|\[Stardew Tweaks Capture\].*(failed|Exception|ERROR)' "$log"; then
  echo "smoke: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "smoke passed" "$log"; then
  echo "smoke: did not finish" >&2
  tail -80 "$log" >&2
  exit 1
fi
grep -E "smoke (tea bush|catfish|passed)" "$log"
echo "SMAPI smoke passed"
