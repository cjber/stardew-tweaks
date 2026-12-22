using System;
using System.Collections.Generic;
using System.Globalization;

namespace StardewTweaks.Core;

/// <summary>The name, difficulty and fishing level requirement read from a Data/Fish entry.</summary>
public readonly record struct FishEntry(string Name, int Difficulty, int RequiredLevel);

/// <summary>Game-independent rules for how much harder fishing gets.</summary>
public static class FishingRules
{
    /// <summary>The game never lets a bite come sooner than this many milliseconds.</summary>
    public const float MinBiteTime = 500f;

    // Data/Fish field indexes (slash-delimited) for minigame fish.
    private const int NameField = 0;
    private const int DifficultyField = 1;
    private const int MinLevelField = 12;

    private static readonly char[] ListSeparators = { ',', ';', '\r', '\n' };

    /// <summary>Scale the time until a fish bites.</summary>
    public static float ScaleBiteTime(float milliseconds, FishingConfig config) =>
        config.Enabled ? Math.Max(MinBiteTime, milliseconds * Math.Max(0f, config.BiteTimeMultiplier)) : milliseconds;

    /// <summary>Whether a fish with this vanilla difficulty is rare.</summary>
    public static bool IsRare(int difficulty, FishingConfig config) => difficulty >= config.RareFishMinDifficulty;

    /// <summary>Scaled minigame difficulty. Never lowers a fish below its vanilla difficulty.</summary>
    public static int ScaleDifficulty(int difficulty, FishingConfig config)
    {
        float scaled = difficulty * config.DifficultyMultiplier;
        if (IsRare(difficulty, config))
            scaled *= config.RareDifficultyMultiplier;
        int result = (int)Math.Round(scaled, MidpointRounding.AwayFromZero);
        return Math.Max(difficulty, Math.Min(result, Math.Max(difficulty, config.MaxDifficulty)));
    }

    /// <summary>Fishing level needed before the fish can bite. Never lowers the vanilla requirement and never exceeds level 10.</summary>
    public static int RequiredLevel(int difficulty, int vanillaMinLevel, FishingConfig config)
    {
        if (!config.RaiseSkillRequirements || config.DifficultyPerSkillLevel <= 0)
            return vanillaMinLevel;
        int extra = Math.Max(0, difficulty - config.SkillFreeDifficulty) / config.DifficultyPerSkillLevel;
        return Math.Max(vanillaMinLevel, Math.Min(10, extra));
    }

    /// <summary>
    /// Rewrite one Data/Fish entry. Excluded fish, crab pot entries and entries with an unexpected shape are returned unchanged.
    /// </summary>
    public static string EditFishEntry(string fishId, string raw, FishingConfig config)
    {
        if (!config.Enabled)
            return raw;

        string[] fields = raw.Split('/');
        if (IsExcluded(fishId, config) || IsExcluded(fields[NameField], config))
            return raw;

        if (fields.Length <= MinLevelField
            || !int.TryParse(fields[DifficultyField], NumberStyles.Integer, CultureInfo.InvariantCulture, out int difficulty)
            || !int.TryParse(fields[MinLevelField], NumberStyles.Integer, CultureInfo.InvariantCulture, out int minLevel))
            return raw;

        fields[DifficultyField] = ScaleDifficulty(difficulty, config).ToString(CultureInfo.InvariantCulture);
        fields[MinLevelField] = RequiredLevel(difficulty, minLevel, config).ToString(CultureInfo.InvariantCulture);
        return string.Join("/", fields);
    }

    /// <summary>Rewrite every entry in a Data/Fish table in place.</summary>
    public static void EditFishData(IDictionary<string, string> data, FishingConfig config)
    {
        if (!config.Enabled)
            return;
        foreach (string key in data.Keys)
            data[key] = EditFishEntry(key, data[key], config);
    }

    /// <summary>Whether a fish ID is in the player's exclusion list. Matching ignores case and surrounding spaces.</summary>
    public static bool IsExcluded(string fishId, FishingConfig config)
    {
        if (string.IsNullOrWhiteSpace(fishId) || config.ExcludedFish is null)
            return false;

        foreach (string excluded in config.ExcludedFish)
        {
            if (string.Equals(excluded?.Trim(), fishId, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>Parse a comma, semicolon or line separated fish list, trimming and removing duplicates.</summary>
    public static string[] ParseFishList(string? raw) =>
        raw is null ? Array.Empty<string>() : ParseFishList(new[] { raw });

    /// <summary>Normalise a fish list from config.json, trimming and removing duplicates.</summary>
    public static string[] ParseFishList(IEnumerable<string>? values)
    {
        if (values is null)
            return Array.Empty<string>();

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (string value in values)
        {
            if (value is null)
                continue;

            foreach (string part in value.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = part.Trim();
                if (trimmed.Length > 0 && seen.Add(trimmed))
                    result.Add(trimmed);
            }
        }
        return result.ToArray();
    }

    /// <summary>Format a fish list for a single-line text field.</summary>
    public static string FormatFishList(IEnumerable<string>? values) =>
        string.Join(", ", ParseFishList(values));

    /// <summary>The Data/Fish key for a caught item. A fishing minigame catch passes its id without the "(O)" prefix.</summary>
    public static string FishKey(string fishId) =>
        fishId.StartsWith("(O)", StringComparison.Ordinal) ? fishId[3..] : fishId;

    /// <summary>Read the display name, difficulty and level requirement from a Data/Fish entry.</summary>
    public static bool TryReadFish(string? raw, out FishEntry fish)
    {
        fish = default;
        if (string.IsNullOrEmpty(raw))
            return false;

        string[] fields = raw.Split('/');
        if (fields.Length <= MinLevelField
            || !int.TryParse(fields[DifficultyField], NumberStyles.Integer, CultureInfo.InvariantCulture, out int difficulty)
            || !int.TryParse(fields[MinLevelField], NumberStyles.Integer, CultureInfo.InvariantCulture, out int minLevel))
            return false;

        fish = new FishEntry(fields[NameField], difficulty, minLevel);
        return true;
    }
}
