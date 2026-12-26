using System;
using System.Globalization;

namespace StardewTweaks.Core;

/// <summary>Game-independent message formatting with translation templates.</summary>
public static class ModText
{
    // Section titles and option labels shared by Generic Mod Config Menu.
    public const string TeaSectionKey = "config.section.tea";
    public const string FishingSectionKey = "config.section.fishing";
    public const string TeaEnabledNameKey = "config.tea.enabled.name";
    public const string TeaEnabledTooltipKey = "config.tea.enabled.tooltip";
    public const string ConfigSpeedNameKey = "config.speed.name";
    public const string ConfigSpeedTooltipKey = "config.speed.tooltip";
    public const string FishingEnabledNameKey = "config.fishing.enabled.name";
    public const string FishingEnabledTooltipKey = "config.fishing.enabled.tooltip";
    public const string TimingSectionKey = "config.section.timing";
    public const string BiteTimeNameKey = "config.bite-time.name";
    public const string BiteTimeTooltipKey = "config.bite-time.tooltip";
    public const string DifficultySectionKey = "config.section.difficulty";
    public const string DifficultyNameKey = "config.difficulty.name";
    public const string DifficultyTooltipKey = "config.difficulty.tooltip";
    public const string RareThresholdNameKey = "config.rare-threshold.name";
    public const string RareThresholdTooltipKey = "config.rare-threshold.tooltip";
    public const string RareMultiplierNameKey = "config.rare-multiplier.name";
    public const string RareMultiplierTooltipKey = "config.rare-multiplier.tooltip";
    public const string MaxDifficultyNameKey = "config.max-difficulty.name";
    public const string MaxDifficultyTooltipKey = "config.max-difficulty.tooltip";
    public const string SkillSectionKey = "config.section.skill";
    public const string RaiseSkillNameKey = "config.raise-skill.name";
    public const string RaiseSkillTooltipKey = "config.raise-skill.tooltip";
    public const string SkillFreeNameKey = "config.skill-free.name";
    public const string SkillFreeTooltipKey = "config.skill-free.tooltip";
    public const string SkillStepNameKey = "config.skill-step.name";
    public const string SkillStepTooltipKey = "config.skill-step.tooltip";
    public const string CompatibilitySectionKey = "config.section.compatibility";
    public const string ExcludedFishNameKey = "config.excluded-fish.name";
    public const string ExcludedFishTooltipKey = "config.excluded-fish.tooltip";
    public const string FeedbackSectionKey = "config.section.feedback";
    public const string ShowCatchNameKey = "config.show-catch.name";
    public const string ShowCatchTooltipKey = "config.show-catch.tooltip";

    // Messages and console command text.
    public const string StatusDescriptionKey = "command.status.description";
    public const string UnchangedStatusKey = "command.status.unchanged";
    public const string StatusKey = "command.status.message";
    public const string ReloadDescriptionKey = "command.reload.description";
    public const string ReloadMessageKey = "command.reload.message";
    public const string SetDescriptionKey = "command.set.description";
    public const string SetUsageKey = "command.set.usage";
    public const string StartedKey = "message.started";
    public const string TeaDisabledKey = "message.tea-disabled";
    public const string FishingStartedKey = "message.fishing-started";
    public const string FishingDisabledKey = "message.fishing-disabled";
    public const string ConfigNormalizedKey = "message.config-normalized";
    public const string HostMismatchKey = "message.host-mismatch";
    public const string HostChangedKey = "message.host-changed";
    public const string HostEnabledKey = "message.host-enabled";
    public const string HostDisabledKey = "message.host-disabled";
    public const string HostInvalidKey = "message.host-invalid";
    public const string HostOnlyKey = "message.host-only";
    public const string CatchSummaryDifficultyKey = "catch-summary.difficulty";
    public const string CatchSummaryDifficultyWithLevelKey = "catch-summary.difficulty-with-level";

