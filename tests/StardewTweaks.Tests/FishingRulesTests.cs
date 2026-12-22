using System.Collections.Generic;
using StardewTweaks.Core;
using Xunit;

public class FishingRulesTests
{
    private static readonly FishingConfig Defaults = new();

    // Vanilla 1.6 entries, copied in shape from Data/Fish.
    private const string Catfish = "Catfish/75/mixed/12/72/600 2400/spring fall/rainy/689 .4 680 .1/4/.4/.1/3/false";
    private const string Sunfish = "Sunfish/30/mixed/1/16/600 1900/spring summer/sunny/690 .4 685 .1/1/.45/.1/0/false";
    private const string Lobster = "Lobster/trap/.05/688 .45 689 .35 690 .35/ocean/2/20";
    private const string ModFish = "Golden Carp/55/mixed/10/50/600 1800/spring/rainy/689 .5/1/.3/.1/0/false";

    [Fact]
    public void DefaultSettingsMatchTheReadme()
    {
        Assert.True(Defaults.Enabled);
        Assert.Equal(1.5f, Defaults.BiteTimeMultiplier);
        Assert.Equal(1.15f, Defaults.DifficultyMultiplier);
        Assert.Equal(70, Defaults.RareFishMinDifficulty);
        Assert.Equal(1.25f, Defaults.RareDifficultyMultiplier);
        Assert.Equal(150, Defaults.MaxDifficulty);
        Assert.True(Defaults.RaiseSkillRequirements);
        Assert.Equal(40, Defaults.SkillFreeDifficulty);
        Assert.Equal(8, Defaults.DifficultyPerSkillLevel);
        Assert.Empty(Defaults.ExcludedFish);
        Assert.True(Defaults.ShowCatchSummary);
    }

    [Fact]
    public void BiteTimeIsScaled() => Assert.Equal(3000f, FishingRules.ScaleBiteTime(2000f, Defaults));

    [Fact]
    public void BiteTimeMultiplierOfOneIsVanilla() =>
        Assert.Equal(2000f, FishingRules.ScaleBiteTime(2000f, new FishingConfig { BiteTimeMultiplier = 1f }));

    [Fact]
    public void BiteTimeKeepsTheGameFloor() =>
        Assert.Equal(FishingRules.MinBiteTime, FishingRules.ScaleBiteTime(600f, new FishingConfig { BiteTimeMultiplier = 0.1f }));

    [Fact]
    public void RareThresholdStartsAtTheConfiguredDifficulty()
    {
        Assert.False(FishingRules.IsRare(69, Defaults));
        Assert.True(FishingRules.IsRare(70, Defaults));
        Assert.True(FishingRules.IsRare(50, new FishingConfig { RareFishMinDifficulty = 50 }));
    }

    [Fact]
    public void CommonFishGetTheBaseMultiplier() => Assert.Equal(35, FishingRules.ScaleDifficulty(30, Defaults));

    [Fact]
    public void RareFishGetTheExtraMultiplier()
    {
        Assert.True(FishingRules.IsRare(75, Defaults));
        Assert.Equal(108, FishingRules.ScaleDifficulty(75, Defaults)); // 75 * 1.15 * 1.25 = 107.8
    }

    [Fact]
    public void DifficultyIsCappedButNeverLowered()
    {
        Assert.Equal(150, FishingRules.ScaleDifficulty(110, Defaults));
        Assert.Equal(160, FishingRules.ScaleDifficulty(160, Defaults));
        Assert.Equal(50, FishingRules.ScaleDifficulty(50, new FishingConfig { DifficultyMultiplier = 0.5f }));
    }

    [Fact]
    public void DifficultyMultiplierAndCapAreConfigurable()
    {
        Assert.Equal(60, FishingRules.ScaleDifficulty(30, new FishingConfig { DifficultyMultiplier = 2f }));
        Assert.Equal(100, FishingRules.ScaleDifficulty(90, new FishingConfig { MaxDifficulty = 100 }));
        Assert.Equal(90, FishingRules.ScaleDifficulty(90, new FishingConfig { MaxDifficulty = 80, DifficultyMultiplier = 1f, RareDifficultyMultiplier = 1f }));
    }

