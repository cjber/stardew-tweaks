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

    // Widths measured with the game's dialogue font for names and small font for the other cells.
    [Fact]
    public void EnglishFishKeepTheUsualColumnPositions()
    {
        Column[] original = LedgerLayout.Split(WidestRow, LedgerLayout.FishWeights);
        FishColumns columns = LedgerLayout.FitFish(WidestRow, 326, 238, 244);
        Assert.Equal(new FishColumns(original[0], original[1], original[2]), columns);
    }

    [Theory]
    [InlineData(244, 296, 220, false)] // German
    [InlineData(377, 295, 217, true)]  // Japanese
    [InlineData(377, 295, 206, false)] // Exact fit
    public void FullWidthFitsTranslatedTextAtNormalSize(int name, int difficulty, int level, bool stacked)
    {
        FishColumns columns = LedgerLayout.FitFish(WidestRow, name, difficulty, level);
        Assert.Equal(stacked, columns.Stacked);
        Assert.True(columns.Name.Width >= name);
        Assert.True(columns.Difficulty.Width >= difficulty);
        Assert.True(columns.Level.Width >= level);
        Assert.True(columns.Name.X + columns.Name.Width + LedgerLayout.Gutter <= columns.Difficulty.X);
        if (stacked)
            Assert.Equal(columns.Difficulty, columns.Level);
        else
            Assert.True(columns.Difficulty.X + columns.Difficulty.Width + LedgerLayout.Gutter <= columns.Level.X);
        Assert.Equal(WidestRow, columns.Level.X + columns.Level.Width);
    }

    [Theory]
    [MemberData(nameof(RowWidths))]
    public void NarrowWindowsKeepBothLinesInsideTheRow(int rowWidth)
    {
        FishColumns columns = LedgerLayout.FitFish(rowWidth, 377, 295, 217);
        Assert.True(columns.Stacked);
        Assert.Equal(LedgerLayout.IconWidth, columns.Name.X);
        Assert.Equal(columns.Difficulty, columns.Level);
        Assert.True(columns.Name.X + columns.Name.Width + LedgerLayout.Gutter <= columns.Difficulty.X);
        Assert.Equal(rowWidth, columns.Level.X + columns.Level.Width);
        Assert.Equal(1f, columns.Name.ScaleFor(80));
        Assert.Equal(1f, columns.Level.ScaleFor(80));
        Assert.InRange(377 * columns.Name.ScaleFor(377), 1, columns.Name.Width);
        Assert.InRange(295 * columns.Difficulty.ScaleFor(295), 1, columns.Difficulty.Width);
    }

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
