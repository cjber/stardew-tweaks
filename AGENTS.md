# AGENTS.md

Tea and Tackle: a SMAPI mod for Stardew Valley 1.6.15 (SMAPI 4.5.2, C# .NET 6) that bundles faster tea and age-based bush growth with harder fishing, each switchable in one config.

## Commands

- Setup: install the .NET 6 and .NET 8 SDKs and Stardew Valley 1.6.15 with SMAPI. The build finds the game automatically; `GAME_PATH` overrides.
- Gate (tests, mod build, `dist/stardew-tweaks.zip`, SMAPI smoke): `scripts/gate.sh`. `SKIP_MOD_BUILD=1` runs tests only without the game; `SKIP_SMOKE=1` skips the game launch.
- Capture: `scripts/capture.sh` builds the mod and the test-only capture helper, starts a fresh single-player game (made-up farmer, staged in the mod at runtime) in a repo-local profile on Xvfb and writes `docs/screenshots`; it needs ImageMagick `import` and `xdotool`. `python3 scripts/build-icon.py` rebuilds `media/icon-400.png` from the hand-placed pixel art grid.
- Release: bump `StardewTweaks/manifest.json` (the only file that carries the version) and `CHANGELOG.md`, run the gate, commit, then create a signed `vX.Y.Z` tag on `main` and push it. `release.yml` checks the version and publishes the GitHub release with the CHANGELOG notes; attach `dist/stardew-tweaks.zip` with `gh release upload`.

## Conventions

- `Core/` holds game-independent rules and is compiled into both the mod and the tests. Keep game types out of it.
- Every README promise that does not need the game has a test.
- `StardewTweaks/ModEntry.cs` is the game-facing code: it patches `Bush.getAge`, `FishingRod.calculateTimeUntilFishingBite` and `FishingRod.pullFishFromWater` with Harmony because SMAPI has no event for those, and edits `Data/Fish` through `AssetRequested`. Tea growth is host-authoritative in multiplayer.
- `tests/capture/StardewTweaks.Capture` is test-only and never part of the release zip.
- The mod project needs a local Stardew Valley install; CI runs only the tests.
- No em or en dashes in any text.

## Standards

- `repo-standards`
- `game-mod`
- `stardew-mod`

## Waivers

- MOD-15: the game DLLs cannot be fetched in CI; `scripts/gate.sh` builds, packages and smokes locally against an installed game.