    [Theory]
    [InlineData(30, 0, 0)]  // easy fish stay level 0
    [InlineData(50, 0, 1)]
    [InlineData(75, 3, 4)]  // catfish: 3 -> 4
    [InlineData(95, 0, 6)]  // octopus
    [InlineData(78, 6, 6)]  // vanilla requirement is kept when higher
    [InlineData(200, 0, 10)] // never above the max skill level
    public void RequiredLevelGrowsWithDifficulty(int difficulty, int vanilla, int expected) =>
        Assert.Equal(expected, FishingRules.RequiredLevel(difficulty, vanilla, Defaults));

    [Fact]
    public void SkillRequirementsCanBeTurnedOff() =>
        Assert.Equal(3, FishingRules.RequiredLevel(95, 3, new FishingConfig { RaiseSkillRequirements = false }));

    [Fact]
    public void SkillThresholdAndStepAreConfigurable()
    {
        var config = new FishingConfig { SkillFreeDifficulty = 50, DifficultyPerSkillLevel = 10 };
        Assert.Equal(0, FishingRules.RequiredLevel(49, 0, config));
        Assert.Equal(1, FishingRules.RequiredLevel(60, 0, config));
        Assert.Equal(2, FishingRules.RequiredLevel(70, 0, config));
    }

    [Fact]
    public void NonPositiveSkillStepLeavesRequirementsAlone() =>
        Assert.Equal(2, FishingRules.RequiredLevel(95, 2, new FishingConfig { DifficultyPerSkillLevel = 0 }));

    [Fact]
    public void EditsDifficultyAndLevelFields()
    {
        string[] fields = FishingRules.EditFishEntry("Catfish", Catfish, Defaults).Split('/');
        Assert.Equal("108", fields[1]);
        Assert.Equal("4", fields[12]);
        Assert.Equal("Catfish", fields[0]);
        Assert.Equal("false", fields[13]);
    }

    [Fact]
    public void EasyFishOnlyGetSlightlyHarder() =>
        Assert.Equal("Sunfish/35/mixed/1/16/600 1900/spring summer/sunny/690 .4 685 .1/1/.45/.1/0/false",
            FishingRules.EditFishEntry("Sunfish", Sunfish, Defaults));

    [Fact]
    public void CrabPotEntriesAreUnchanged() => Assert.Equal(Lobster, FishingRules.EditFishEntry("Lobster", Lobster, Defaults));

    [Fact]
    public void ModFishEntriesAreScaledToo() =>
        Assert.Equal("Golden Carp/63/mixed/10/50/600 1800/spring/rainy/689 .5/1/.3/.1/1/false",
            FishingRules.EditFishEntry("Golden Carp", ModFish, Defaults));

    [Fact]
    public void VanillaSettingsLeaveEntriesUnchanged()
    {
        var vanilla = new FishingConfig { DifficultyMultiplier = 1f, RareDifficultyMultiplier = 1f, RaiseSkillRequirements = false };
        Assert.Equal(Catfish, FishingRules.EditFishEntry("Catfish", Catfish, vanilla));
    }

    [Fact]
    public void DisabledFishingLeavesBiteTimeAndFishDataVanilla()
    {
        var disabled = new FishingConfig { Enabled = false };
        Assert.Equal(2000f, FishingRules.ScaleBiteTime(2000f, disabled));
        Assert.Equal(Catfish, FishingRules.EditFishEntry("Catfish", Catfish, disabled));

        var data = new Dictionary<string, string> { ["Catfish"] = Catfish, ["Sunfish"] = Sunfish };
        FishingRules.EditFishData(data, disabled);
        Assert.Equal(Catfish, data["Catfish"]);
        Assert.Equal(Sunfish, data["Sunfish"]);
    }

    [Fact]
    public void ExcludedFishAreLeftVanillaRegardlessOfCaseAndSpacing()
    {
        var config = new FishingConfig { ExcludedFish = new[] { "  catfish  ", "Golden Carp" } };
        Assert.Equal(Catfish, FishingRules.EditFishEntry("Catfish", Catfish, config));
        Assert.Equal(ModFish, FishingRules.EditFishEntry("golden carp", ModFish, config));
        Assert.Equal("Sunfish/35/mixed/1/16/600 1900/spring summer/sunny/690 .4 685 .1/1/.45/.1/0/false",
            FishingRules.EditFishEntry("Sunfish", Sunfish, config));
    }