    // Ledger menu text.
    public const string LedgerTitleKey = "ledger.title";
    public const string LedgerTabFishKey = "ledger.tab.fish";
    public const string LedgerTabTeaKey = "ledger.tab.tea";
    public const string LedgerFishSummaryKey = "ledger.fish.summary";
    public const string LedgerFishDifficultyKey = "ledger.fish.difficulty";
    public const string LedgerFishDifficultySameKey = "ledger.fish.difficulty-same";
    public const string LedgerFishLevelKey = "ledger.fish.level";
    public const string LedgerFishLevelLockedKey = "ledger.fish.level-locked";
    public const string LedgerFishLevelAnyKey = "ledger.fish.level-any";
    public const string LedgerDaysOneKey = "ledger.days.one";
    public const string LedgerDaysOtherKey = "ledger.days.other";
    public const string LedgerTeaTileKey = "ledger.tea.tile";
    public const string LedgerTeaFarmhouseKey = "ledger.tea.farmhouse";
    public const string LedgerTeaCabinKey = "ledger.tea.cabin";
    public const string LedgerFishCaughtKey = "ledger.fish.caught";
    public const string LedgerFishNotCaughtKey = "ledger.fish.not-caught";
    public const string LedgerTeaSummaryKey = "ledger.tea.summary";
    public const string LedgerTeaEmptyKey = "ledger.tea.empty";
    public const string LedgerTeaGrowingKey = "ledger.tea.growing";
    public const string LedgerTeaMatureKey = "ledger.tea.mature";
    public const string LedgerTeaPickedKey = "ledger.tea.picked";
    public const string LedgerTeaRegrowingKey = "ledger.tea.regrowing";
    public const string LedgerTeaReadyKey = "ledger.tea.ready";
    public const string LedgerTeaRestingKey = "ledger.tea.resting";
    public const string CommandLedgerDescriptionKey = "command.ledger.description";
    public const string MessageLedgerUnavailableKey = "message.ledger-unavailable";
    public const string ConfigSectionLedgerKey = "config.section.ledger";
    public const string ConfigLedgerKeyNameKey = "config.ledger-key.name";
    public const string ConfigLedgerKeyTooltipKey = "config.ledger-key.tooltip";

    /// <summary>Every translation key the mod reads.</summary>
    public static readonly string[] RequiredKeys =
    {
        TeaSectionKey,
        FishingSectionKey,
        TeaEnabledNameKey,
        TeaEnabledTooltipKey,
        ConfigSpeedNameKey,
        ConfigSpeedTooltipKey,
        FishingEnabledNameKey,
        FishingEnabledTooltipKey,
        TimingSectionKey,
        BiteTimeNameKey,
        BiteTimeTooltipKey,
        DifficultySectionKey,
        DifficultyNameKey,
        DifficultyTooltipKey,
        RareThresholdNameKey,
        RareThresholdTooltipKey,
        RareMultiplierNameKey,
        RareMultiplierTooltipKey,
        MaxDifficultyNameKey,
        MaxDifficultyTooltipKey,
        SkillSectionKey,
        RaiseSkillNameKey,
        RaiseSkillTooltipKey,
        SkillFreeNameKey,
        SkillFreeTooltipKey,
        SkillStepNameKey,
        SkillStepTooltipKey,
        CompatibilitySectionKey,
        ExcludedFishNameKey,
        ExcludedFishTooltipKey,
        FeedbackSectionKey,
        ShowCatchNameKey,
        ShowCatchTooltipKey,
        StatusDescriptionKey,
        UnchangedStatusKey,
        StatusKey,
        ReloadDescriptionKey,
        ReloadMessageKey,
        SetDescriptionKey,
        SetUsageKey,
        StartedKey,
        TeaDisabledKey,
        FishingStartedKey,
        FishingDisabledKey,
        ConfigNormalizedKey,
        HostMismatchKey,
        HostChangedKey,
        HostEnabledKey,
        HostDisabledKey,
        HostInvalidKey,
        HostOnlyKey,
        CatchSummaryDifficultyKey,
        CatchSummaryDifficultyWithLevelKey,
        LedgerTitleKey,
        LedgerTabFishKey,
        LedgerTabTeaKey,
        LedgerFishSummaryKey,
        LedgerFishDifficultyKey,
        LedgerFishDifficultySameKey,
        LedgerFishLevelKey,
        LedgerFishLevelLockedKey,
        LedgerFishLevelAnyKey,
        LedgerDaysOneKey,
        LedgerDaysOtherKey,
        LedgerTeaTileKey,
        LedgerTeaFarmhouseKey,
        LedgerTeaCabinKey,
        LedgerFishCaughtKey,
        LedgerFishNotCaughtKey,
        LedgerTeaSummaryKey,
        LedgerTeaEmptyKey,
        LedgerTeaGrowingKey,
        LedgerTeaMatureKey,
        LedgerTeaPickedKey,
        LedgerTeaRegrowingKey,
        LedgerTeaReadyKey,
        LedgerTeaRestingKey,
        CommandLedgerDescriptionKey,
        MessageLedgerUnavailableKey,
        ConfigSectionLedgerKey,
        ConfigLedgerKeyNameKey,
        ConfigLedgerKeyTooltipKey
    };

