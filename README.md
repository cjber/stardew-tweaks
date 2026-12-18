# Stardew Tweaks

[![CI](https://github.com/cjber/stardew-tweaks/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/stardew-tweaks/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/stardew-tweaks)](https://github.com/cjber/stardew-tweaks/releases)

A Stardew Valley mod with two independent tweaks: tea saplings grow into mature bushes in 5 days instead of 20, and fishing is harder, with longer waits for bites, tougher fish and higher fishing level requirements. Turn either tweak off or adjust it in the mod settings.

![Three tea bushes in Cindersap Forest showing the planted, growing and ready-to-harvest stages](docs/screenshots/tea-bush-growth.png)

*Three tea bushes in Cindersap Forest at 4x speed: planted today, 3 days earlier and 5 days earlier from left to right, showing the planted, growing and ready-to-harvest stages.*

## Prerequisites

- Stardew Valley 1.6.15
- [SMAPI](https://smapi.io/) 4.5.2 or later

## Install

1. Download `stardew-tweaks.zip` from the [releases page](https://github.com/cjber/stardew-tweaks/releases).
2. Unzip it into `Stardew Valley/Mods`, so you have `Mods/StardewTweaks/manifest.json`.
3. Launch the game through SMAPI. The console logs which tweaks are on and their settings.

Both tweaks are on by default. You can turn either one off in `Mods/StardewTweaks/config.json` or in Generic Mod Config Menu if it is installed.

## Tea bush growth

Plant a tea sapling as usual. At the default 4x speed, a tea bush matures in 5 days instead of 20, and each growth stage appears sooner. Other bushes that grow by age, including custom bushes from other mods, age at the same faster rate.

Wild berry bushes and the green tea leaf harvest window (day 22 of a season) stay on the game calendar. Outdoor tea bushes still rest in winter. Growth is applied while the mod is loaded: your save files and content files are not edited, so removing the mod returns bushes to vanilla speed.

In co-op, the host's tea growth switch and speed apply to every connected player who has the mod. Only the host can change them. A client whose `config.json` differs is warned and uses the host's speed.

### Console commands

| Command | What it does |
| --- | --- |
| `tea_growth_status` | Prints the current speed and days to maturity, or that growth is off. |
| `tea_growth_reload` | Reloads `config.json` and applies the new tea growth and fishing settings. Host only on a co-op farm. |
| `tea_growth_set <speed>` | Sets and saves the speed, for example `tea_growth_set 10`. Host only on a co-op farm. |

## Harder fishing

Fish take 1.5 times longer to bite. Bait, tackle and your fishing level still help as usual, and fish ponds are unchanged.

Every fish's minigame difficulty rises by 15 percent. Fish with a vanilla difficulty of 70 or more get a further 25 percent, up to 150: Catfish goes from 75 to 108 and Octopus from 95 to 137.

Harder fish also need a higher fishing level before they can bite, one level per 8 points of vanilla difficulty above 40. Catfish needs fishing level 4, and Octopus and Lava Eel need level 6. The mod never makes a fish easier, never lowers a vanilla level requirement and never goes above level 10.

After a catch, a short message shows the fish's scaled difficulty and required fishing level. You can turn the message off in the settings.

![The fishing minigame with an Octopus at the Beach](docs/screenshots/harder-fishing.png)

*An Octopus on the line at the Beach in summer. Its minigame difficulty is 137 instead of 95.*

![The catch summary after landing an Octopus, showing difficulty 137 and fishing level 6](docs/screenshots/catch-summary.png)

*The catch summary after landing the Octopus: difficulty 137, needs fishing level 6.*

Fish added by other mods are scaled too. Add fish names or Data/Fish IDs to `ExcludedFish` to keep a fish's vanilla difficulty and level requirement. Bite waits are not set per fish. Crab pots are unchanged.

## Configuration

Use Generic Mod Config Menu in game, or edit `Mods/StardewTweaks/config.json` with the game closed. Settings are stored in one file with a `TeaGrowth` section and a `Fishing` section, and each section has an `Enabled` switch. Changes saved in the config menu apply without closing the game. The mod also reads `config.json` when a save loads.

![The top of the Stardew Tweaks settings page in Generic Mod Config Menu, showing tea bush growth and the start of the fishing settings](docs/screenshots/gmcm-settings.png)

*The top of the Stardew Tweaks settings page in Generic Mod Config Menu: tea bush growth, bite time and difficulty.*

### TeaGrowth

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns faster bush growth on or off. Off uses vanilla growth. |
| `GrowthSpeed` | `4.0` | How many times faster bushes age. `1` is vanilla (20 days), `4` is 5 days, `10` is 2 days, `20` is 1 day. Values below `1` or invalid values use `1`; values above `100` are capped at `100`. |

### Fishing

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns harder fishing on or off. Off uses vanilla fishing. |
| `BiteTimeMultiplier` | `1.5` | Multiplier on the wait for a bite. `1` is vanilla. |
| `DifficultyMultiplier` | `1.15` | Multiplier on every fish's difficulty. |
| `RareFishMinDifficulty` | `70` | Vanilla difficulty from which a fish counts as rare. |
| `RareDifficultyMultiplier` | `1.25` | Extra multiplier for rare fish. |
| `MaxDifficulty` | `150` | Cap on scaled difficulty. |
| `RaiseSkillRequirements` | `true` | Whether harder fish need a higher fishing level. |
| `SkillFreeDifficulty` | `40` | Fish at or below this keep their vanilla level requirement. |
| `DifficultyPerSkillLevel` | `8` | Points of vanilla difficulty per extra required level. `0` turns the level increase off. |
| `ExcludedFish` | empty | Fish names or Data/Fish IDs that keep their vanilla difficulty and level requirement, such as `["Catfish", "Legend"]`. The settings menu takes the same list as one comma-separated line. |
| `ShowCatchSummary` | `true` | Whether to show the caught fish's difficulty and required fishing level. |

![The lower fishing settings in Generic Mod Config Menu, showing fishing level, excluded fish and catch summary](docs/screenshots/gmcm-fishing.png)

*The lower fishing settings in Generic Mod Config Menu, with the fishing level options, excluded fish list and catch summary switch.*

## Compatibility

Needs Stardew Valley 1.6.15 and SMAPI 4.5.2 or later. Generic Mod Config Menu is optional.

In multiplayer, every player needs the mod. Tea bush growth uses the host's switch and speed, while each player's fishing settings apply to their own fishing.

The mod changes bush age and fish data at runtime and never edits your save. Removing it restores vanilla tea growth and fishing, and existing saves load normally.

## Development

Needs the .NET 6 SDK for the mod, the .NET 8 SDK for the tests, and a local Stardew Valley install to build and smoke test the mod. The build finds the game automatically or uses `GAME_PATH`.

```sh
scripts/gate.sh                  # tests, mod build, dist/stardew-tweaks.zip, SMAPI smoke
SKIP_MOD_BUILD=1 scripts/gate.sh # tests only
SKIP_SMOKE=1 scripts/gate.sh     # tests, build and package without a game launch
scripts/capture.sh               # rebuild docs/screenshots on Xvfb
python3 scripts/build-icon.py    # rebuild media/icon-400.png
```

The game-independent rules live in `Core/` and are covered by the xunit tests in `tests/`. Player-facing text lives in `StardewTweaks/i18n/default.json`.

The mod scales bush age with a Harmony postfix on `Bush.getAge()`, since SMAPI has no event for it; saved `datePlanted` values are never modified. It edits `Data/Fish` through SMAPI's `AssetRequested` event at late priority, changes bite timing with a Harmony postfix on `FishingRod.calculateTimeUntilFishingBite` because SMAPI has no bite timing event, and shows the catch summary from a postfix on `FishingRod.pullFishFromWater`.

The smoke script and `tests/capture/StardewTweaks.Capture` are test-only and are never part of the release zip. They start a fresh single-player game with a made-up farmer in a repo-local profile and stage the world at runtime. The capture script copies Generic Mod Config Menu from the game install or builds it from a pinned commit for the settings screenshots. GitHub Actions runs the unit tests and workflows checks because the game's files cannot be fetched there; the local gate builds, packages and smokes the mod.

## Contributing

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md).

## Licence

[MIT](LICENSE)
