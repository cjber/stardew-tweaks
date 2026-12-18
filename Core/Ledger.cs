using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewTweaks.Core;

/// <summary>One fish in the ledger: its Data/Fish values before and after this mod scaled them.</summary>
public readonly record struct FishRow(string Id, string Name, int VanillaDifficulty, int Difficulty, int VanillaLevel, int Level)
{
    /// <summary>Whether this mod made the fish harder.</summary>
    public bool IsHarder => Difficulty > VanillaDifficulty || Level > VanillaLevel;

    /// <summary>Whether a player at this fishing level can get the fish to bite.</summary>
    public bool CanBite(int fishingLevel) => fishingLevel >= Level;
}

/// <summary>Where a tea bush is in its life.</summary>
public enum TeaStage
{
    /// <summary>Still a sapling or young bush.</summary>
    Growing,

    /// <summary>Fully grown, with no leaves to pick yet.</summary>
    Mature,

    /// <summary>Fully grown and carrying leaves.</summary>
    ReadyToPick,

    /// <summary>Fully grown but out of season, so it will not bloom.</summary>
    Resting,
}

/// <summary>Game-independent rules behind the ledger.</summary>
public static class Ledger
{
    /// <summary>Day of the month the tea leaves come in, in every season but winter.</summary>
    public const int TeaLeafDay = 22;

    /// <summary>Last day of the month the tea leaves come in.</summary>
    public const int LastTeaLeafDay = 28;

    /// <summary>
    /// Pair each fish in Data/Fish before and after the scaling edit. Entries that are not minigame fish are skipped.
    /// Rows are ordered by the fishing level they need, then by difficulty, then by name.
    /// </summary>
    public static List<FishRow> BuildFishRows(IDictionary<string, string> before, IDictionary<string, string> after)
    {
        var rows = new List<FishRow>();
        foreach ((string id, string rawBefore) in before)
        {
            if (!after.TryGetValue(id, out string? rawAfter)
                || !FishingRules.TryReadFish(rawBefore, out FishEntry vanilla)
                || !FishingRules.TryReadFish(rawAfter, out FishEntry scaled))
                continue;
            rows.Add(new FishRow(id, scaled.Name, vanilla.Difficulty, scaled.Difficulty, vanilla.RequiredLevel, scaled.RequiredLevel));
        }

        return rows
            .OrderBy(row => row.Level)
            .ThenBy(row => row.Difficulty)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Days until a bush planted <paramref name="vanillaAge"/> days ago matures at this speed. 0 once it has.</summary>
    public static int DaysToMature(int vanillaAge, double speed) =>
        Math.Max(0, GrowthMath.DaysToMature(speed) - Math.Max(0, vanillaAge));

    /// <summary>
    /// Days from today until leaves are next on the bush: the days left before the 22nd, 0 when the leaves grow back
    /// by tomorrow (days 22 to 27, when they come in daily), or null once the last leaf day of the season has passed.
    /// </summary>
    public static int? DaysUntilLeaves(int dayOfMonth) =>
        dayOfMonth < TeaLeafDay ? TeaLeafDay - dayOfMonth : dayOfMonth < LastTeaLeafDay ? 0 : null;

    /// <summary>Whether the tea bush is in a season it can bloom. Outdoor tea bushes rest in winter.</summary>
    public static bool CanBloom(bool isWinter, bool isIndoors) => isIndoors || !isWinter;

    /// <summary>Classify a tea bush from its age and the calendar.</summary>
    public static TeaStage ClassifyTea(int vanillaAge, double speed, bool hasLeaves, bool canBloom)
    {
        if (DaysToMature(vanillaAge, speed) > 0)
            return TeaStage.Growing;
        if (hasLeaves)
            return TeaStage.ReadyToPick;
        return canBloom ? TeaStage.Mature : TeaStage.Resting;
    }
}
