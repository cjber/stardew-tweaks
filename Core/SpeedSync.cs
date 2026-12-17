namespace StardewTweaks.Core;

/// <summary>Message sent between players with a growth speed or a speed request.</summary>
public sealed class SpeedSyncMessage
{
    public SpeedSyncMessage()
    {
    }

    public SpeedSyncMessage(double speed)
    {
        Enabled = true;
        Speed = speed;
    }

    public SpeedSyncMessage(bool enabled, double speed)
    {
        Enabled = enabled;
        Speed = speed;
    }

    public bool Enabled { get; set; } = true;

    public double Speed { get; set; }
}

/// <summary>Multiplayer rules for keeping one tea growth setting on a farm.</summary>
public static class SpeedSync
{
    public const string MessageType = "SpeedChanged";
    public const string RequestType = "SpeedRequest";

    /// <summary>Whether this player may change the farm's growth settings.</summary>
    public static bool CanChangeSpeed(bool isMultiplayer, bool isMainPlayer)
    {
        return !isMultiplayer || isMainPlayer;
    }

    /// <summary>Resolve a host speed for the active setting, or null if the host is authoritative or the value is invalid.</summary>
    public static double? ResolveIncoming(bool isMainPlayer, double receivedSpeed)
    {
        if (isMainPlayer)
            return null;
        if (double.IsNaN(receivedSpeed) || double.IsInfinity(receivedSpeed))
            return null;
        if (receivedSpeed < 1.0 || receivedSpeed > GrowthMath.MaxGrowthSpeed)
            return null;
        return GrowthMath.NormalizeSpeed(receivedSpeed);
    }

    /// <summary>Whether a client's configured speed differs from the host speed.</summary>
    public static bool ShouldWarnMismatch(double localSpeed, double hostSpeed)
    {
        return GrowthMath.NormalizeSpeed(localSpeed) != GrowthMath.NormalizeSpeed(hostSpeed);
    }
}
