using System.Text.Json;
using StardewTweaks.Core;
using Xunit;

public class ModConfigTests
{
    [Fact]
    public void Default_config_has_one_section_per_feature_with_source_defaults()
    {
        var config = new ModConfig();

        Assert.True(config.TeaGrowth.Enabled);
        Assert.Equal(GrowthMath.DefaultGrowthSpeed, config.TeaGrowth.GrowthSpeed);

        Assert.True(config.Fishing.Enabled);
        Assert.Equal(1.5f, config.Fishing.BiteTimeMultiplier);
        Assert.Equal(1.15f, config.Fishing.DifficultyMultiplier);
        Assert.Equal(70, config.Fishing.RareFishMinDifficulty);
        Assert.Equal(1.25f, config.Fishing.RareDifficultyMultiplier);
        Assert.Equal(150, config.Fishing.MaxDifficulty);
        Assert.True(config.Fishing.RaiseSkillRequirements);
        Assert.Equal(40, config.Fishing.SkillFreeDifficulty);
        Assert.Equal(8, config.Fishing.DifficultyPerSkillLevel);
        Assert.Empty(config.Fishing.ExcludedFish);
        Assert.True(config.Fishing.ShowCatchSummary);
    }

    [Fact]
    public void Config_serializes_as_one_object_with_a_section_per_feature()
    {
        string json = JsonSerializer.Serialize(new ModConfig());

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        Assert.True(root.TryGetProperty("TeaGrowth", out JsonElement tea));
        Assert.True(root.TryGetProperty("Fishing", out JsonElement fishing));
        Assert.True(tea.GetProperty("Enabled").GetBoolean());
        Assert.Equal(4.0, tea.GetProperty("GrowthSpeed").GetDouble());
        Assert.True(fishing.GetProperty("Enabled").GetBoolean());
        Assert.Equal(1.5, fishing.GetProperty("BiteTimeMultiplier").GetSingle());
    }

    [Fact]
    public void Normalize_repairs_missing_sections()
    {
        var config = new ModConfig { TeaGrowth = null!, Fishing = null! };

        config.Normalize();

        Assert.NotNull(config.TeaGrowth);
        Assert.NotNull(config.Fishing);
        Assert.True(config.TeaGrowth.Enabled);
        Assert.Equal(GrowthMath.DefaultGrowthSpeed, config.TeaGrowth.GrowthSpeed);
        Assert.True(config.Fishing.Enabled);
        Assert.Equal(1.5f, config.Fishing.BiteTimeMultiplier);
    }

    [Fact]
    public void Normalize_repairs_fishing_values_and_keeps_the_tea_section()
    {
        var config = new ModConfig
        {
            TeaGrowth = new TeaGrowthConfig { Enabled = false, GrowthSpeed = 10.0 },
            Fishing = new FishingConfig
            {
                Enabled = false,
                BiteTimeMultiplier = float.NaN,
                DifficultyMultiplier = float.PositiveInfinity,
                RareDifficultyMultiplier = -2f,
                RareFishMinDifficulty = -5,
                MaxDifficulty = -10,
                SkillFreeDifficulty = -1,
                DifficultyPerSkillLevel = -3,
                ExcludedFish = new[] { " Catfish ", "catfish", "Legend; Octopus" }
            }
        };

        config.Normalize();

        Assert.False(config.TeaGrowth.Enabled);
        Assert.Equal(10.0, config.TeaGrowth.GrowthSpeed);
        Assert.False(config.Fishing.Enabled);
        Assert.Equal(1.5f, config.Fishing.BiteTimeMultiplier);
        Assert.Equal(1.15f, config.Fishing.DifficultyMultiplier);
        Assert.Equal(0f, config.Fishing.RareDifficultyMultiplier);
        Assert.Equal(0, config.Fishing.RareFishMinDifficulty);
        Assert.Equal(0, config.Fishing.MaxDifficulty);
        Assert.Equal(0, config.Fishing.SkillFreeDifficulty);
        Assert.Equal(0, config.Fishing.DifficultyPerSkillLevel);
        Assert.Equal(new[] { "Catfish", "Legend", "Octopus" }, config.Fishing.ExcludedFish);
    }

    [Fact]
    public void A_partial_config_json_loads_missing_sections_with_defaults()
    {
        var config = JsonSerializer.Deserialize<ModConfig>("{\"TeaGrowth\":{\"Enabled\":false,\"GrowthSpeed\":2}}")!;

        config.Normalize();

        Assert.False(config.TeaGrowth.Enabled);
        Assert.Equal(2.0, config.TeaGrowth.GrowthSpeed);
        Assert.NotNull(config.Fishing);
        Assert.True(config.Fishing.Enabled);
        Assert.Equal(1.5f, config.Fishing.BiteTimeMultiplier);
    }
}
