[![Source on GitHub](https://img.shields.io/badge/source-GitHub-181717?logo=github)](https://github.com/cjber/stardew-tweaks) [![Discord](https://img.shields.io/badge/help-Discord-5865F2?logo=discord&logoColor=white)](https://discord.gg/FpHugGxRJY)

Faster tea bush growth and harder fishing for Stardew Valley, with a ledger that lists every fish's new difficulty and every tea bush on your farm. Each tweak has its own switch. For Stardew Valley 1.6.15 on SMAPI 4.5.2 or later.

![Two rows of tea bushes along a cobbled path at golden hour, from a freshly planted sapling to bushes in leaf, with a potted tea bush at the end of the path](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/tea-bush-growth.png)

*A tea garden at 4x speed, planted over the last five days: the bushes grow larger from the top left to the bottom right.*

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

## Ledger

Press `L` to open the ledger, or run `tweaks_ledger` in the SMAPI console. The Fish page lists every fish with its vanilla and scaled difficulty and the fishing level it needs, in red when your level is too low, and whether you have caught it. The Tea bushes page lists every tea bush in every location, including garden pots, with its location, tile and status: days until fully grown, days until the leaves come in on day 22, leaves growing back tomorrow, no leaves left this season, ready to pick or resting until spring. Change the key with `LedgerKey` in `config.json` or in Generic Mod Config Menu; an empty value turns the shortcut off.

![The ledger Fish page listing scaled difficulty and required level](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/ledger-fish.png)

*The Fish page: scaled difficulty, required level and what you have caught.*

![The ledger Tea bushes page listing each bush and its status](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/ledger-tea.png)

*The Tea bushes page: where each bush is and when it is ready.*

## Install

1. Install SMAPI 4.5.2 or later.
2. Unzip the download into your `Stardew Valley/Mods` folder, so you have `Mods/StardewTweaks/manifest.json`.
3. Launch the game through SMAPI.

Every player needs the mod in multiplayer. Fishing settings are stored per player.

## Configuration

Use Generic Mod Config Menu in game, or edit `Mods/StardewTweaks/config.json` with the game closed. Settings are grouped into a `TeaGrowth` section, a `Fishing` section and the `LedgerKey` setting, and each section has an `Enabled` switch.

![The top of the Tea and Tackle settings page in Generic Mod Config Menu, showing tea bush growth and the start of the fishing settings](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/gmcm-settings.png)

*The top of the Tea and Tackle settings page in Generic Mod Config Menu: tea bush growth, bite time and difficulty.*

### TeaGrowth

- `Enabled` (`true`): turns faster bush growth on or off.
- `GrowthSpeed` (`4.0`): how many times faster bushes age. `1` is vanilla (20 days), `4` is 5 days, `10` is 2 days and `20` is 1 day. Values below `1` or invalid values use `1`; values above `100` are capped at `100`.

### Ledger

- `LedgerKey` (`L`): key that opens the ledger. Empty turns the shortcut off.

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

![The lower fishing settings in Generic Mod Config Menu, showing fishing level, excluded fish, catch summary and ledger key](https://raw.githubusercontent.com/cjber/stardew-tweaks/main/docs/screenshots/gmcm-fishing.png)

*The lower fishing settings in Generic Mod Config Menu, with the fishing level options, excluded fish list, catch summary switch and ledger key.*

## Commands

- `tea_growth_status`: shows the current tea growth speed and days to maturity.
- `tea_growth_reload`: reloads `config.json` and applies the tea growth and fishing settings. Host only on a co-op farm.
- `tweaks_ledger [fish or tea]`: opens the ledger on the Fish or Tea bushes page.
- `tea_growth_set <speed>`: sets and saves the speed, for example `tea_growth_set 10`. Host only on a co-op farm.

## Languages

The mod is available in English, French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

Needs Stardew Valley 1.6.15 and SMAPI 4.5.2 or later. Generic Mod Config Menu is optional. In multiplayer every player needs the mod: tea bush growth uses the host's switch and speed, while fishing settings apply to each player's own fishing. The mod changes bush age and fish data at runtime and never edits your save, so removing it restores vanilla tea growth and fishing.

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/stardew-tweaks/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)

