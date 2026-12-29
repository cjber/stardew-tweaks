using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using StardewTweaks.Core;
using Xunit;

public class ModTextTests
{
    private static readonly Dictionary<string, string> Defaults = Load("default");

    private static Dictionary<string, string> Load(string locale)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "i18n", locale + ".json");
        using FileStream stream = File.OpenRead(path);
        using JsonDocument document = JsonDocument.Parse(stream);
        var values = new Dictionary<string, string>();
        foreach (JsonProperty property in document.RootElement.EnumerateObject())
            values[property.Name] = property.Value.GetString() ?? string.Empty;
        return values;
    }

    private static string Translate(string key)
    {
        return Defaults.TryGetValue(key, out string? value) ? value : key;
    }

    [Fact]
    public void Default_translations_cover_every_key_the_mod_reads()
    {
        string[] missing = ModText.RequiredKeys
            .Where(key => !Defaults.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
            .ToArray();

        Assert.Empty(missing);
    }

    [Fact]
    public void Default_translations_have_no_unused_keys()
    {
        string[] unused = Defaults.Keys
            .Where(key => !ModText.RequiredKeys.Contains(key))
            .ToArray();

        Assert.Empty(unused);
    }

    [Theory]
    [InlineData(4.0, "Growth speed 4x: tea bushes mature in 5 day(s) instead of 20.")]
    [InlineData(1.0, "Growth speed 1x: tea bushes mature in 20 days.")]
    [InlineData(1.05, "Growth speed 1.05x: tea bushes mature in 20 days.")]
    [InlineData(2.5, "Growth speed 2.5x: tea bushes mature in 8 day(s) instead of 20.")]
    [InlineData(0.0, "Growth speed 1x: tea bushes mature in 20 days.")]
    public void Status_message_reports_speed_and_days_to_maturity(double speed, string expected)
    {
        Assert.Equal(expected, ModText.Status(Translate, speed));
    }

    [Fact]
    public void Status_message_fills_tokens_whatever_order_the_translation_uses()
    {
        static string Reordered(string key)
        {
            return key == ModText.StatusKey ? "{{vanillaDays}}/{{days}}/{{speed}}" : key;
        }

        Assert.Equal("20/5/4", ModText.Status(Reordered, 4.0));
    }

    [Fact]
    public void Startup_message_reports_speed_and_days()
    {
        Assert.Equal(
            "Tea and bush growth speed: 4x (5 day(s) to mature).",
            ModText.Started(Translate, 4.0));
    }

    [Fact]
    public void Fishing_startup_and_disabled_messages_report_state()
    {
        Assert.Equal(
            "Harder fishing is enabled: fish take 1.5x longer to bite and their difficulty is 1.15x.",
            ModText.FishingStarted(Translate, 1.5f, 1.15f));
        Assert.Equal("Harder fishing is disabled in config.", Translate(ModText.FishingDisabledKey));
    }

    [Theory]
    [InlineData(0.5, 1.0, "GrowthSpeed 0.5 is outside 1 to 100; using 1x.")]
    [InlineData(1000.0, 100.0, "GrowthSpeed 1000 is outside 1 to 100; using 100x.")]
    [InlineData(double.NaN, 1.0, "GrowthSpeed NaN is outside 1 to 100; using 1x.")]
    public void Config_normalized_message_reports_requested_and_effective_speed(
        double requested,
        double normalized,
        string expected)
    {
        Assert.Equal(expected, ModText.ConfigNormalized(Translate, requested, normalized));
    }

    [Fact]
    public void Reloaded_config_message_reports_speed_and_days()
    {
        Assert.Equal(
            "Reloaded growth speed 10x from config. Tea bushes mature in 2 day(s).",
            ModText.ConfigReloaded(Translate, 10.0));
    }

    [Fact]
    public void Host_mismatch_message_names_both_speeds()
    {
        Assert.Equal(
            "The host farm uses growth speed 4x, but your config uses 10x. Using the host speed.",
            ModText.HostMismatch(Translate, 4.0, 10.0));
    }

    [Fact]
    public void Host_changed_message_reports_speed_and_days()
    {
        Assert.Equal(
            "The host changed growth speed to 2.5x (8 day(s) to mature).",
            ModText.HostChanged(Translate, 2.5));
    }

    [Fact]
    public void Catch_summary_shows_difficulty_without_a_required_level()
    {
        Assert.Equal(
            "Smallmouth Bass: difficulty 32",
            ModText.CatchSummary(Translate, "Smallmouth Bass", 32, 0));
    }

    [Fact]
    public void Catch_summary_shows_difficulty_and_required_level()
    {
        Assert.Equal(
            "Catfish: difficulty 108, needs fishing level 4",
            ModText.CatchSummary(Translate, "Catfish", 108, 4));
    }

    [Fact]
    public void Every_formatted_message_leaves_no_unfilled_tokens()
    {
        string[] messages =
        {
            ModText.Status(Translate, 4.3000000000000007),
            ModText.Started(Translate, 4.3000000000000007),
            ModText.ConfigNormalized(Translate, 0.0, 1.0),
            ModText.ConfigReloaded(Translate, 4.3),
            ModText.HostMismatch(Translate, 4.3, 1.0),
            ModText.HostChanged(Translate, 4.3),
            ModText.FishingStarted(Translate, 1.5f, 1.15f),
            ModText.CatchSummary(Translate, "Smallmouth Bass", 32, 0),
            ModText.CatchSummary(Translate, "Catfish", 108, 4)
        };

        Assert.All(messages, message => Assert.DoesNotContain("{{", message, StringComparison.Ordinal));
    }

    [Fact]
    public void Ledger_fish_text_shows_the_change_and_flags_a_level_that_is_too_low()
    {
        var harder = new FishRow("128", "Pufferfish", 80, 115, 4, 5);
        var same = new FishRow("131", "Sardine", 30, 30, 0, 0);

        Assert.Equal("Difficulty 80 to 115", ModText.LedgerDifficulty(Translate, harder));
        Assert.Equal("Difficulty 30", ModText.LedgerDifficulty(Translate, same));
        Assert.Equal("Any level", ModText.LedgerLevel(Translate, same, 1));
        Assert.Equal("Level 5", ModText.LedgerLevel(Translate, harder, 6));
        Assert.Equal("Level 5 (yours is 3)", ModText.LedgerLevel(Translate, harder, 3));
        Assert.Equal("2 of 9 fish are harder. You have caught 4.", ModText.LedgerFishSummary(Translate, 2, 9, 4));
    }

    [Theory]
    [InlineData(1, "Noch 1 Tag bis ausgewachsen")]
    [InlineData(4, "Noch 4 Tage bis ausgewachsen")]
    public void German_tea_growth_uses_the_day_count_as_written(int days, string expected)
    {
        var german = Load("de");
        Assert.Equal(expected, ModText.LedgerTeaStatus(key => german[key], TeaStage.Growing, days, null));
    }

    [Fact]
    public void Ledger_tea_text_covers_each_stage()
    {
        Assert.Equal("Fully grown in 3 days", ModText.LedgerTeaStatus(Translate, TeaStage.Growing, 3, null));
        Assert.Equal("Leaves on day 22, in 7 days", ModText.LedgerTeaStatus(Translate, TeaStage.Mature, 0, 7));
        Assert.Equal("Leaves grow back tomorrow", ModText.LedgerTeaStatus(Translate, TeaStage.Mature, 0, 0));
        Assert.Equal("No leaves left this season", ModText.LedgerTeaStatus(Translate, TeaStage.Mature, 0, null));
        Assert.Equal("Ready to pick", ModText.LedgerTeaStatus(Translate, TeaStage.ReadyToPick, 0, null));
        Assert.Equal("Resting until spring", ModText.LedgerTeaStatus(Translate, TeaStage.Resting, 0, null));
        Assert.Equal("Fully grown in 1 day", ModText.LedgerTeaStatus(Translate, TeaStage.Growing, 1, null));
        Assert.Equal("Tile 12, 34", ModText.LedgerTeaTile(Translate, 12, 34));
        Assert.Equal("Tea bushes planted: 3. Ready to pick: 1.", ModText.LedgerTeaSummary(Translate, 3, 1));
    }

    [Fact]
    public void Ledger_tea_places_name_the_farmhouse_and_cabin_owner()
    {
        Assert.Equal("Farmhouse", Translate(ModText.LedgerTeaFarmhouseKey));
        Assert.Equal("Robin's cabin", ModText.LedgerTeaCabin(Translate, "Robin"));
    }
}
