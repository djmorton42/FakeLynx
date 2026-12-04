using FakeLynx;

namespace FakeLynx.Tests;

public class RaceSplitScheduleTests
{
    [Theory]
    [InlineData(9, 9)]
    [InlineData(4.5, 5)]
    public void GetSplitCount_matches_race_timer(double laps, int expected)
    {
        Assert.Equal(expected, RaceSplitSchedule.GetSplitCount(laps));
    }

    [Fact]
    public void GetSplits_labels_half_lap_first_for_4_5_lap_race()
    {
        var splits = RaceSplitSchedule.GetSplits(4.5);
        Assert.Equal(5, splits.Count);
        Assert.Equal("Half lap", splits[0].Label);
        Assert.True(splits[0].IsHalfLap);
        Assert.Equal("Lap 1", splits[1].Label);
    }
}