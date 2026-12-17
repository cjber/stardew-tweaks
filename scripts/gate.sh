#!/usr/bin/env bash
# Run the tests, build the mod (needs a local Stardew Valley install), package dist/ and run the SMAPI smoke.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -x "$HOME/.dotnet/dotnet" ] && ! command -v dotnet >/dev/null 2>&1; then
  export PATH="$HOME/.dotnet:$PATH"
fi
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"

dotnet test tests/StardewTweaks.Tests --nologo -v quiet

if [ "${SKIP_MOD_BUILD:-0}" = "1" ]; then
  echo "Skipping mod build (SKIP_MOD_BUILD=1)"
  exit 0
fi

dotnet build StardewTweaks -c Release --nologo -v quiet
scripts/package.sh

if [ "${SKIP_SMOKE:-0}" = "1" ]; then
  echo "Skipping SMAPI smoke (SKIP_SMOKE=1)"
else
  scripts/smoke.sh
fi