    /// <summary>Status line for the active growth speed.</summary>
    public static string Status(Func<string, string> translate, double speed)
    {
        int days = GrowthMath.DaysToMature(speed);
        return Format(
            translate(days == GrowthMath.VanillaTeaBushDays ? UnchangedStatusKey : StatusKey),
            ("speed", GrowthMath.FormatSpeed(speed)),
            ("days", days.ToString(CultureInfo.InvariantCulture)),
            ("vanillaDays", GrowthMath.VanillaTeaBushDays.ToString(CultureInfo.InvariantCulture))
        );
    }

    /// <summary>Startup log line for the active growth speed.</summary>
    public static string Started(Func<string, string> translate, double speed)
    {
        return Format(
            translate(StartedKey),
            ("speed", GrowthMath.FormatSpeed(speed)),
            ("days", DaysText(speed))
        );
    }

    /// <summary>Startup log line for harder fishing.</summary>
    public static string FishingStarted(Func<string, string> translate, float biteTimeMultiplier, float difficultyMultiplier)
    {
        return Format(
            translate(FishingStartedKey),
            ("biteTime", FormatMultiplier(biteTimeMultiplier)),
            ("difficulty", FormatMultiplier(difficultyMultiplier))
        );
    }

    /// <summary>Warning when a configured speed is adjusted into the supported range.</summary>
    public static string ConfigNormalized(Func<string, string> translate, double requestedValue, double normalizedSpeed)
    {
        return Format(
            translate(ConfigNormalizedKey),
            ("value", GrowthMath.FormatNumber(requestedValue)),
            ("max", GrowthMath.FormatNumber(GrowthMath.MaxGrowthSpeed)),
            ("speed", GrowthMath.FormatSpeed(normalizedSpeed))
        );
    }

    /// <summary>Confirmation after reloading the growth speed from config.</summary>
    public static string ConfigReloaded(Func<string, string> translate, double speed)
    {
        return Format(
            translate(ReloadMessageKey),
            ("speed", GrowthMath.FormatSpeed(speed)),
            ("days", DaysText(speed))
        );
    }

    /// <summary>Warning when a client's local config differs from the host's speed.</summary>
    public static string HostMismatch(Func<string, string> translate, double hostSpeed, double localSpeed)
    {
        return Format(
            translate(HostMismatchKey),
            ("hostSpeed", GrowthMath.FormatSpeed(hostSpeed)),
            ("localSpeed", GrowthMath.FormatSpeed(localSpeed))
        );
    }

    /// <summary>Notice after the host changes the farm's growth speed.</summary>
    public static string HostChanged(Func<string, string> translate, double speed)
    {
        return Format(
            translate(HostChangedKey),
            ("speed", GrowthMath.FormatSpeed(speed)),
            ("days", DaysText(speed))
        );
    }

