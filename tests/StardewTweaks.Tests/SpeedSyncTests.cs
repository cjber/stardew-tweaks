using System.Text.Json;
using StardewTweaks.Core;
using Xunit;

public class SpeedSyncTests
{
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public void Only_the_host_or_single_player_can_change_speed(
        bool isMultiplayer,
        bool isMainPlayer,
        bool expected)
    {
        Assert.Equal(expected, SpeedSync.CanChangeSpeed(isMultiplayer, isMainPlayer));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.0)]
    [InlineData(4.0)]
    [InlineData(2.5)]
    [InlineData(100.0)]
    public void Host_ignores_incoming_speed_messages(double speed)
    {
        Assert.Null(SpeedSync.ResolveIncoming(isMainPlayer: true, speed));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.5)]
    [InlineData(4.0)]
    [InlineData(100.0)]
    public void Client_accepts_a_valid_host_speed(double speed)
    {
        Assert.Equal(speed, SpeedSync.ResolveIncoming(isMainPlayer: false, speed));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(-1.0)]
    [InlineData(100.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Client_ignores_an_invalid_host_speed(double speed)
    {
        Assert.Null(SpeedSync.ResolveIncoming(isMainPlayer: false, speed));
    }

    [Theory]
    [InlineData(4.0, 4.0, false)]
    [InlineData(10.0, 4.0, true)]
    [InlineData(0.0, 1.0, false)]
    [InlineData(1000.0, 100.0, false)]
    [InlineData(2.5, 4.0, true)]
    public void Mismatch_warning_compares_normalized_speeds(double localSpeed, double hostSpeed, bool expected)
    {
        Assert.Equal(expected, SpeedSync.ShouldWarnMismatch(localSpeed, hostSpeed));
    }

    [Fact]
    public void Sync_message_round_trips_speed_and_enabled_through_json()
    {
        string json = JsonSerializer.Serialize(new SpeedSyncMessage(false, 2.5));

        SpeedSyncMessage? copy = JsonSerializer.Deserialize<SpeedSyncMessage>(json);

        Assert.NotNull(copy);
        Assert.False(copy!.Enabled);
        Assert.Equal(2.5, copy.Speed);
    }

    [Fact]
    public void Sync_message_from_a_speed_alone_enables_growth()
    {
        var message = new SpeedSyncMessage(4.0);

        Assert.True(message.Enabled);
        Assert.Equal(4.0, message.Speed);
    }
}
