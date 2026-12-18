# Stardew Tweaks

Speed up tea bush growth and make fishing harder in Stardew Valley. Both tweaks are on by default and each one can be switched off or adjusted.

For Stardew Valley 1.6.15 on SMAPI 4.5.2 or later.

![Three tea bushes in Cindersap Forest showing the planted, growing and ready-to-harvest stages](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/tea-bush-growth.png)

*Three tea bushes in Cindersap Forest at 4x speed: planted today, 3 days earlier and 5 days earlier from left to right.*

## Tea bush growth

Tea bushes mature in 5 days instead of 20 at the default 4x speed, and each growth stage appears sooner. Every bush that grows by age, including custom bushes from other mods, ages at the same faster rate. Wild berry bushes and the green tea leaf harvest window (day 22 of a season) stay on the game calendar, and outdoor tea bushes still rest in winter.

Change the speed in game with Generic Mod Config Menu when it is installed, or with the console commands. Growth is applied while the mod is loaded. Your save files and content files are not edited, so removing the mod returns bushes to vanilla speed.

In co-op, the host's tea growth switch and speed apply to every connected player who has the mod, and only the host can change them.

## Harder fishing

- Fish take 1.5 times longer to bite. Bait, tackle and your fishing level still help as usual. Fish ponds are unchanged.
- Every fish's minigame difficulty rises by 15 percent. Rare fish with a vanilla difficulty of 70 or more get a further 25 percent, up to 150, so Catfish goes from 75 to 108 and Octopus from 95 to 137.
- Harder fish need a higher fishing level before they can bite, one level per 8 points of vanilla difficulty above 40. Catfish needs fishing level 4, and Octopus and Lava Eel need level 6. The mod never makes a fish easier, never lowers a vanilla requirement and never goes above level 10.
- After a catch, a short message shows the fish's difficulty and required fishing level. You can turn it off.
- Fish added by other mods are scaled too. Add fish names or Data/Fish IDs to `ExcludedFish` to keep a fish's vanilla difficulty and level requirement. Bite waits are not set per fish. Crab pots are unchanged.

![The fishing minigame with an Octopus at the Beach](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/harder-fishing.png)

*An Octopus on the line at the Beach in summer. Its minigame difficulty is 137 instead of 95.*

![The catch summary after landing an Octopus, showing difficulty 137 and fishing level 6](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/catch-summary.png)

*The catch summary after landing the Octopus: difficulty 137, needs fishing level 6.*

## Install

1. Install SMAPI 4.5.2 or later.
2. Unzip the download into your `Stardew Valley/Mods` folder, so you have `Mods/StardewTweaks/manifest.json`.
3. Launch the game through SMAPI.

Every player needs the mod in multiplayer. Fishing settings are stored per player.

## Configuration

Use Generic Mod Config Menu in game, or edit `Mods/StardewTweaks/config.json` with the game closed. Settings are grouped into a `TeaGrowth` section and a `Fishing` section, and each section has an `Enabled` switch.

![The top of the Stardew Tweaks settings page in Generic Mod Config Menu, showing tea bush growth and the start of the fishing settings](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/gmcm-settings.png)

*The top of the Stardew Tweaks settings page in Generic Mod Config Menu: tea bush growth, bite time and difficulty.*

### TeaGrowth

- `Enabled` (`true`): turns faster bush growth on or off.
- `GrowthSpeed` (`4.0`): how many times faster bushes age. `1` is vanilla (20 days), `4` is 5 days, `10` is 2 days and `20` is 1 day. Values below `1` or invalid values use `1`; values above `100` are capped at `100`.

### Fishing

- `Enabled` (`true`): turns harder fishing on or off.
- `BiteTimeMultiplier` (`1.5`): multiplier on the wait for a bite. `1` is vanilla.
- `DifficultyMultiplier` (`1.15`): multiplier on every fish's difficulty.
- `RareFishMinDifficulty` (`70`): vanilla difficulty from which a fish counts as rare.
- `RareDifficultyMultiplier` (`1.25`): extra multiplier for rare fish.
- `MaxDifficulty` (`150`): cap on scaled difficulty.
- `RaiseSkillRequirements` (`true`): whether harder fish need a higher fishing level.
- `SkillFreeDifficulty` (`40`): fish at or below this keep their vanilla level requirement.
- `DifficultyPerSkillLevel` (`8`): points of vanilla difficulty per extra required level. `0` turns the level increase off.
- `ExcludedFish` (empty): fish names or Data/Fish IDs that keep their vanilla difficulty and level requirement, such as `["Catfish", "Legend"]`. The settings menu takes the same list as one comma-separated line.
- `ShowCatchSummary` (`true`): whether to show the catch summary message.

![The lower fishing settings in Generic Mod Config Menu, showing fishing level, excluded fish and catch summary](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/gmcm-fishing.png)

*The lower fishing settings in Generic Mod Config Menu, with the fishing level options, excluded fish list and catch summary switch.*

## Commands

- `tea_growth_status`: shows the current tea growth speed and days to maturity.
- `tea_growth_reload`: reloads `config.json` and applies the tea growth and fishing settings. Host only on a co-op farm.
- `tea_growth_set <speed>`: sets and saves the speed, for example `tea_growth_set 10`. Host only on a co-op farm.

Source and issues: https://github.com/cjber/stardew-tweaks
