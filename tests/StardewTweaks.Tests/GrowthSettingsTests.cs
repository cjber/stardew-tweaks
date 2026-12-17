using StardewTweaks.Core;
using Xunit;

public class GrowthSettingsTests
{
    [Fact]
    public void Settings_start_at_the_default_speed()
    {
        var settings = new GrowthSettings();

        Assert.True(settings.Enabled);
        Assert.Equal(GrowthMath.DefaultGrowthSpeed, settings.Speed);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.5)]
    [InlineData(10.0)]
    [InlineData(100.0)]
    public void Applying_a_valid_local_speed_updates_the_active_speed(double requestedSpeed)
    {
        var settings = new GrowthSettings();

        SpeedChange change = settings.ApplyLocal(requestedSpeed);

        Assert.True(change.Changed);
        Assert.False(change.WasNormalized);
        Assert.Equal(GrowthMath.DefaultGrowthSpeed, change.PreviousSpeed);
        Assert.Equal(requestedSpeed, change.Speed);
        Assert.Equal(requestedSpeed, settings.Speed);
    }

    [Fact]
    public void Applying_the_same_speed_reports_no_change()
    {
        var settings = new GrowthSettings();

        SpeedChange change = settings.ApplyLocal(GrowthMath.DefaultGrowthSpeed);

        Assert.False(change.Changed);
        Assert.False(change.WasNormalized);
        Assert.Equal(GrowthMath.DefaultGrowthSpeed, change.Speed);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-1.0, 1.0)]
    [InlineData(0.5, 1.0)]
    [InlineData(double.NaN, 1.0)]
    [InlineData(double.PositiveInfinity, 1.0)]
    [InlineData(1000.0, 100.0)]
    public void Invalid_or_out_of_range_local_speeds_are_normalized(double requestedSpeed, double expectedSpeed)
    {
        var settings = new GrowthSettings();

        SpeedChange change = settings.ApplyLocal(requestedSpeed);

        Assert.True(change.WasNormalized);
        Assert.Equal(expectedSpeed, change.Speed);
        Assert.Equal(expectedSpeed, settings.Speed);
    }

    [Fact]
    public void Applying_a_host_speed_replaces_the_active_speed()
    {
        var settings = new GrowthSettings();
        settings.ApplyLocal(10.0);

        SpeedChange change = settings.ApplyHost(4.0);

        Assert.True(change.Changed);
        Assert.False(change.WasNormalized);
        Assert.Equal(10.0, change.PreviousSpeed);
        Assert.Equal(4.0, change.Speed);
        Assert.Equal(4.0, settings.Speed);
    }

    [Fact]
    public void Reloading_local_config_after_a_host_sync_restores_the_local_speed()
    {
        var settings = new GrowthSettings();
        settings.ApplyHost(10.0);

        SpeedChange change = settings.ApplyLocal(2.5);

        Assert.True(change.Changed);
        Assert.Equal(2.5, settings.Speed);
    }

    [Fact]
    public void Disabling_growth_leaves_bush_age_vanilla()
    {
        var settings = new GrowthSettings();

        bool changed = settings.SetEnabled(false);

        Assert.True(changed);
        Assert.False(settings.Enabled);
        for (int age = 0; age <= 20; age++)
            Assert.Equal(age, settings.EffectiveAge(age));
    }

    [Fact]
    public void Reenabling_growth_scales_bush_age_again()
    {
        var settings = new GrowthSettings();
        settings.SetEnabled(false);

        bool changed = settings.SetEnabled(true);

        Assert.True(changed);
        Assert.Equal(20, settings.EffectiveAge(5));
    }

    [Fact]
    public void Host_can_turn_growth_off_and_set_its_speed()
    {
        var settings = new GrowthSettings();

        SpeedChange change = settings.ApplyHost(false, 2.0);

        Assert.False(settings.Enabled);
        Assert.Equal(2.0, settings.Speed);
        Assert.True(change.Changed);
        Assert.Equal(5, settings.EffectiveAge(5));
    }
}
