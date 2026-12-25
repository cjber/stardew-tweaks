using System;

namespace StardewTweaks.Core;

/// <summary>A horizontal span inside a ledger row.</summary>
public readonly record struct Column(int X, int Width);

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
