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
        CatchSummaryDifficultyWithLevelKey
    };

    /// <summary>Status line for the active growth speed.</summary>
    public static string Status(Func<string, string> translate, double speed)
    {
        return Format(
            translate(StatusKey),
            ("speed", GrowthMath.FormatSpeed(speed)),
            ("days", DaysText(speed)),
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
