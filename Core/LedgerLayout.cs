using System;

namespace StardewTweaks.Core;

/// <summary>A horizontal span inside a ledger row.</summary>
public readonly record struct Column(int X, int Width)
{
    public float ScaleFor(float textWidth) => textWidth > Width ? Width / textWidth : 1f;
}

public readonly record struct FishColumns(Column Name, Column Difficulty, Column Level)
{
    public bool Stacked => Difficulty.X == Level.X;
}

/// <summary>Sizes the ledger's row columns from the room a row has, so a narrow window or a large UI scale never overflows.</summary>
public static class LedgerLayout
{
    /// <summary>The widest the ledger menu gets.</summary>
    public const int MaxWidth = 1150;

    /// <summary>Space taken by the item icon at the start of a row.</summary>
    public const int IconWidth = 88;

    /// <summary>Space kept clear between two columns.</summary>
    public const int Gutter = 16;

    /// <summary>Fish row: name and caught state, difficulty, level.</summary>
    public static readonly int[] FishWeights = { 6, 5, 5 };

    /// <summary>Tea row: place and tile, status.</summary>
    public static readonly int[] TeaWeights = { 5, 6 };

    /// <summary>Keep the usual columns where possible, sharing the right column across two lines when needed.</summary>
    public static FishColumns FitFish(int rowWidth, int name, int difficulty, int level)
    {
        int room = Math.Max(0, rowWidth - IconWidth - 2 * Gutter);
        if (name + difficulty + level > room)
        {
            Column[] pair = Split(rowWidth, new[] { name, Math.Max(difficulty, level) });
            return new FishColumns(pair[0], pair[1], pair[1]);
        }

        Column[] preferred = Split(rowWidth, FishWeights);
        int nameWidth = Math.Clamp(preferred[0].Width, name, room - difficulty - level);
        int difficultyWidth = Math.Clamp(preferred[1].Width, difficulty, room - nameWidth - level);
        int difficultyX = IconWidth + nameWidth + Gutter;
        int levelX = difficultyX + difficultyWidth + Gutter;
        return new FishColumns(
            new Column(IconWidth, nameWidth),
            new Column(difficultyX, difficultyWidth),
            new Column(levelX, room - nameWidth - difficultyWidth));
    }

    /// <summary>
    /// Split what is left of a row of <paramref name="rowWidth"/> after the icon into columns sized by
    /// <paramref name="weights"/>. Columns sit side by side, a gutter apart, and never pass the row's right edge.
    /// </summary>
    public static Column[] Split(int rowWidth, int[] weights)
    {
        int room = Math.Max(0, rowWidth - IconWidth - Gutter * (weights.Length - 1));
        int total = 0;
        foreach (int weight in weights)
            total += weight;

        var columns = new Column[weights.Length];
        int x = IconWidth;
        int used = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            used += weights[i];
            int width = room * used / total - room * (used - weights[i]) / total;
            columns[i] = new Column(x, width);
            x += width + Gutter;
        }

        return columns;
    }
}