    /// <summary>HUD message shown after a fish is caught.</summary>
    public static string CatchSummary(Func<string, string> translate, string name, int difficulty, int requiredLevel)
    {
        if (requiredLevel > 0)
        {
            return Format(
                translate(CatchSummaryDifficultyWithLevelKey),
                ("name", name),
                ("difficulty", difficulty.ToString(CultureInfo.InvariantCulture)),
                ("level", requiredLevel.ToString(CultureInfo.InvariantCulture))
            );
        }

        return Format(
            translate(CatchSummaryDifficultyKey),
            ("name", name),
            ("difficulty", difficulty.ToString(CultureInfo.InvariantCulture))
        );
    }

    /// <summary>The ledger's difficulty column: vanilla to scaled when this mod changed it.</summary>
    public static string LedgerDifficulty(Func<string, string> translate, FishRow row)
    {
        return row.Difficulty == row.VanillaDifficulty
            ? Format(translate(LedgerFishDifficultySameKey), ("value", Number(row.Difficulty)))
            : Format(translate(LedgerFishDifficultyKey), ("vanilla", Number(row.VanillaDifficulty)), ("scaled", Number(row.Difficulty)));
    }

    /// <summary>The ledger's level column, noting the player's own level when it is too low.</summary>
    public static string LedgerLevel(Func<string, string> translate, FishRow row, int fishingLevel)
    {
        if (row.Level <= 0)
            return translate(LedgerFishLevelAnyKey);

        return Format(
            translate(row.CanBite(fishingLevel) ? LedgerFishLevelKey : LedgerFishLevelLockedKey),
            ("level", Number(row.Level)),
            ("current", Number(fishingLevel)));
    }

    /// <summary>The ledger's fish header line.</summary>
    public static string LedgerFishSummary(Func<string, string> translate, int harder, int total, int caught)
    {
        return Format(translate(LedgerFishSummaryKey), ("harder", Number(harder)), ("total", Number(total)), ("caught", Number(caught)));
    }

    /// <summary>The ledger's tea header line.</summary>
    public static string LedgerTeaSummary(Func<string, string> translate, int count, int ready)
    {
        return Format(translate(LedgerTeaSummaryKey), ("count", Number(count)), ("ready", Number(ready)));
    }

    /// <summary>The tile a tea bush stands on.</summary>
    public static string LedgerTeaTile(Func<string, string> translate, int x, int y)
    {
        return Format(translate(LedgerTeaTileKey), ("x", Number(x)), ("y", Number(y)));
    }

    /// <summary>A claimed cabin named for its owner.</summary>
    public static string LedgerTeaCabin(Func<string, string> translate, string owner)
    {
        return Format(translate(LedgerTeaCabinKey), ("owner", owner));
    }

    /// <summary>A day count with its singular or plural noun.</summary>
    public static string LedgerDays(Func<string, string> translate, int days)
    {
        return Format(translate(days == 1 ? LedgerDaysOneKey : LedgerDaysOtherKey), ("days", Number(days)));
    }

    /// <summary>A tea bush's status line.</summary>
    public static string LedgerTeaStatus(Func<string, string> translate, TeaStage stage, int daysToMature, int? daysUntilLeaves)
    {
        return stage switch
        {
            TeaStage.Growing => Format(translate(LedgerTeaGrowingKey), ("days", LedgerDays(translate, daysToMature))),
            TeaStage.ReadyToPick => translate(LedgerTeaReadyKey),
            TeaStage.Resting => translate(LedgerTeaRestingKey),
            _ when daysUntilLeaves == 0 => translate(LedgerTeaRegrowingKey),
            _ when daysUntilLeaves is int days => Format(translate(LedgerTeaMatureKey), ("days", LedgerDays(translate, days))),
            _ => translate(LedgerTeaPickedKey),
        };
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string DaysText(double speed)
    {
        return GrowthMath.DaysToMature(speed).ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatMultiplier(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static string Format(string template, params (string Name, string Value)[] tokens)
    {
        string text = template;
        foreach ((string name, string value) in tokens)
            text = text.Replace("{{" + name + "}}", value, StringComparison.Ordinal);
        return text;
    }
}
