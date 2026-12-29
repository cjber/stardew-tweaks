# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- Machine translations for French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish.

### Fixed

- The tea bush ledger names the building a bush is in, such as the farmhouse, greenhouse, a shed or a player's cabin, instead of calling them all the farm.

## [1.1.1] - 2026-12-23

### Fixed

- The catch summary now appears after a fishing minigame catch.
- The fish ledger is wide enough to show "Son of Crimsonfish" in full.

## [1.1.0] - 2026-12-21

### Fixed

- The tea growth command now shows the normal 20-day growing time just once when the setting leaves it unchanged.

### Changed

- Renamed the mod from Stardew Tweaks to Tea and Tackle. The mod ID, folder, config file and console commands are unchanged, so existing worlds and configs keep working.

## [1.0.1] - 2026-12-18

### Changed

- The ledger sizes its columns from the menu width, so a narrow window or a large UI scale no longer overflows; long names end in an ellipsis.

## [1.0.0] - 2026-12-17

### Added

- A ledger, opened with the `LedgerKey` (default `L`) or `tweaks_ledger [fish|tea]`: every fish with its vanilla and scaled difficulty and required level, and every tea bush with its location, tile and status.
- Faster tea and age-based bush growth with a `GrowthSpeed` multiplier (default 4x, tea bushes mature in 5 days instead of 20).
- `tea_growth_status`, `tea_growth_reload` and `tea_growth_set <speed>` console commands.
- Co-op tea growth sync where the host's switch and speed apply to connected players, with a mismatch warning for clients.
- Harder fishing with longer bite waits, higher fish difficulty, extra difficulty for rare fish and higher fishing level requirements.
- Catch summary message after a catch, an `ExcludedFish` list and config validation.
- Generic Mod Config Menu support with a Tea bush growth section and a Fishing section, both optional.
- Translation keys for all player-facing text.
