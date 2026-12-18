namespace StardewTweaks.Core;

/// <summary>The outcome of applying a requested speed to the active setting.</summary>
public readonly struct SpeedChange
{
    public SpeedChange(double previousSpeed, double speed, bool wasNormalized)
    {
        PreviousSpeed = previousSpeed;
        Speed = speed;
        WasNormalized = wasNormalized;
    }

    /// <summary>The active speed before this change.</summary>
    public double PreviousSpeed { get; }

    /// <summary>The active speed after this change.</summary>
    public double Speed { get; }

    /// <summary>Whether the requested value was outside the supported range and adjusted.</summary>
    public bool WasNormalized { get; }

    /// <summary>Whether the active speed differs from the previous speed.</summary>
    public bool Changed => PreviousSpeed != Speed;
}

/// <summary>Holds the active tea growth switch and speed while the game is running.</summary>
public sealed class GrowthSettings
{
    private double _speed = GrowthMath.DefaultGrowthSpeed;

    /// <summary>Whether faster bush growth is active.</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>The active growth speed used for bush age scaling.</summary>
    public double Speed => _speed;

    /// <summary>Turn faster bush growth on or off and report whether that changed.</summary>
    public bool SetEnabled(bool enabled)
    {
        bool changed = Enabled != enabled;
        Enabled = enabled;
        return changed;
    }

    /// <summary>Apply a speed from local config, a console command or the config menu.</summary>
    public SpeedChange ApplyLocal(double requestedSpeed)
    {
        double speed = GrowthMath.NormalizeSpeed(requestedSpeed);
        double previous = _speed;
        _speed = speed;
        return new SpeedChange(previous, speed, !speed.Equals(requestedSpeed));
    }

    /// <summary>Apply the host's validated speed while connected to a hosted farm.</summary>
    public SpeedChange ApplyHost(double hostSpeed)
    {
        return ApplyLocal(hostSpeed);
    }

    /// <summary>Apply both host-controlled tea growth settings while connected to a hosted farm.</summary>
    public SpeedChange ApplyHost(bool enabled, double hostSpeed)
    {
        SetEnabled(enabled);
        return ApplyLocal(hostSpeed);
    }

    /// <summary>The speed bushes actually age at: the active speed, or 1 (vanilla) when growth is off.</summary>
    public double EffectiveSpeed => Enabled ? _speed : 1.0;

    /// <summary>The age a bush should act with, leaving vanilla age when growth is off.</summary>
    public int EffectiveAge(int vanillaAge)
    {
        return Enabled ? GrowthMath.AccelerateAge(vanillaAge, _speed) : vanillaAge;
    }
}
