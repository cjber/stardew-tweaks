using System;
using System.Globalization;

namespace StardewTweaks.Core;

/// <summary>Game-independent growth rules shared by the mod and its tests.</summary>
public static class GrowthMath
{
    /// <summary>Days a tea bush needs to mature in vanilla Stardew Valley.</summary>
    public const int VanillaTeaBushDays = 20;

    /// <summary>Default elapsed-day multiplier: tea bushes mature in 5 days instead of 20.</summary>
    public const double DefaultGrowthSpeed = 4.0;

    /// <summary>Upper bound so a typo cannot overflow age math.</summary>
    public const double MaxGrowthSpeed = 100.0;

    /// <summary>Clamp a configured speed to the supported range, treating invalid values as vanilla.</summary>
    public static double NormalizeSpeed(double speed)
    {
        if (double.IsNaN(speed) || double.IsInfinity(speed) || speed < 1.0)
            return 1.0;
        if (speed > MaxGrowthSpeed)
            return MaxGrowthSpeed;
        return speed;
    }

    /// <summary>Convert a vanilla bush age into the elapsed age the bush should act with.</summary>
    public static int AccelerateAge(int vanillaAge, double speed)
    {
        if (vanillaAge <= 0)
            return 0;

        double normalized = NormalizeSpeed(speed);
        if (normalized == 1.0)
            return vanillaAge;

        double scaled = Math.Floor(vanillaAge * normalized);
        return scaled >= int.MaxValue ? int.MaxValue : (int)scaled;
    }

    /// <summary>Whole days a tea bush takes to reach maturity at this speed.</summary>
    public static int DaysToMature(double speed)
    {
        return (int)Math.Ceiling(VanillaTeaBushDays / NormalizeSpeed(speed));
    }

    /// <summary>Format a normalized speed for display in messages.</summary>
    public static string FormatSpeed(double speed)
    {
        return NormalizeSpeed(speed).ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>Format a raw number for display in config warnings.</summary>
    public static string FormatNumber(double value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Parse a console command speed using invariant culture and reject non-finite values.</summary>
    public static bool TryParseSpeed(string? text, out double speed)
    {
        speed = 0.0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            return false;

        if (double.IsNaN(parsed) || double.IsInfinity(parsed))
            return false;

        speed = parsed;
        return true;
    }
}
