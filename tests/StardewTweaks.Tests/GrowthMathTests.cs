using System;
using StardewTweaks.Core;
using Xunit;

public class GrowthMathTests
{
    [Fact]
    public void Default_speed_matures_tea_bush_in_five_days()
    {
        Assert.Equal(4.0, GrowthMath.DefaultGrowthSpeed);
        Assert.Equal(5, GrowthMath.DaysToMature(GrowthMath.DefaultGrowthSpeed));
        Assert.Equal(20, GrowthMath.AccelerateAge(5, GrowthMath.DefaultGrowthSpeed));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 4)]
    [InlineData(2, 8)]
    [InlineData(3, 12)]
    [InlineData(4, 16)]
    [InlineData(5, 20)]
    [InlineData(10, 40)]
    [InlineData(15, 60)]
    [InlineData(20, 80)]
    public void Default_speed_scales_age_by_four(int vanillaAge, int expectedAge)
    {
        Assert.Equal(expectedAge, GrowthMath.AccelerateAge(vanillaAge, GrowthMath.DefaultGrowthSpeed));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(10, 2)]
    public void Default_speed_reaches_sprite_stages_earlier(int daysSincePlanted, int expectedStage)
    {
        int age = GrowthMath.AccelerateAge(daysSincePlanted, GrowthMath.DefaultGrowthSpeed);
        Assert.Equal(expectedStage, Math.Min(2, age / 10));
    }

    [Fact]
    public void Speed_one_leaves_age_unchanged()
    {
        for (int age = 0; age <= 30; age++)
            Assert.Equal(age, GrowthMath.AccelerateAge(age, 1.0));
        Assert.Equal(20, GrowthMath.DaysToMature(1.0));
    }

    [Theory]
    [InlineData(2.0, 10)]
    [InlineData(2.5, 8)]
    [InlineData(4.0, 5)]
    [InlineData(5.0, 4)]
    [InlineData(10.0, 2)]
    [InlineData(20.0, 1)]
    [InlineData(100.0, 1)]
    public void Days_to_mature_rounds_up_partial_days(double speed, int expectedDays)
    {
        Assert.Equal(expectedDays, GrowthMath.DaysToMature(speed));
        Assert.True(GrowthMath.AccelerateAge(expectedDays, speed) >= GrowthMath.VanillaTeaBushDays);
        if (expectedDays > 1)
            Assert.True(GrowthMath.AccelerateAge(expectedDays - 1, speed) < GrowthMath.VanillaTeaBushDays);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    public void Invalid_or_slower_speeds_fall_back_to_vanilla(double speed)
    {
        Assert.Equal(1.0, GrowthMath.NormalizeSpeed(speed));
        Assert.Equal(10, GrowthMath.AccelerateAge(10, speed));
        Assert.Equal(20, GrowthMath.DaysToMature(speed));
    }

    [Fact]
    public void Speeds_above_maximum_are_clamped()
    {
        Assert.Equal(1.0, GrowthMath.NormalizeSpeed(double.PositiveInfinity));
        Assert.Equal(GrowthMath.MaxGrowthSpeed, GrowthMath.NormalizeSpeed(1000.0));
        Assert.Equal((int)(1 * GrowthMath.MaxGrowthSpeed), GrowthMath.AccelerateAge(1, 1000.0));
    }

    [Fact]
    public void Fractional_ages_floor_so_growth_never_exceeds_speed()
    {
        Assert.Equal(2, GrowthMath.AccelerateAge(1, 2.5));
        Assert.Equal(10, GrowthMath.AccelerateAge(4, 2.5));
        Assert.Equal(20, GrowthMath.AccelerateAge(8, 2.5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Zero_or_negative_age_stays_zero(int age)
    {
        Assert.Equal(0, GrowthMath.AccelerateAge(age, 4.0));
    }

    [Fact]
    public void Huge_age_does_not_overflow()
    {
        Assert.Equal(int.MaxValue, GrowthMath.AccelerateAge(int.MaxValue, GrowthMath.MaxGrowthSpeed));
        Assert.Equal(int.MaxValue, GrowthMath.AccelerateAge(int.MaxValue, 1.0));
    }

    [Theory]
    [InlineData(25, 100)]
    [InlineData(30, 120)]
    [InlineData(40, 160)]
    [InlineData(100, 400)]
    public void Every_bush_age_scales_with_the_multiplier(int vanillaAge, int expectedAge)
    {
        Assert.Equal(expectedAge, GrowthMath.AccelerateAge(vanillaAge, GrowthMath.DefaultGrowthSpeed));
    }

    [Fact]
    public void Formatting_speed_uses_normalized_invariant_text()
    {
        Assert.Equal("4", GrowthMath.FormatSpeed(4.0));
        Assert.Equal("2.5", GrowthMath.FormatSpeed(2.5));
        Assert.Equal("1", GrowthMath.FormatSpeed(0.5));
        Assert.Equal("100", GrowthMath.FormatSpeed(1000.0));
        Assert.Equal("0.5", GrowthMath.FormatNumber(0.5));
        Assert.Equal("NaN", GrowthMath.FormatNumber(double.NaN));
    }

    [Theory]
    [InlineData("4", 4.0)]
    [InlineData("2.5", 2.5)]
    [InlineData(" 10 ", 10.0)]
    [InlineData("1e1", 10.0)]
    [InlineData("0", 0.0)]
    [InlineData("-1", -1.0)]
    public void Command_speed_parses_invariant_numbers(string text, double expected)
    {
        Assert.True(GrowthMath.TryParseSpeed(text, out double speed));
        Assert.Equal(expected, speed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1,5")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    public void Command_speed_rejects_invalid_text(string text)
    {
        Assert.False(GrowthMath.TryParseSpeed(text, out double speed));
        Assert.Equal(0.0, speed);
    }

    [Fact]
    public void Command_speed_rejects_null_text()
    {
        Assert.False(GrowthMath.TryParseSpeed(null, out double speed));
        Assert.Equal(0.0, speed);
    }
}