    [Fact]
    public void ExcludedFishMatchByDisplayNameOrDataKey()
    {
        var byName = new FishingConfig { ExcludedFish = new[] { "Catfish" } };
        Assert.Equal(Catfish, FishingRules.EditFishEntry("143", Catfish, byName));

        var byKey = new FishingConfig { ExcludedFish = new[] { "143" } };
        Assert.Equal(Catfish, FishingRules.EditFishEntry("143", Catfish, byKey));
    }

    [Fact]
    public void EditingATableAppliesExclusionsToEveryEntry()
    {
        var data = new Dictionary<string, string>
        {
            ["Catfish"] = Catfish,
            ["Sunfish"] = Sunfish,
            ["Golden Carp"] = ModFish,
            ["Lobster"] = Lobster
        };
        var config = new FishingConfig { ExcludedFish = new[] { "Catfish", "golden carp" } };

        FishingRules.EditFishData(data, config);

        Assert.Equal(Catfish, data["Catfish"]);
        Assert.Equal(ModFish, data["Golden Carp"]);
        Assert.Equal(Lobster, data["Lobster"]);
        Assert.Contains("/35/", data["Sunfish"]);
    }

    [Fact]
    public void FishListsAcceptCommasSemicolonsLinesAndDuplicates()
    {
        Assert.Equal(new[] { "Catfish", "legend", "OCTOPUS", "Pufferfish" },
            FishingRules.ParseFishList(" Catfish, legend; OCTOPUS\ncatfish\r\nPufferfish "));
        Assert.Empty(FishingRules.ParseFishList(""));
        Assert.Empty(FishingRules.ParseFishList((string?)null));
        Assert.Equal("catfish, Legend", FishingRules.FormatFishList(new[] { " catfish ", "Catfish", "Legend" }));
    }

    [Fact]
    public void NormalizeRepairsInvalidConfigValues()
    {
        var config = new FishingConfig
        {
            BiteTimeMultiplier = float.NaN,
            DifficultyMultiplier = float.PositiveInfinity,
            RareDifficultyMultiplier = -2f,
            RareFishMinDifficulty = -5,
            MaxDifficulty = -10,
            SkillFreeDifficulty = -1,
            DifficultyPerSkillLevel = -3,
            ExcludedFish = new[] { " Catfish ", "catfish", "Legend; Octopus" }
        };

        config.Normalize();

        Assert.Equal(1.5f, config.BiteTimeMultiplier);
        Assert.Equal(1.15f, config.DifficultyMultiplier);
        Assert.Equal(0f, config.RareDifficultyMultiplier);
        Assert.Equal(0, config.RareFishMinDifficulty);
        Assert.Equal(0, config.MaxDifficulty);
        Assert.Equal(0, config.SkillFreeDifficulty);
        Assert.Equal(0, config.DifficultyPerSkillLevel);
        Assert.Equal(new[] { "Catfish", "Legend", "Octopus" }, config.ExcludedFish);
    }

    [Fact]
    public void NormalizeHandlesAMissingFishListAndKeepsValidSettings()
    {
        var config = new FishingConfig
        {
            DifficultyMultiplier = 2f,
            MaxDifficulty = 80,
            ExcludedFish = null!
        };

        config.Normalize();

        Assert.Equal(2f, config.DifficultyMultiplier);
        Assert.Equal(80, config.MaxDifficulty);
        Assert.Empty(config.ExcludedFish);
    }

    [Theory]
    [InlineData("145")]
    [InlineData("(O)145")]
    public void ReadsTheDataKeyFromEitherFormOfACaughtFish(string fishId)
    {
        Assert.Equal("145", FishingRules.FishKey(fishId));
    }

    [Fact]
    public void ReadsCatchDetailsFromAFishEntry()
    {
        Assert.True(FishingRules.TryReadFish(Catfish, out FishEntry catfish));
        Assert.Equal(new FishEntry("Catfish", 75, 3), catfish);

        Assert.True(FishingRules.TryReadFish(Sunfish, out FishEntry sunfish));
        Assert.Equal(new FishEntry("Sunfish", 30, 0), sunfish);

        Assert.False(FishingRules.TryReadFish(Lobster, out _));
        Assert.False(FishingRules.TryReadFish("Catfish/75/mixed", out _));
        Assert.False(FishingRules.TryReadFish("Catfish/oops/mixed/12/72/600 2400/spring fall/rainy/689 .4 680 .1/4/.4/.1/3/false", out _));
        Assert.False(FishingRules.TryReadFish(null, out _));
    }
}
