using System;

namespace StardewTweaks.Core;

/// <summary>Settings for faster tea and other age-based bush growth.</summary>
public sealed class TeaGrowthConfig
{
    /// <summary>Whether faster bush growth is on.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>How many times faster bush age advances. 1 is vanilla, 4 matures tea bushes in 5 days.</summary>
    public double GrowthSpeed { get; set; } = GrowthMath.DefaultGrowthSpeed;
}

/// <summary>Settings for harder fishing.</summary>
public sealed class FishingConfig
{
    /// <summary>Whether harder fishing is on.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Multiplier on the time until a fish bites. 1 keeps vanilla timing.</summary>
    public float BiteTimeMultiplier { get; set; } = 1.5f;

    /// <summary>Multiplier on the minigame difficulty of every fish.</summary>
    public float DifficultyMultiplier { get; set; } = 1.15f;

    /// <summary>Fish whose vanilla difficulty is at least this count as rare.</summary>
    public int RareFishMinDifficulty { get; set; } = 70;

    /// <summary>Extra difficulty multiplier for rare fish, applied on top of <see cref="DifficultyMultiplier"/>.</summary>
    public float RareDifficultyMultiplier { get; set; } = 1.25f;

    /// <summary>Upper bound on a scaled difficulty.</summary>
    public int MaxDifficulty { get; set; } = 150;

    /// <summary>Whether harder fish need a higher fishing level before they can bite.</summary>
    public bool RaiseSkillRequirements { get; set; } = true;

    /// <summary>Fish at or below this vanilla difficulty keep their vanilla level requirement.</summary>
    public int SkillFreeDifficulty { get; set; } = 40;

    /// <summary>Vanilla difficulty points above <see cref="SkillFreeDifficulty"/> per required fishing level.</summary>
    public int DifficultyPerSkillLevel { get; set; } = 8;

    /// <summary>Fish IDs to leave completely vanilla.</summary>
    public string[] ExcludedFish { get; set; } = Array.Empty<string>();

    /// <summary>Whether to show the caught fish's difficulty and required level in a HUD message.</summary>
    public bool ShowCatchSummary { get; set; } = true;

    /// <summary>Repair invalid values from a hand-edited config.json so the rules always get sensible input.</summary>
    public void Normalize()
    {
        this.BiteTimeMultiplier = NormalizeMultiplier(this.BiteTimeMultiplier, 1.5f);
        this.DifficultyMultiplier = NormalizeMultiplier(this.DifficultyMultiplier, 1.15f);
        this.RareDifficultyMultiplier = NormalizeMultiplier(this.RareDifficultyMultiplier, 1.25f);
        this.RareFishMinDifficulty = Math.Max(0, this.RareFishMinDifficulty);
        this.MaxDifficulty = Math.Max(0, this.MaxDifficulty);
        this.SkillFreeDifficulty = Math.Max(0, this.SkillFreeDifficulty);
        this.DifficultyPerSkillLevel = Math.Max(0, this.DifficultyPerSkillLevel);
        this.ExcludedFish = FishingRules.ParseFishList(this.ExcludedFish);
    }

    private static float NormalizeMultiplier(float value, float fallback) =>
        float.IsFinite(value) ? Math.Max(0f, value) : fallback;
}

/// <summary>Settings saved to config.json, grouped into one section per feature.</summary>
public sealed class ModConfig
{
    /// <summary>Tea and age-based bush growth settings.</summary>
    public TeaGrowthConfig TeaGrowth { get; set; } = new TeaGrowthConfig();

    /// <summary>Harder fishing settings.</summary>
    public FishingConfig Fishing { get; set; } = new FishingConfig();

    /// <summary>The key that opens the Angler's Ledger. A SMAPI button name such as <c>L</c>; empty or invalid disables the key.</summary>
    public string LedgerKey { get; set; } = "L";

    /// <summary>Repair missing sections and invalid fishing values from a hand-edited config.json.</summary>
    public void Normalize()
    {
        if (this.TeaGrowth is null)
            this.TeaGrowth = new TeaGrowthConfig();
        if (this.Fishing is null)
            this.Fishing = new FishingConfig();
        this.Fishing.Normalize();
        this.LedgerKey = this.LedgerKey is null ? "L" : this.LedgerKey.Trim();
    }
}
