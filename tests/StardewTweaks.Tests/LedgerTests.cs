using System.Collections.Generic;
using System.Linq;
using StardewTweaks.Core;
using Xunit;

public class LedgerTests
{
    private static readonly Dictionary<string, string> Vanilla = new()
    {
        ["160"] = "Angler/85/floater/10/50/600 2600/spring summer fall winter/both/685/5/.2/.2/0/false",
        ["131"] = "Sardine/30/mixed/1/10/600 2600/spring summer fall winter/both/685/1/.25/.4/0/false",
        ["128"] = "Pufferfish/80/floater/1/36/1200 1600/summer/sunny/685/1/.3/.4/4/false",
        ["Trap"] = "Crab/trap/1/2",
    };

    private static Dictionary<string, string> Scaled(FishingConfig config)
    {
        var after = new Dictionary<string, string>(Vanilla);
        FishingRules.EditFishData(after, config);
        return after;
    }

    [Fact]
    public void Rows_pair_vanilla_and_scaled_values_and_skip_crab_pot_entries()
    {
        List<FishRow> rows = Ledger.BuildFishRows(Vanilla, Scaled(new FishingConfig()));

        Assert.Equal(3, rows.Count);
        FishRow puffer = rows.Single(row => row.Name == "Pufferfish");
        Assert.Equal(80, puffer.VanillaDifficulty);
        Assert.Equal(115, puffer.Difficulty);
        Assert.Equal(4, puffer.VanillaLevel);
        Assert.Equal(5, puffer.Level);
        Assert.True(puffer.IsHarder);
    }

    [Fact]
    public void Rows_are_ordered_by_level_then_difficulty()
    {
        string[] names = Ledger.BuildFishRows(Vanilla, Scaled(new FishingConfig())).Select(row => row.Name).ToArray();

        Assert.Equal(new[] { "Sardine", "Pufferfish", "Angler" }, names);
    }

    [Fact]
    public void An_excluded_fish_keeps_its_vanilla_values()
    {
        var config = new FishingConfig { ExcludedFish = new[] { "Pufferfish" } };

        FishRow puffer = Ledger.BuildFishRows(Vanilla, Scaled(config)).Single(row => row.Name == "Pufferfish");

        Assert.Equal(puffer.VanillaDifficulty, puffer.Difficulty);
        Assert.Equal(puffer.VanillaLevel, puffer.Level);
        Assert.False(puffer.IsHarder);
    }

    [Fact]
    public void Disabled_fishing_leaves_every_row_vanilla()
    {
        var config = new FishingConfig { Enabled = false };

        Assert.All(Ledger.BuildFishRows(Vanilla, Scaled(config)), row => Assert.False(row.IsHarder));
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(10, true)]
    public void A_fish_can_bite_at_or_above_its_required_level(int fishingLevel, bool expected)
    {
        var row = new FishRow("128", "Pufferfish", 80, 115, 4, 5);

        Assert.Equal(expected, row.CanBite(fishingLevel));
    }

    [Theory]
    [InlineData(0, 4.0, 5)]
    [InlineData(3, 4.0, 2)]
    [InlineData(5, 4.0, 0)]
    [InlineData(9, 4.0, 0)]
    [InlineData(0, 1.0, 20)]
    [InlineData(19, 1.0, 1)]
    [InlineData(-2, 4.0, 5)]
    public void Days_to_mature_counts_down_from_the_planting_day(int age, double speed, int expected)
    {
        Assert.Equal(expected, Ledger.DaysToMature(age, speed));
    }

    [Theory]
    [InlineData(1, 21)]
    [InlineData(21, 1)]
    [InlineData(22, 0)]
    [InlineData(27, 0)]
    [InlineData(28, null)]
    public void Days_until_leaves_counts_to_the_22nd_and_is_empty_after_it(int day, int? expected)
    {
        Assert.Equal(expected, Ledger.DaysUntilLeaves(day));
    }

    [Fact]
    public void Outdoor_tea_rests_in_winter_and_indoor_tea_does_not()
    {
        Assert.False(Ledger.CanBloom(isWinter: true, isIndoors: false));
        Assert.True(Ledger.CanBloom(isWinter: true, isIndoors: true));
        Assert.True(Ledger.CanBloom(isWinter: false, isIndoors: false));
    }

    [Theory]
    [InlineData(2, false, true, TeaStage.Growing)]
    [InlineData(5, false, true, TeaStage.Mature)]
    [InlineData(5, true, true, TeaStage.ReadyToPick)]
    [InlineData(9, false, false, TeaStage.Resting)]
    public void Tea_stage_follows_age_leaves_and_season(int age, bool hasLeaves, bool canBloom, TeaStage expected)
    {
        Assert.Equal(expected, Ledger.ClassifyTea(age, 4.0, hasLeaves, canBloom));
    }

    [Fact]
    public void The_ledger_key_defaults_to_L_and_an_empty_key_stays_empty()
    {
        var config = new ModConfig();
        config.Normalize();
        Assert.Equal("L", config.LedgerKey);

        config.LedgerKey = " ";
        config.Normalize();
        Assert.Equal("", config.LedgerKey);
    }
}
