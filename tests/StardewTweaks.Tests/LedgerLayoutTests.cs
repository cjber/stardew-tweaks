using System.Linq;
using StardewTweaks.Core;
using Xunit;

public class LedgerLayoutTests
{
    // The widest ledger minus both margins and the scroll arrows.
    private const int WidestRow = LedgerLayout.MaxWidth - 96 - 56;

    // The smallest window the game allows is 1280x720; at 150% UI scale that is an 853 px wide UI, so a 789 px menu.
    private const int NarrowestRow = (1280 * 2 / 3 - 64) - 96 - 56;

    public static TheoryData<int> RowWidths => new() { NarrowestRow, 700, 800, WidestRow };

    [Fact]
    public void NarrowestRowIsWhatTheMinimumWindowAtOneAndAHalfUiScaleGives() => Assert.Equal(637, NarrowestRow);

    [Theory]
    [MemberData(nameof(RowWidths))]
    public void FishColumnsFitTheRowWithoutOverlap(int rowWidth) => AssertFits(rowWidth, LedgerLayout.FishWeights);

    [Theory]
    [MemberData(nameof(RowWidths))]
    public void TeaColumnsFitTheRowWithoutOverlap(int rowWidth) => AssertFits(rowWidth, LedgerLayout.TeaWeights);

    // "Son of Crimsonfish", the longest fish name, needs 326 px.
    [Fact]
    public void WidestNameColumnFitsTheLongestFishName() =>
        Assert.True(LedgerLayout.Split(WidestRow, LedgerLayout.FishWeights)[0].Width >= 326);

    [Fact]
    public void ColumnsGrowWithTheRow()
    {
        Column[] narrow = LedgerLayout.Split(NarrowestRow, LedgerLayout.FishWeights);
        Column[] wide = LedgerLayout.Split(WidestRow, LedgerLayout.FishWeights);
        Assert.All(narrow.Zip(wide), pair => Assert.True(pair.First.Width < pair.Second.Width));
    }

    private static void AssertFits(int rowWidth, int[] weights)
    {
        Column[] columns = LedgerLayout.Split(rowWidth, weights);
        Assert.Equal(weights.Length, columns.Length);
        Assert.Equal(LedgerLayout.IconWidth, columns[0].X);
        for (int i = 0; i < columns.Length; i++)
        {
            Assert.True(columns[i].Width >= 0);
            Assert.True(columns[i].X + columns[i].Width <= rowWidth);
            if (i > 0)
                Assert.True(columns[i].X >= columns[i - 1].X + columns[i - 1].Width + LedgerLayout.Gutter);
        }
    }
}
